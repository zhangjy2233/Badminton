using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Lightweight MaskableGraphic renderer for Unity ParticleSystems inside ScreenSpaceOverlay UI Canvases.
    /// Uses Unity's native UI/Default CanvasRenderer material (AlphaBlend) or a clean Additive UI shader
    /// with the exact ParticleSystem texture so confetti diamonds, golden/blue embers, glows & stars render
    /// with 100% crisp alpha & bright colors in both Tuanjie Editor and Douyin WebGL.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIParticleGraphic : MaskableGraphic
    {
        private static Material _sharedAdditiveUIMat;

        private ParticleSystem _ps;
        private ParticleSystemRenderer _psRenderer;
        private ParticleSystem.Particle[] _particles;
        private Texture _cachedTexture;
        private bool _initialized;

        public override Texture mainTexture => _cachedTexture != null ? _cachedTexture : s_WhiteTexture;

        public bool BindParticleSystem(ParticleSystem ps)
        {
            _ps = ps;
            _initialized = false;
            raycastTarget = false;
            return InitIfNeeded();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            InitIfNeeded();
        }

        private bool InitIfNeeded()
        {
            if (_initialized) return _cachedTexture != null;
            if (_ps == null) _ps = GetComponent<ParticleSystem>();
            if (_ps == null) return false;

            _psRenderer = _ps.GetComponent<ParticleSystemRenderer>();
            if (_psRenderer != null)
            {
                Material srcMat = _psRenderer.sharedMaterial;
                // Disable raw 3D ParticleSystemRenderer so Canvas renders particles in UI z-order
                _psRenderer.enabled = false;

                if (srcMat == null)
                {
                    // Empty container ParticleSystem (e.g. Fx Fire victory / Fx Fire Defeat parent) — do NOT draw white quads!
                    _cachedTexture = null;
                    enabled = false;
                    _initialized = true;
                    return false;
                }

                if (srcMat.HasProperty("_BaseMap") && srcMat.GetTexture("_BaseMap") != null)
                    _cachedTexture = srcMat.GetTexture("_BaseMap");
                else if (srcMat.HasProperty("_MainTex") && srcMat.GetTexture("_MainTex") != null)
                    _cachedTexture = srcMat.GetTexture("_MainTex");
                else if (srcMat.mainTexture != null)
                    _cachedTexture = srcMat.mainTexture;

                // Determine Additive vs AlphaBlend from source material's _Blend / _DstBlend
                bool isAdditive = false;
                if (srcMat.HasProperty("_DstBlend") && Mathf.RoundToInt(srcMat.GetFloat("_DstBlend")) == 1)
                    isAdditive = true;
                else if (srcMat.HasProperty("_Blend") && Mathf.RoundToInt(srcMat.GetFloat("_Blend")) == 2)
                    isAdditive = true;

                // CRITICAL: Always use CanvasRenderer-compatible UI material (UI/Default for AlphaBlend;
                // GearAdditiveVFX/UIParticleAdditive for Additive) — never feed URP/Particles/Unlit directly into CanvasRenderer!
                material = isAdditive ? GetOrCreateAdditiveUIMaterial() : null;
            }

            if (_cachedTexture == null)
            {
                enabled = false;
                _initialized = true;
                return false;
            }

            int maxP = Mathf.Clamp(_ps.main.maxParticles, 32, 512);
            _particles = new ParticleSystem.Particle[maxP];
            _initialized = true;
            SetMaterialDirty();
            SetVerticesDirty();
            return true;
        }

        private static Material GetOrCreateAdditiveUIMaterial()
        {
            if (_sharedAdditiveUIMat != null) return _sharedAdditiveUIMat;
            Shader sh = Shader.Find("Badminton/UIParticleAdditive");
            if (sh != null)
            {
                _sharedAdditiveUIMat = new Material(sh) { name = "Runtime_UIParticleAdditive" };
                return _sharedAdditiveUIMat;
            }
            return null; // Safe fallback to UI/Default AlphaBlend (all glow textures have clean RGBA alpha!)
        }

        private void LateUpdate()
        {
            if (!_initialized) InitIfNeeded();
            if (_ps == null || !isActiveAndEnabled || _cachedTexture == null) return;

            if (_ps.particleCount > 0 || _ps.isEmitting)
            {
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_initialized) InitIfNeeded();
            if (_ps == null || _cachedTexture == null) return;

            int maxP = Mathf.Clamp(_ps.main.maxParticles, 32, 512);
            if (_particles == null || _particles.Length < maxP)
                _particles = new ParticleSystem.Particle[maxP];

            int count = _ps.GetParticles(_particles);
            if (count <= 0) return;

            var main = _ps.main;
            bool worldSpace = main.simulationSpace == ParticleSystemSimulationSpace.World;
            var tsa = _ps.textureSheetAnimation;
            bool useSheet = tsa.enabled && tsa.numTilesX > 0 && tsa.numTilesY > 0;
            int tilesX = useSheet ? tsa.numTilesX : 1;
            int tilesY = useSheet ? tsa.numTilesY : 1;
            int totalFrames = tilesX * tilesY;

            UIVertex v0 = UIVertex.simpleVert;
            UIVertex v1 = UIVertex.simpleVert;
            UIVertex v2 = UIVertex.simpleVert;
            UIVertex v3 = UIVertex.simpleVert;

            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle p = _particles[i];
                Vector3 pos = worldSpace ? transform.InverseTransformPoint(p.position) : p.position;
                float halfSize = p.GetCurrentSize(_ps) * 0.5f;
                if (halfSize <= 0.0001f) continue;

                Color32 col = p.GetCurrentColor(_ps);
                if (col.a == 0) continue;

                float uMin = 0f, uMax = 1f, vMin = 0f, vMax = 1f;
                if (useSheet && totalFrames > 1)
                {
                    float normAge = 1f - (p.remainingLifetime / Mathf.Max(0.0001f, p.startLifetime));
                    int frame = Mathf.Clamp(Mathf.FloorToInt(normAge * totalFrames), 0, totalFrames - 1);
                    int colIdx = frame % tilesX;
                    int rowIdx = frame / tilesX;
                    float stepX = 1f / tilesX;
                    float stepY = 1f / tilesY;
                    uMin = colIdx * stepX;
                    uMax = uMin + stepX;
                    vMax = 1f - rowIdx * stepY;
                    vMin = vMax - stepY;
                }

                float rad = -p.rotation * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                Vector2 dx = new Vector2(cos * halfSize, sin * halfSize);
                Vector2 dy = new Vector2(-sin * halfSize, cos * halfSize);
                Vector2 center = new Vector2(pos.x, pos.y);

                v0.position = center - dx - dy;
                v0.color = col;
                v0.uv0 = new Vector2(uMin, vMin);

                v1.position = center - dx + dy;
                v1.color = col;
                v1.uv0 = new Vector2(uMin, vMax);

                v2.position = center + dx + dy;
                v2.color = col;
                v2.uv0 = new Vector2(uMax, vMax);

                v3.position = center + dx - dy;
                v3.color = col;
                v3.uv0 = new Vector2(uMax, vMin);

                int idx = vh.currentVertCount;
                vh.AddVert(v0);
                vh.AddVert(v1);
                vh.AddVert(v2);
                vh.AddVert(v3);
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx + 2, idx + 3, idx);
            }
        }
    }
}
