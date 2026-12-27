using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of CharacterControlsSpeedDist2D + TapToMoveControls.
    /// Handles touch & mouse swipe aiming (upward = drive/clear/smash, downward reflected = drop shot),
    /// tap-to-move repositioning on PlayerOne's court, swipe trail feedback, and desktop keyboard helpers.
    /// </summary>
    public class SwipeInputController : MonoBehaviour
    {
        public BattleConfig config;
        public MatchController matchController;
        public PlayerController humanPlayer;
        public Camera mainCamera;
        public Transform tapToMoveIndicator;
        public LineRenderer swipeTrailLine;

        public bool InputEnabled { get; set; } = true;

        private bool _pointerDown;
        private Vector2 _startScreenPos;
        private Vector2 _currentScreenPos;
        private float _startTime;
        private bool _swipeTriggered;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (tapToMoveIndicator != null) tapToMoveIndicator.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!InputEnabled || config == null || matchController == null || humanPlayer == null)
                return;

            HandlePointerInput();
            HandleKeyboardDebugFallback();
        }

        private void HandlePointerInput()
        {
            // Ignore clicks on UI buttons (debug switcher, rematch, pause)
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                _pointerDown = true;
                _swipeTriggered = false;
                _startScreenPos = Input.mousePosition;
                _currentScreenPos = _startScreenPos;
                _startTime = Time.unscaledTime;
                UpdateSwipeVisual(true);
            }

            if (_pointerDown && Input.GetMouseButton(0))
            {
                _currentScreenPos = Input.mousePosition;
                UpdateSwipeVisual(true);

                // Only trigger mid-swipe once the player has made a decisive long flick (never cut short at 61px!)
                Vector2 delta = _currentScreenPos - _startScreenPos;
                float elapsed = Mathf.Max(Time.unscaledTime - _startTime, 0.01f);
                float fastTriggerDist = Mathf.Max(config.minSwipeDistPixels * 5.5f, Screen.height * 0.16f);
                if (!_swipeTriggered && delta.magnitude >= fastTriggerDist && elapsed >= 0.05f)
                {
                    if (humanPlayer.CurrentState != PlayerStateKind.Serving && IsShuttleRightInZone())
                    {
                        DispatchSwipe(delta, elapsed);
                        _swipeTriggered = true;
                    }
                }
            }

            if (_pointerDown && Input.GetMouseButtonUp(0))
            {
                _currentScreenPos = Input.mousePosition;
                Vector2 delta = _currentScreenPos - _startScreenPos;
                float elapsed = Mathf.Max(Time.unscaledTime - _startTime, 0.01f);
                UpdateSwipeVisual(false);

                if (!_swipeTriggered)
                {
                    if (delta.magnitude <= config.tapMaxPixels && elapsed <= config.tapMaxDuration)
                    {
                        HandleTap(_currentScreenPos);
                    }
                    else if (delta.magnitude >= config.minSwipeDistPixels)
                    {
                        DispatchSwipe(delta, elapsed);
                    }
                }

                _pointerDown = false;
                _swipeTriggered = false;
            }
        }

        private bool IsShuttleRightInZone()
        {
            if (matchController == null || matchController.shuttlecock == null || !matchController.shuttlecock.IsInFlight)
                return false;
            ShotZone z = ShotZoneEvaluator.FindShotZone(humanPlayer.transform, matchController.shuttlecock.transform.position, config, false);
            return z != ShotZone.None && (z & ShotZone.Miss) == 0;
        }

        private void HandleTap(Vector2 screenPos)
        {
            // During frozen mid-air first-swipe tutorial, ignore accidental taps so player performs actual upward swipe
            if (matchController.shuttlecock != null && matchController.shuttlecock.IsTutorialPaused)
                return;

            // During serve, tapping also performs a quick normal serve if user prefers
            if (matchController.CurrentPhase == MatchPhase.WaitingForServe && matchController.CurrentServer == PlayerType.PlayerOne)
            {
                matchController.RequestPlayerShoot(humanPlayer, new ShouldShootDetails
                {
                    swipeDirection = new Vector3(0f, 0f, 1f),
                    normalizedSpeed = 0.55f,
                    isServe = true
                });
                return;
            }

            if (mainCamera == null) return;
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane floor = new Plane(Vector3.up, Vector3.zero);
            if (floor.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                if (hitPoint.z < 0f)
                {
                    humanPlayer.CommandTapToMove(hitPoint);
                    if (tapToMoveIndicator != null)
                    {
                        tapToMoveIndicator.gameObject.SetActive(true);
                        tapToMoveIndicator.position = new Vector3(hitPoint.x, 0.04f, hitPoint.z);
                    }
                }
            }
        }

        /// <summary>
        /// Exact 1:1 port of CharacterControlsSpeedDist2D.CalculateSwipe:
        /// Downward swipe reflects across horizontal axis and scales by swipeDownSensitivityReduction (0.15) -> DropShot!
        /// </summary>
        private void DispatchSwipe(Vector2 screenDelta, float duration)
        {
            bool isDropSwipe = screenDelta.y < 0f;

            // During Step 0 SubStep 0 frozen mid-air swipe prompt: require upward swipe, then immediately unpause & strike!
            if (matchController.shuttlecock != null && matchController.shuttlecock.IsTutorialPaused)
            {
                if (isDropSwipe) return;
                matchController.NotifyTutorialFirstSwipeTriggered();
            }

            Vector2 effectiveDelta = screenDelta;

            if (isDropSwipe)
            {
                // Reflect downward swipe vertically and scale down speed -> delicate net drop shot
                effectiveDelta.y = -effectiveDelta.y;
                effectiveDelta *= config.swipeDownSensitivityReduction;
            }

            float screenScale = Mathf.Max(Screen.height, 640f);
            float distNorm = Mathf.Clamp01(screenDelta.magnitude / (screenScale * 0.20f));
            float speedPxPerSec = screenDelta.magnitude / Mathf.Max(duration, 0.05f);
            float speedNorm = Mathf.Clamp01(speedPxPerSec / (screenScale * 1.35f));
            float normalizedSpeed = Mathf.Clamp01((distNorm * 0.50f + speedNorm * 0.50f) * (config.swipeSensitivity / 0.75f));

            if (isDropSwipe)
                normalizedSpeed = Mathf.Min(normalizedSpeed * 0.3f, config.dropShotMaxSpeed * 0.9f);

            // Map 2D screen swipe (x = right, y = forward into court) to 3D world XZ direction
            Vector3 worldDir = new Vector3(effectiveDelta.x, 0f, Mathf.Max(effectiveDelta.y, 12f)).normalized;

            matchController.RequestPlayerShoot(humanPlayer, new ShouldShootDetails
            {
                swipeDirection = worldDir,
                normalizedSpeed = normalizedSpeed,
                isDropSwipe = isDropSwipe,
                isServe = matchController.CurrentPhase == MatchPhase.WaitingForServe && matchController.CurrentServer == PlayerType.PlayerOne,
                allowPerfectBonus = true
            });
        }

        private void HandleKeyboardDebugFallback()
        {
            // Optional desktop controls for rapid testing alongside mouse swipe
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
            {
                Vector3 nextPos = humanPlayer.transform.position + new Vector3(h, 0f, v).normalized * 1.2f;
                humanPlayer.CommandTapToMove(nextPos);
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                Vector3 aim = new Vector3(h * 0.65f, 0f, 1f).normalized;
                matchController.RequestPlayerShoot(humanPlayer, new ShouldShootDetails
                {
                    swipeDirection = aim,
                    normalizedSpeed = 0.78f,
                    isDropSwipe = false,
                    isServe = matchController.CurrentPhase == MatchPhase.WaitingForServe && matchController.CurrentServer == PlayerType.PlayerOne,
                    allowPerfectBonus = true
                });
            }
            else if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.K))
            {
                Vector3 aim = new Vector3(h * 0.55f, 0f, 1f).normalized;
                matchController.RequestPlayerShoot(humanPlayer, new ShouldShootDetails
                {
                    swipeDirection = aim,
                    normalizedSpeed = 0.12f,
                    isDropSwipe = true,
                    isServe = false,
                    allowPerfectBonus = true
                });
            }
        }

        private void UpdateSwipeVisual(bool active)
        {
            if (swipeTrailLine == null || mainCamera == null) return;
            swipeTrailLine.enabled = active;
            if (!active) return;

            Vector3 p0 = mainCamera.ScreenToWorldPoint(new Vector3(_startScreenPos.x, _startScreenPos.y, 4f));
            Vector3 p1 = mainCamera.ScreenToWorldPoint(new Vector3(_currentScreenPos.x, _currentScreenPos.y, 4f));
            swipeTrailLine.positionCount = 2;
            swipeTrailLine.SetPosition(0, p0);
            swipeTrailLine.SetPosition(1, p1);
        }
    }
}
