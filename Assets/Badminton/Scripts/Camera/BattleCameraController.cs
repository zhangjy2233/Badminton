using UnityEngine;
using UnityEngine.Rendering;

namespace Badminton.Battle
{
    /// <summary>
    /// 1:1 camera controller matching MainScene.unity CM v6 (0, 5.266, -11.764, pitch 20°)
    /// and End Camera (0, 1.824, -4.821, pitch 15.36°) with dynamic follow & smash punch.
    /// </summary>
    public class BattleCameraController : MonoBehaviour
    {
        [Header("Gameplay Camera (Exact CM v6 Transform)")]
        public Vector3 gameplayBasePosition = new Vector3(0f, 5.266f, -11.764f);
        public Vector3 gameplayBaseEuler = new Vector3(20f, 0f, 0f);
        public float gameplayFov = 46f;
        public float followXWeight = 0.22f;
        public float followZWeight = 0.08f;
        public float smoothSpeed = 4.5f;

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
        private Transform _shuttle;
        private Camera _cam;
        private Light _mainDirectionalLight;
        private bool _isEndView;
        private bool _isHomeView;
        private bool _isWardrobeView;
        private float _smashPunch;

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

        public void Initialize(Transform playerOneTransform, Transform shuttleTransform)
        {
            _playerOne = playerOneTransform;
            _shuttle = shuttleTransform;
            SetGameplayView();
        }

        public void SetGameplayView()
        {
            _isEndView = false;
            _isHomeView = false;
            _isWardrobeView = false;
            transform.position = gameplayBasePosition;
            transform.rotation = Quaternion.Euler(gameplayBaseEuler);
            if (_cam != null) _cam.fieldOfView = gameplayFov;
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

            float targetX = 0f;
            float targetZOff = 0f;
            if (_playerOne != null)
            {
                targetX += _playerOne.position.x * followXWeight;
                targetZOff += (_playerOne.position.z + 3.5f) * followZWeight;
            }
            if (_shuttle != null)
            {
                targetX += _shuttle.position.x * 0.08f;
            }

            Vector3 desiredPos = gameplayBasePosition + new Vector3(Mathf.Clamp(targetX, -1.2f, 1.2f), 0f, Mathf.Clamp(targetZOff, -0.6f, 0.6f));
            if (_smashPunch > 0.001f)
            {
                desiredPos += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * (_smashPunch * 0.12f);
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * smoothSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(gameplayBaseEuler), Time.deltaTime * smoothSpeed);
            if (_cam != null)
            {
                float targetFov = gameplayFov - _smashPunch * 4.5f;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 8f);
            }
        }
    }
}
