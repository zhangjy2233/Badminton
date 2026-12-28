using UnityEngine;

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

        [Header("Home Menu Showcase Camera")]
        public Vector3 homePosition = new Vector3(0f, 1.95f, -7.25f);
        public Vector3 homeEuler = new Vector3(11.5f, 0f, 0f);
        public float homeFov = 42f;

        // Exact 1:1 HomeScene.unity "Cameras/Virtual Camera Store" transform & FOV (non-serialized so Inspector never overrides!)
        private static readonly Vector3 WardrobeCamPosition = new Vector3(-0.5f, 2.0f, -11.46f);
        private static readonly Vector3 WardrobeCamEuler = new Vector3(18.0f, 10.0f, 0.0f);
        private const float WardrobeCamFov = 45.0f;

        private Transform _playerOne;
        private Transform _shuttle;
        private Camera _cam;
        private bool _isEndView;
        private bool _isHomeView;
        private bool _isWardrobeView;
        private float _smashPunch;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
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
        }

        public void SetHomeShowcaseView()
        {
            _isHomeView = true;
            _isWardrobeView = false;
            _isEndView = false;
        }

        public void SetWardrobeShowcaseView()
        {
            _isWardrobeView = true;
            _isHomeView = false;
            _isEndView = false;
            transform.position = WardrobeCamPosition;
            transform.rotation = Quaternion.Euler(WardrobeCamEuler);
            if (_cam != null) _cam.fieldOfView = WardrobeCamFov;
        }

        public void SetEndCameraView()
        {
            _isHomeView = false;
            _isWardrobeView = false;
            _isEndView = true;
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
                transform.position = Vector3.Lerp(transform.position, WardrobeCamPosition, Time.deltaTime * 6f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(WardrobeCamEuler), Time.deltaTime * 6f);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, WardrobeCamFov, Time.deltaTime * 6f);
                return;
            }

            if (_isHomeView)
            {
                transform.position = Vector3.Lerp(transform.position, homePosition, Time.deltaTime * 4f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(homeEuler), Time.deltaTime * 4f);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, homeFov, Time.deltaTime * 4f);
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
