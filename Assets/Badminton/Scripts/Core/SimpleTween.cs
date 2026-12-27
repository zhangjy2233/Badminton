using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Core
{
    public enum EaseType
    {
        Linear,
        OutQuad,
        InQuad,
        InOutQuad,
        OutCubic,
        OutBack,
        InOutSine
    }

    /// <summary>
    /// Lightweight zero-dependency Tween helper replacing DOTween for mini-game builds.
    /// </summary>
    public static class SimpleTween
    {
        public static float EvaluateEase(EaseType ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case EaseType.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case EaseType.InQuad:
                    return t * t;
                case EaseType.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case EaseType.OutCubic:
                    return 1f - Mathf.Pow(1f - t, 3f);
                case EaseType.OutBack:
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                }
                case EaseType.InOutSine:
                    return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                default:
                    return t;
            }
        }

        public static Coroutine ScaleTo(MonoBehaviour host, Transform target, Vector3 to, float duration, EaseType ease = EaseType.OutBack, Action onComplete = null)
        {
            if (host == null || !host.isActiveAndEnabled || target == null) return null;
            return host.StartCoroutine(ScaleRoutine(target, target.localScale, to, duration, ease, onComplete));
        }

        public static Coroutine PunchScale(MonoBehaviour host, Transform target, Vector3 punch, float duration, Action onComplete = null)
        {
            if (host == null || !host.isActiveAndEnabled || target == null) return null;
            return host.StartCoroutine(PunchScaleRoutine(target, target.localScale, punch, duration, onComplete));
        }

        public static Coroutine FadeCanvasGroup(MonoBehaviour host, CanvasGroup cg, float toAlpha, float duration, EaseType ease = EaseType.OutQuad, Action onComplete = null)
        {
            if (host == null || !host.isActiveAndEnabled || cg == null) return null;
            return host.StartCoroutine(FadeRoutine(cg, cg.alpha, toAlpha, duration, ease, onComplete));
        }

        public static Coroutine MoveLocal(MonoBehaviour host, Transform target, Vector3 to, float duration, EaseType ease = EaseType.OutQuad, Action onComplete = null)
        {
            if (host == null || !host.isActiveAndEnabled || target == null) return null;
            return host.StartCoroutine(MoveLocalRoutine(target, target.localPosition, to, duration, ease, onComplete));
        }

        private static IEnumerator ScaleRoutine(Transform target, Vector3 from, Vector3 to, float duration, EaseType ease, Action onComplete)
        {
            if (duration <= 0.0001f)
            {
                if (target != null) target.localScale = to;
                onComplete?.Invoke();
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                float k = EvaluateEase(ease, elapsed / duration);
                target.localScale = Vector3.LerpUnclamped(from, to, k);
                yield return null;
            }
            if (target != null) target.localScale = to;
            onComplete?.Invoke();
        }

        private static IEnumerator PunchScaleRoutine(Transform target, Vector3 origin, Vector3 punch, float duration, Action onComplete)
        {
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(t * Mathf.PI);
                target.localScale = origin + punch * wave;
                yield return null;
            }
            if (target != null) target.localScale = origin;
            onComplete?.Invoke();
        }

        private static IEnumerator FadeRoutine(CanvasGroup cg, float from, float to, float duration, EaseType ease, Action onComplete)
        {
            if (duration <= 0.0001f)
            {
                if (cg != null) cg.alpha = to;
                onComplete?.Invoke();
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration && cg != null)
            {
                elapsed += Time.deltaTime;
                float k = EvaluateEase(ease, elapsed / duration);
                cg.alpha = Mathf.Lerp(from, to, k);
                yield return null;
            }
            if (cg != null) cg.alpha = to;
            onComplete?.Invoke();
        }

        private static IEnumerator MoveLocalRoutine(Transform target, Vector3 from, Vector3 to, float duration, EaseType ease, Action onComplete)
        {
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                float k = EvaluateEase(ease, elapsed / duration);
                target.localPosition = Vector3.LerpUnclamped(from, to, k);
                yield return null;
            }
            if (target != null) target.localPosition = to;
            onComplete?.Invoke();
        }
    }
}
