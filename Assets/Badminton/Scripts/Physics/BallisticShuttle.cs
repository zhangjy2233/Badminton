using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of Runtime.Utils.BallisticShuttleFs (decompiled from libil2cpp.so RVA 0x4AEC79C - 0x4AECC44).
    /// Simulates aerodynamic drag shuttlecock trajectories and solves v0 to hit exact 2D court targets.
    /// </summary>
    public static class BallisticShuttle
    {
        public static float ApplyAngleDiagOptimization(
            float diagAngleReductionAmount,
            float angleIn,
            float targetDistanceFromNetNormalized,
            float senderDistanceFromNetNormalized,
            Vector3 targetPos,
            Vector3 senderPos,
            float terrainWidth,
            AnimationCurve diagAngleReductionCurve)
        {
            if (terrainWidth <= 0.001f || diagAngleReductionCurve == null)
                return angleIn;

            float netCloseness = 1f - 0.5f * (targetDistanceFromNetNormalized + senderDistanceFromNetNormalized);
            float curveVal = diagAngleReductionCurve.Evaluate(Mathf.Clamp01(netCloseness));
            float lateralRatio = Mathf.Abs(targetPos.x - senderPos.x) / terrainWidth;
            return angleIn - lateralRatio * curveVal * diagAngleReductionAmount;
        }

        public static BallisticStep EvaluateBallisticCoords(
            float stopUnderY,
            float v0,
            float angleDeg,
            float g,
            float dragCoef,
            Vector2 defaultPosition,
            out List<BallisticStep> ballisticSteps,
            float precision = 25f)
        {
            ballisticSteps = new List<BallisticStep>(64);
            var impact = Integrate(stopUnderY, v0, angleDeg, g, dragCoef, defaultPosition, precision, ballisticSteps);
            float duration = Mathf.Max(impact.tReal, 0.0001f);
            for (int i = 0; i < ballisticSteps.Count; i++)
            {
                var step = ballisticSteps[i];
                step.tNormalized = step.tReal / duration;
                ballisticSteps[i] = step;
            }
            return impact;
        }

        // Use the same sub-frame floor crossing for the range solver and for the visible shuttle.
        static BallisticStep Integrate(float floor, float v0, float angle, float g, float drag,
            Vector2 origin, float precision, List<BallisticStep> output = null)
        {
            float radians = angle * Mathf.Deg2Rad;
            float dt = 1f / Mathf.Max(precision, 1f);
            float air = Mathf.Max(0f, 1f - dt * drag);
            var step = new BallisticStep { coord = origin, velocityX = Mathf.Cos(radians)*v0,
                velocityY = Mathf.Sin(radians)*v0 };
            output?.Add(step);
            int count = Mathf.CeilToInt(12f / dt);
            for (int i = 1; i <= count; i++)
            {
                var previous = step;
                step.coord.x += dt * previous.velocityX;
                step.coord.y += dt * (previous.velocityY - 0.5f * g * dt);
                step.velocityX *= air;
                step.velocityY = previous.velocityY * air - g*dt;
                step.tReal = i*dt;
                if (step.coord.y <= floor)
                {
                    float fraction = Mathf.InverseLerp(previous.coord.y, step.coord.y, floor);
                    step.coord = new Vector2(Mathf.Lerp(previous.coord.x, step.coord.x, fraction), floor);
                    step.tReal = previous.tReal + fraction*dt;
                    step.velocityX = Mathf.Lerp(previous.velocityX, step.velocityX, fraction);
                    step.velocityY = Mathf.Lerp(previous.velocityY, step.velocityY, fraction);
                    step.tNormalized = 1f;
                    output?.Add(step);
                    return step;
                }
                output?.Add(step);
            }
            return step;
        }

        public static float EstimateV0(float yTarget, float xTarget, float v0Ref, float vDelta,
            float angleDeg, float g, float drag, Vector2 defaultPos, float precision)
        {
            float low = 0f, high = Mathf.Max(1f, v0Ref+vDelta);
            while (high < 120f && Integrate(yTarget, high, angleDeg, g, drag, defaultPos, precision).coord.x < xTarget)
                high = Mathf.Min(high*2f,120f);
            for (int i = 0; i < 17; i++)
            {
                float v = (low+high)*0.5f;
                float x = Integrate(yTarget,v,angleDeg,g,drag,defaultPos,precision).coord.x;
                if (x < xTarget) low = v;
                else high = v;
            }
            return (low+high)*0.5f;
        }
    }
}
