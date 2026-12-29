using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Badminton.Battle
{
    /// <summary>
    /// Desktop adapter for CharacterControlsSpeedDist2D and TapToMoveControls.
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
        private bool _movingFromKeyboard;
        private float ReferenceHeight => Mathf.Max(1f,Mathf.Min(Screen.height,Screen.width*16f/9f));
        private void OnDisable() => CancelPointer();
        private void OnApplicationFocus(bool focused) { if (!focused) CancelPointer(); }
        private void CancelPointer()
        {
            _movingFromKeyboard=false;
            _pointerDown=false;
            _swipeTriggered=false;
            if(swipeTrailLine)swipeTrailLine.enabled=false;
            if(tapToMoveIndicator)tapToMoveIndicator.gameObject.SetActive(false);
        }

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (tapToMoveIndicator != null) tapToMoveIndicator.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!InputEnabled || config == null || matchController == null || humanPlayer == null)
            {
                if (_pointerDown || _movingFromKeyboard) CancelPointer();
                return;
            }
            if (tapToMoveIndicator && tapToMoveIndicator.gameObject.activeSelf && !humanPlayer.MovingToTap)
                tapToMoveIndicator.gameObject.SetActive(false);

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

                Vector2 delta = _currentScreenPos - _startScreenPos;
                float elapsed = Mathf.Max(0f,Time.unscaledTime - _startTime);
                // A hold before a flick should not be counted towards the flick's speed.
                if (elapsed > config.swipeDurationDetection && delta.magnitude < config.minSwipeDist*ReferenceHeight)
                {
                    _startTime=Time.unscaledTime;
                    _startScreenPos=_currentScreenPos;
                    return;
                }
                float fastTriggerDist = ReferenceHeight*config.swipeDurationDetection*config.swipeSensitivity;
                if (!_swipeTriggered && delta.magnitude >= fastTriggerDist && elapsed >= config.minSwipeTotalSpeedDuration)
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
                    if (delta.magnitude <= config.tapMaxPixels*ReferenceHeight/960f && elapsed <= config.tapMaxDuration)
                    {
                        HandleTap(_currentScreenPos);
                    }
                    else if (delta.magnitude > Mathf.Max(config.tapMaxPixels*ReferenceHeight/960f,config.minSwipeDist*ReferenceHeight))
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

            if (mainCamera == null) return;
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane floor = new Plane(Vector3.up, Vector3.zero);
            if (floor.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                if (matchController.CurrentPhase==MatchPhase.WaitingForServe &&
                    matchController.CurrentServer==PlayerType.PlayerOne && hitPoint.z>=0f)
                {
                    matchController.RequestPlayerShoot(humanPlayer,new ShouldShootDetails
                    {
                        swipeDirection=Vector3.forward, normalizedSpeed=.55f, isServe=true
                    });
                    return;
                }
                if (hitPoint.z < 0f && config.tapToMove)
                {
                    hitPoint=humanPlayer.ClampTapTarget(hitPoint);
                    humanPlayer.CommandTapToMove(hitPoint);
                    if (tapToMoveIndicator != null)
                    {
                        tapToMoveIndicator.gameObject.SetActive(true);
                        tapToMoveIndicator.position = new Vector3(hitPoint.x, 0.04f, hitPoint.z);
                    }
                }
            }
        }

        // Use the short edge of the 9:16 play area to keep swipe speeds independent of desktop resolution.
        public static bool TrySwipe(BattleConfig cfg,Vector2 delta,float duration,float height,out ShouldShootDetails request)
        {
            request=default;
            if(!cfg || height<=0f || delta.sqrMagnitude<.001f)return false;
            float distance=delta.magnitude/height;
            if(distance<cfg.minSwipeDist)return false;
            distance=Mathf.Min(cfg.maxSwipeDist,distance);
            float dt=Mathf.Clamp(duration,cfg.minSwipeTotalSpeedDuration,cfg.maxSwipeTotalSpeedDuration);
            bool down=delta.y<0;
            float speed=distance*960f/Mathf.Max(.001f,dt);
            if(down)speed=Mathf.Min(cfg.maxDownSwipeSpeed,speed)*cfg.swipeDownSensitivityReduction;
            float power=Mathf.InverseLerp(cfg.minSwipeSpeed,cfg.maxSwipeSpeed,speed*cfg.swipeSensitivity);
            request.swipeDirection=new Vector3(delta.x,0,Mathf.Max(Mathf.Abs(delta.y),height*cfg.minSwipeDist)).normalized;
            request.normalizedSpeed=down?Mathf.Min(cfg.dropShotMaxSpeed,power):power;
            request.isDropSwipe=down;
            request.allowPerfectBonus=true;
            return true;
        }

        private void DispatchSwipe(Vector2 screenDelta, float duration)
        {
            if(!TrySwipe(config,screenDelta,duration,ReferenceHeight,out var request))return;
            // During Step 0 SubStep 0 frozen mid-air swipe prompt: require upward swipe, then immediately unpause & strike!
            if (matchController.shuttlecock != null && matchController.shuttlecock.IsTutorialPaused)
            {
                if (request.isDropSwipe) return;
                matchController.NotifyTutorialFirstSwipeTriggered();
            }

            request.isServe=matchController.CurrentPhase==MatchPhase.WaitingForServe && matchController.CurrentServer==PlayerType.PlayerOne;
            matchController.RequestPlayerShoot(humanPlayer,request);
        }

        private void HandleKeyboardDebugFallback()
        {
            // Optional desktop controls for rapid testing alongside mouse swipe
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
            {
                Vector3 nextPos = humanPlayer.transform.position + new Vector3(h, 0f, v).normalized * 1.2f;
                humanPlayer.CommandTapToMove(nextPos,_movingFromKeyboard);
                _movingFromKeyboard=true;
            }
            else _movingFromKeyboard=false;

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
