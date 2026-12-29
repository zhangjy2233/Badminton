using UnityEngine;
using UnityEngine.Rendering;

namespace Badminton.Battle
{
    /// <summary>
    /// 1:1 camera controller matching MainScene.unity CM v6 (TargetGroupCM4-Follow + FramingTransposer
    /// + RotateWhenTargetHeight + ChangeFovWithOrientation) and End Camera (0, 1.824, -4.821, pitch 15.36°).
    /// </summary>
    public class BattleCameraController : MonoBehaviour
    {
        [Header("Gameplay Camera (Exact CM v6 Transform & FramingTransposer)")]
        public Vector3 gameplayBasePosition = new Vector3(0f, 5.266f, -11.764f);
        public Vector3 gameplayBaseEuler = new Vector3(20f, 0f, 0f);
        public float gameplayFov = 60f;
        public float gameplayLandscapeFov = 40f;
        public float screenY = 0.75f;
        public float baseCameraDistance = 10f;
        public float minDistance = 6.5f;
        public float maxDistance = 9.5f;
        public float groupFramingSize = 1f;
        public float positionDamping = 0.75f;

        [Header("TargetGroupCM4-Follow Weights & Radii (1:1 Original)")]
        public float playerOneWeight = 2f;
        public float playerOneRadius = 1f;
        public float shuttleProjectionWeight = 2f;
        public float shuttleProjectionRadius = 2f;
        public float opponentProjectionWeight = 1f;
        public float opponentProjectionRadius = 1f;

        [Header("RotateWhenTargetHeight (1:1 Original High-Lob Tilt)")]
        public float rotateMinHeight = 5f;
        public float rotateMaxHeight = 8f;
        public float initialPitch = 20f;
        public float highLobTargetPitch = 8f;
        public float rotationDamping = 0.75f;

        [Header("End Match Camera (Exact End Camera Transform)")]
        public Vector3 endPosition = new Vector3(0f, 1.824f, -4.821f);
        public Vector3 endEuler = new Vector3(15.36f, 0f, 0f);
        public float endFov = 42f;

        // Exact 1:1 HomeScene.unity "Cameras/VCam parent/Virtual Camera Default" transform & FOV (non-serialized so Inspector never overrides!)
        private static readonly Vector3 HomeCamPosition = new Vector3(-0.43f, 1.98f, -7.72f);
        private static readonly Quaternion HomeCamRotation = new Quaternion(0.1301238f, 0.07778788f, -0.010240966f, 0.9883886f);
        private const float HomeCamFov = 65.0f;

        // Exact 1:1 HomeScene.unity "Cameras/Virtual Camera Store" transform & FOV (non-serialized so Inspector never overrides!)
        private static readonly Vector3 StatsCamPosition = new Vector3(-.8f,1.9f,-10.57f);
        private Vector3 _storePosition;
        private static readonly Vector3 WardrobeCamPosition = new Vector3(-0.5f, 2.0f, -11.46f);
        private static readonly Vector3 WardrobeCamEuler = new Vector3(18.0f, 10.0f, 0.0f);
        private const float WardrobeCamFov = 45.0f;

        // Exact 1:1 HomeScene.unity RenderSettings (LightCount = 0 + HDR Trilight ambient)
        private static readonly Color HomeAmbientSky = new Color(1.2200599f, 1.4842767f, 1.3881228f, 1f);
        private static readonly Color HomeAmbientEquator = new Color(1.5476298f, 1.5476298f, 1.5476298f, 1f);
        private static readonly Color HomeAmbientGround = new Color(0.33243573f, 1.2189307f, 1.6621788f, 1f);
        private static readonly Color OriginalSubtractiveShadow = new Color(0.53333336f, 0.6392157f, 0.90588236f, 1f);

        // Exact 1:1 New york scene.unity Battle Directional Light (intensity 0.3, pure white, top-down)
        private static readonly Quaternion BattleLightRotation = new Quaternion(0.7458407f, -0.43910122f, -0.04690025f, 0.49871048f);

        private Transform _playerOne;
        private Transform _playerTwo;
        private Transform _shuttle;
        private Camera _cam;
        private Light _mainDirectionalLight;
        private bool _isEndView;
        private bool _isHomeView;
        private bool _isWardrobeView;
        private float _smashPunch;

        // Exact CM v6 runtime damping state (FramingTransposer + RotateWhenTargetHeight)
        private Vector3 _smoothedCameraPos;
        private float _smoothedDistance;
        private float _currentPitch;
        private float _pitchVelocity;
        private bool _gameplayCameraInitialized;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            CacheMainDirectionalLight();
        }

        private void CacheMainDirectionalLight()
        {
            if (_mainDirectionalLight != null) return;
            Light[] lights = FindObjectsOfType<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    _mainDirectionalLight = lights[i];
                    break;
                }
            }
        }

        private void ApplyOriginalLighting(bool wardrobeStoreLighting)
        {
            CacheMainDirectionalLight();
            RenderSettings.skybox = null;
            RenderSettings.subtractiveShadowColor = OriginalSubtractiveShadow;

            if (wardrobeStoreLighting)
            {
                // 1:1 HomeScene.unity: ZERO directional light + HDR Trilight ambient (soft cyan bottom bounce, crisp even face lighting)
                if (_mainDirectionalLight != null)
                    _mainDirectionalLight.enabled = false;

                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = HomeAmbientSky;
                RenderSettings.ambientEquatorColor = HomeAmbientEquator;
                RenderSettings.ambientGroundColor = HomeAmbientGround;
                RenderSettings.ambientIntensity = 2f;
            }
            else
            {
                // 1:1 New york scene.unity: Flat pure-white ambient + gentle 0.3 white top-down fill light
                if (_mainDirectionalLight != null)
                {
                    _mainDirectionalLight.enabled = true;
                    _mainDirectionalLight.color = Color.white;
                    _mainDirectionalLight.intensity = 0.3f;
                    _mainDirectionalLight.shadows = LightShadows.None;
                    _mainDirectionalLight.transform.rotation = BattleLightRotation;
                }

                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = Color.white;
                RenderSettings.ambientIntensity = 1.8f;
            }
        }

        public void Initialize(Transform playerOneTransform, Transform shuttleTransform, Transform playerTwoTransform = null)
        {
            _playerOne = playerOneTransform;
            _shuttle = shuttleTransform;
            _playerTwo = playerTwoTransform;
            SetGameplayView();
        }

        public void SetGameplayView()
        {
            _isEndView = false;
            _isHomeView = false;
            _isWardrobeView = false;
            _currentPitch = initialPitch;
            _pitchVelocity = 0f;

            float baseFov = GetOrientationBaseFov();
            ComputeTargetGroupFraming(baseFov, out Vector3 groupCenter, out float targetDist);
            _smoothedDistance = targetDist;
            Quaternion rot = Quaternion.Euler(_currentPitch, 0f, 0f);
            _smoothedCameraPos = ComputeFramingCameraPosition(groupCenter, rot, _smoothedDistance, baseFov);
            _gameplayCameraInitialized = true;

            transform.position = _smoothedCameraPos;
            transform.rotation = rot;
            if (_cam != null) _cam.fieldOfView = baseFov;
            ApplyOriginalLighting(false);
        }

        public void SetHomeShowcaseView()
        {
            _isHomeView = true;
            _isWardrobeView = false;
            _isEndView = false;
            transform.position = HomeCamPosition;
            transform.rotation = HomeCamRotation;
            if (_cam != null) _cam.fieldOfView = HomeCamFov;
            ApplyOriginalLighting(false);
        }

        public void SetWardrobeShowcaseView(bool forStats = false)
        {
            _storePosition=forStats ? StatsCamPosition : WardrobeCamPosition;
            _isWardrobeView = true;
            _isHomeView = false;
            _isEndView = false;
            transform.position = _storePosition;
            transform.rotation = Quaternion.Euler(WardrobeCamEuler);
            if (_cam != null) _cam.fieldOfView = WardrobeCamFov;
            ApplyOriginalLighting(true);
        }

        public void SetEndCameraView()
        {
            _isHomeView = false;
            _isWardrobeView = false;
            _isEndView = true;
            ApplyOriginalLighting(false);
        }

        public void PunchSmash(float strength = 0.25f)
        {
            _smashPunch = Mathf.Max(_smashPunch, strength);
        }

        private void LateUpdate()
        {
            if (_smashPunch > 0f)
                _smashPunch = Mathf.MoveTowards(_smashPunch, 0f, Time.deltaTime * 2.2f);

            if (_isWardrobeView)
            {
                transform.position = Vector3.Lerp(transform.position, _storePosition, Time.deltaTime * 6f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(WardrobeCamEuler), Time.deltaTime * 6f);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, WardrobeCamFov, Time.deltaTime * 6f);
                return;
            }

            if (_isHomeView)
            {
                transform.position = Vector3.Lerp(transform.position, HomeCamPosition, Time.deltaTime * 6f);
                transform.rotation = Quaternion.Slerp(transform.rotation, HomeCamRotation, Time.deltaTime * 6f);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, HomeCamFov, Time.deltaTime * 6f);
                return;
            }

            if (_isEndView)
            {
                transform.position = Vector3.Lerp(transform.position, endPosition, Time.deltaTime * 2.5f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(endEuler), Time.deltaTime * 2.5f);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, endFov, Time.deltaTime * 2.5f);
                return;
            }

            // 1:1 Original CM v6: ChangeFovWithOrientation + RotateWhenTargetHeight + TargetGroupCM4-Follow + FramingTransposer
            float dt = Time.deltaTime;
            float baseFov = GetOrientationBaseFov();

            // 1) RotateWhenTargetHeight (Comp &7123): tilt camera upward when shuttle flies high (5m..8m)
            float targetPitch = initialPitch;
            if (_shuttle != null && rotateMaxHeight > rotateMinHeight)
            {
                float heightT = Mathf.Clamp01((_shuttle.position.y - rotateMinHeight) / (rotateMaxHeight - rotateMinHeight));
                targetPitch = Mathf.Lerp(initialPitch, highLobTargetPitch, heightT);
            }
            _currentPitch = Mathf.SmoothDamp(_currentPitch, targetPitch, ref _pitchVelocity, Mathf.Max(0.05f, rotationDamping), Mathf.Infinity, dt);
            Quaternion desiredRot = Quaternion.Euler(_currentPitch, 0f, 0f);

            // 2) TargetGroupCM4-Follow (GroupAverage) + FramingTransposer (Horizontal DollyOnly, Zero DeadZone)
            ComputeTargetGroupFraming(baseFov, out Vector3 groupCenter, out float desiredDistance);

            // Cinemachine Damper.Damp equivalent: k = ln(10) / damping
            float dampRate = 2.302585f / Mathf.Max(0.05f, positionDamping);
            float dampAlpha = 1f - Mathf.Exp(-dampRate * dt);

            if (!_gameplayCameraInitialized)
            {
                _smoothedDistance = desiredDistance;
                _smoothedCameraPos = ComputeFramingCameraPosition(groupCenter, desiredRot, _smoothedDistance, baseFov);
                _gameplayCameraInitialized = true;
            }
            else
            {
                _smoothedDistance = Mathf.Lerp(_smoothedDistance, desiredDistance, dampAlpha);
                Vector3 rawDesiredPos = ComputeFramingCameraPosition(groupCenter, desiredRot, _smoothedDistance, baseFov);
                _smoothedCameraPos = Vector3.Lerp(_smoothedCameraPos, rawDesiredPos, dampAlpha);
            }

            Vector3 finalPos = _smoothedCameraPos;
            if (_smashPunch > 0.001f)
            {
                finalPos += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * (_smashPunch * 0.12f);
            }

            transform.position = finalPos;
            transform.rotation = desiredRot;
            if (_cam != null)
            {
                float targetFov = baseFov - _smashPunch * 4.5f;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 8f);
            }
        }

        private float GetOrientationBaseFov()
        {
            // 1:1 original ChangeFovWithOrientation (Comp &5426): Portrait = 60°, Landscape = 40°
            float aspect = _cam != null ? _cam.aspect : (Screen.height > 0 ? (float)Screen.width / Screen.height : 0.5625f);
            // Enforce original 60° portrait FOV even if serialized BattleScene.unity still holds old 46°
            float portraitFov = gameplayFov >= 52f ? gameplayFov : 60f;
            float landscapeFov = gameplayLandscapeFov >= 30f ? gameplayLandscapeFov : 40f;
            return aspect >= 1.0f ? landscapeFov : portraitFov;
        }

        private void ComputeTargetGroupFraming(float baseFov, out Vector3 groupCenter, out float desiredDistance)
        {
            // Default fallback if players aren't initialized yet (matches MainScene.unity TargetGroupCM4-Follow)
            Vector3 p1 = _playerOne != null ? _playerOne.position : new Vector3(0f, 0f, -3.58f);
            // Keep Y anchored near floor so Jump-Smash vertical arc does not jolt the whole horizon
            float anchorY = Mathf.Clamp(p1.y * 0.25f, 0f, 0.15f);
            float anchorZ = p1.z;

            // 1) PlayerOne (weight 2, radius 1)
            float totalWeight = playerOneWeight;
            float weightedX = p1.x * playerOneWeight;
            float minX = p1.x - playerOneRadius;
            float maxX = p1.x + playerOneRadius;

            // 2) ShuttleProjection (X follows Shuttle, Y/Z locked to PlayerOne; weight 2, radius 2)
            if (_shuttle != null)
            {
                float sx = Mathf.Clamp(_shuttle.position.x, -4.2f, 4.2f);
                totalWeight += shuttleProjectionWeight;
                weightedX += sx * shuttleProjectionWeight;
                minX = Mathf.Min(minX, sx - shuttleProjectionRadius);
                maxX = Mathf.Max(maxX, sx + shuttleProjectionRadius);
            }

            // 3) OpponnentProjection (X follows PlayerTwo, Y/Z locked to PlayerOne; weight 1, radius 1)
            if (_playerTwo != null)
            {
                float ox = Mathf.Clamp(_playerTwo.position.x, -3.5f, 3.5f);
                totalWeight += opponentProjectionWeight;
                weightedX += ox * opponentProjectionWeight;
                minX = Mathf.Min(minX, ox - opponentProjectionRadius);
                maxX = Mathf.Max(maxX, ox + opponentProjectionRadius);
            }

            groupCenter = new Vector3(weightedX / Mathf.Max(0.01f, totalWeight), anchorY, anchorZ);

            // 1:1 CinemachineFramingTransposer Horizontal Framing (AdjustmentMode = DollyOnly, MinDist=6..MaxDist=9)
            float groupWidth = Mathf.Max(2.5f, maxX - minX);
            float aspect = _cam != null ? _cam.aspect : 0.5625f;
            float halfTanV = Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
            float halfTanH = Mathf.Max(0.18f, halfTanV * aspect);
            float fitDistance = (groupWidth * 0.5f) / (halfTanH * Mathf.Max(0.5f, groupFramingSize));

            desiredDistance = Mathf.Clamp(fitDistance, minDistance, maxDistance);
        }

        private Vector3 ComputeFramingCameraPosition(Vector3 targetPos, Quaternion camRot, float distance, float fov)
        {
            Vector3 forward = camRot * Vector3.forward;
            Vector3 up = camRot * Vector3.up;

            // Place targetPos at normalized vertical screen coordinate `screenY` (0.75 = lower quarter of screen, 1:1 original)
            float halfFrustumHeight = distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float verticalOffset = (screenY - 0.5f) * 2f * halfFrustumHeight;

            return targetPos - forward * distance + up * verticalOffset;
        }
    }
}
