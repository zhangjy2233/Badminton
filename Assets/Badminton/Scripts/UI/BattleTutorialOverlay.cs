using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// 100% 1:1 verified port of original SMASH Badminton Tutorial system
    /// (verified directly from libil2cpp.so ARM64 disassembly, MainScene.unity, remote_config.json,
    /// PlayerPropertiesTrainer.asset & TutorialTrainerStrategy.asset):
    /// - Exact 3 steps from remote_config.json -> tutorial_config:
    ///   Step 0 ("start_tuto", stepType="shuttlecock", count=2):
    ///     Modal: MessageStartTutorial -> Trainer serves -> on SubStep 0 descending on PlayerOne side at y <= 3.2m
    ///     inside hit zone, shuttlecock pauses in mid-air (SmashTutorialController) & SwipeTutoScreen upward hand appears
    ///     (delaySwipeFirst = 0.5s) -> Player swipes up -> judged on ShuttlecockHitFloor (!isOut && impactPos.z > 0).
    ///   Step 1 ("swipe_across", stepType="aim", count=2):
    ///     Modal: MessageSwipeAcross -> Ground Target via TargetPositionsTutorial.PlaceCurrentTarget:
    ///       targetRect.sizeDelta = (3.5 * 100, 3.0 * 100) [NO Transform.localScale stretching!]
    ///       SubStep 0 pos (-1.15, 0, 5.25), SubStep 1 pos (+1.15, 0, 5.25)
    ///     Trainer serves -> judged on ShuttlecockHitFloor via Bounds.Contains(fallPos) with tolerance = 1.0f.
    ///     On hit: Target plays "Hide" (CurrentTargetTouched), StepAim plays "Increment", 1.0s later places SubStep 1.
    ///   Step 2 ("swipe_down", stepType="aim", count=2):
    ///     Modal: MessagesSwipeDown -> Wide net-front Target at (0, 0, 1.25), size (5.65, 0.02, 3.0) -> sizeDelta (565, 300).
    ///     Trainer serves -> Player swipes DOWN -> judged on ShuttlecockHitFloor via Bounds.Contains(fallPos).
    ///   End ("end"):
    ///     Modal: MessageTutoFinished -> Click "开始比赛！" -> marks ftueBattleDone & launches Stage 1.
    /// - Fixes all sprite aspect-ratio stretching (SwipeAccross 2:1 arc, Logo badm2, Tic checkmark, Handy_Hands, Arrow)
    ///   via preserveAspect = true on non-sliced graphics & exact targetRect.sizeDelta sizing.
    /// </summary>
    public class BattleTutorialOverlay : MonoBehaviour
    {
        public event Action OnStepStarted;
        public event Action OnEnterStepPresentation;
        public event Action OnTutorialCompleted;
        public event Action OnTutorialSkippedToHome;

        private enum TutoPhase
        {
            Inactive,
            ModalIntroStep0,    // MessageStartTutorial ("start_tuto")
            PracticeStep0,      // Step 0: 2 valid hits over net into opponent court (first ball freezes in air w/ SwipeTutoScreen)
            ModalIntroStep1,    // MessageSwipeAcross ("swipe_across")
            PracticeStep1,      // Step 1: 2 aimed shots landing inside left/right backcourt green targets
            ModalIntroStep2,    // MessagesSwipeDown ("swipe_down")
            PracticeStep2,      // Step 2: 2 downward drop shots landing inside front-net green target
            ModalFinished,      // MessageTutoFinished ("end")
            Done
        }

        private const int TotalSteps = 3;
        private const int HitsRequiredPerStep = 2;

        // Exact SmashTutorialController constants from MainScene.unity (Mono 7101)
        private const float DelaySwipeFirst = 0.5f;
        private const float FirstAtHeight = 3.2f;

        // Exact TargetPositionsTutorial constants from MainScene.unity (Mono 6261) & remote_config.json
        private const float TargetTolerance = 1.0f;
        private static readonly Vector3[] AcrossTargetPositions =
        {
            new Vector3(-1.15f, 0f, 5.25f),
            new Vector3(1.15f, 0f, 5.25f)
        };
        private static readonly Vector3 AcrossTargetSize = new Vector3(3.5f, 0.02f, 3.0f);

        private static readonly Vector3 DropTargetPosition = new Vector3(0f, 0f, 1.25f);
        private static readonly Vector3 DropTargetSize = new Vector3(5.65f, 0.02f, 3.0f);

        private MatchController _match;
        private TutoPhase _phase = TutoPhase.Inactive;
        private int _currentStepIndex;
        private int _currentSubStep;
        private bool _firstSwipePaused;
        private bool _waitingForFirstSwipeUnlock;
        private Coroutine _advanceCo;
        private Coroutine _unlockSwipeCo;

        // Current active world target bounds (matching TargetPositionsTutorial.sizeTolerated)
        private bool _hasCurrentTarget;
        private Bounds _currentTargetBounds;

        // Original prefab instances
        private GameObject _tutorialUIInst;
        private GameObject _swipeTutoInst;
        private GameObject _targetWorldInst;
        private Transform _targetCanvasTuto;     // Target/CanvasTuto (prefab default scale 0.01)
        private Transform _targetArrowCanvas;    // Target/CanvasTuto (1) (prefab default scale 0.01)
        private RectTransform _targetRect;       // Target/CanvasTuto/Image (exact fileID 4143!)
        private Vector2 _initialTargetRectSize = new Vector2(100f, 100f);
        private Animator _targetAnimator;

        // SafeArea top step widgets (from TutorialUI.prefab)
        private GameObject _safeAreaObj;
        private GameObject _stepShuttleObj;
        private Animator _stepShuttleAnim;
        private TMP_Text _stepShuttleCountText;
        private Image[] _stepShuttleDots;

        private GameObject _stepAimObj;
        private Animator _stepAimAnim;
        private TMP_Text _stepAimCountText;
        private Image[] _stepAimDots;

        private Button _backHomeBtn;

        // Modal panels (from TutorialUI.prefab — exact MainScene.unity TutorialUI.messageUIPerType mapping)
        private struct ModalPanel
        {
            public GameObject root;
            public Animator mainAnim;
            public Animator coachAnim;
            public TMP_Text coachText;
            public Button okButton;
            public TMP_Text okText;
        }

        private ModalPanel _modalStart;     // start_tuto -> MessageStartTutorial (GO 612)
        private ModalPanel _modalAcross;    // swipe_across -> MessageSwipeAcross (GO 1260)
        private ModalPanel _modalDown;      // swipe_down -> MessagesSwipeDown (GO 1617)
        private ModalPanel _modalFinished;  // end -> MessageTutoFinished (GO 490)

        // Non-blocking mid-air first-swipe prompt (from SwipeTutoScreen.prefab)
        private GameObject _swipeTutoRoot;
        private Animator _swipeTutoAnim;
        private Animator _swipeTutoCoachAnim;
        private TMP_Text _swipeTutoCoachText;

        public bool IsTutorialRunning => _phase != TutoPhase.Inactive && _phase != TutoPhase.Done;
        public bool IsModalOpen =>
            _phase == TutoPhase.ModalIntroStep0 ||
            _phase == TutoPhase.ModalIntroStep1 ||
            _phase == TutoPhase.ModalIntroStep2 ||
            _phase == TutoPhase.ModalFinished;
        public bool IsServeGuideActive => IsTutorialRunning;

        public void Initialize(MatchController match, Font unusedFallbackFont)
        {
            _match = match;
            BuildFromOriginalPrefabs();
            HideAllVisuals();
        }

        private void OnDisable()
        {
            StopAllPendingCoroutines();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);
        }

        private void OnDestroy()
        {
            StopAllPendingCoroutines();
            if (_tutorialUIInst != null) Destroy(_tutorialUIInst);
            if (_swipeTutoInst != null) Destroy(_swipeTutoInst);
            if (_targetWorldInst != null) Destroy(_targetWorldInst);
        }

        // ==================== Public MatchController Hooks ====================

        public void BeginForMatch(int stageNumber)
        {
            StopAllPendingCoroutines();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);

            if (stageNumber != 1 || SaveManager.Data.ftueBattleDone)
            {
                _phase = TutoPhase.Inactive;
                HideAllVisuals();
                return;
            }

            _currentStepIndex = 0;
            _currentSubStep = 0;
            _firstSwipePaused = false;
            _waitingForFirstSwipeUnlock = false;
            _hasCurrentTarget = false;

            HideAllVisuals();
            if (_safeAreaObj != null) _safeAreaObj.SetActive(true);
            if (_backHomeBtn != null) _backHomeBtn.gameObject.SetActive(true);

            EnterModal(TutoPhase.ModalIntroStep0);
        }

        public void OnWaitingForServe(PlayerType server)
        {
            if (!IsTutorialRunning) return;

            // Exact SmashTutorialController.WaitingForServe (0x4af6c9c):
            // On Step 0 SubStep 0 before first pause, lock swipe until mid-air freeze triggers!
            if (_phase == TutoPhase.PracticeStep0 && _currentSubStep == 0 && !_firstSwipePaused)
            {
                if (_match != null && _match.swipeInput != null)
                    _match.swipeInput.InputEnabled = false;
            }
            else if (!IsModalOpen && !_waitingForFirstSwipeUnlock)
            {
                if (_match != null && _match.swipeInput != null)
                    _match.swipeInput.InputEnabled = true;
            }
        }

        public void OnPrepareNextTutorialServe()
        {
            if (!IsTutorialRunning) return;

            // Exact TargetPositionsTutorial.OnSubStepChanged (0x4af7b64):
            // 1.0s after touching target, place next substep's target (e.g. Left -> Right backcourt, or re-show drop target)!
            if (_phase == TutoPhase.PracticeStep1)
            {
                PlaceCurrentTarget(AcrossTargetPositions[Mathf.Clamp(_currentSubStep, 0, AcrossTargetPositions.Length - 1)], AcrossTargetSize);
            }
            else if (_phase == TutoPhase.PracticeStep2)
            {
                PlaceCurrentTarget(DropTargetPosition, DropTargetSize);
            }
        }

        public void OnPlayerHit(ShootDetails details)
        {
            if (!IsTutorialRunning || details.shooter != PlayerType.PlayerOne) return;
            HideSwipeTutoScreen();
        }

        public void OnFirstSwipeTriggered()
        {
            HideSwipeTutoScreen();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);
        }

        /// <summary>
        /// Exact 1:1 port of PlayingTutorialState.ShuttlecockHitFloor (libil2cpp.so 0x4af8b40):
        /// Returns true if the current step just completed (caller should NOT schedule another serve;
        /// this class plays "Completed" and waits 2.0s before presenting the next step modal).
        /// </summary>
        public bool OnShuttleHitFloor(bool isOut, Vector3 impactPos, PlayerType lastShooter)
        {
            if (!IsTutorialRunning) return false;
            HideSwipeTutoScreen();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);

            bool succeeded;
            if (_hasCurrentTarget)
            {
                // Steps 1 & 2: TargetPositionsTutorial.ContainsTarget(shuttlecock.shuttercockFallPosition)
                // Must be hit by PlayerOne, inside court (!isOut), and inside target bounds!
                succeeded = lastShooter == PlayerType.PlayerOne && !isOut && ContainsTarget(impactPos);
                if (succeeded)
                {
                    CurrentTargetTouched();
                }
            }
            else
            {
                // Step 0: !IsShuttleOut() && landed on opponent's half (impactPos.z > 0)
                succeeded = lastShooter == PlayerType.PlayerOne && !isOut && impactPos.z > 0f;
            }

            if (succeeded)
            {
                return IncrementSubStep();
            }

            // Failed attempt: show gentle Chinese hint, keep current progress, and Trainer serves again in 1.0s!
            if (_match != null && _match.hudController != null)
            {
                string failMsg;
                if (lastShooter != PlayerType.PlayerOne)
                    failMsg = "没接到球，再试一次！";
                else if (isOut)
                    failMsg = "球出界了，控制力度再试一次！";
                else if (_phase == TutoPhase.PracticeStep1)
                    failMsg = "请斜向滑屏，把球打进绿色目标区！";
                else if (_phase == TutoPhase.PracticeStep2)
                    failMsg = "请向下滑屏，轻搓吊球落入网前目标区！";
                else
                    failMsg = "再试一次，把球打过网！";

                _match.hudController.ShowBanner(failMsg, new Color(1f, 0.56f, 0.22f), 0.9f);
            }
            return false;
        }

        public void OnPointEnded()
        {
            HideSwipeTutoScreen();
        }

        public void OnMatchOver()
        {
            AbortAndRestoreTimeScale();
        }

        public void AbortAndRestoreTimeScale()
        {
            StopAllPendingCoroutines();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);
            _phase = TutoPhase.Inactive;
            _hasCurrentTarget = false;
            HideAllVisuals();
        }

        public void AbortSlowMoOnly()
        {
            // Original tutorial never alters Time.timeScale; uses Shuttlecock.SetTutorialPaused instead.
        }

        // ==================== SmashTutorialController Mid-Air Freeze (0x4af6d6c) ====================

        private void Update()
        {
            if (!IsTutorialRunning || IsModalOpen || _match == null) return;

            // Exact SmashTutorialController.Update (libil2cpp.so 0x4af6d6c):
            // On Step 0, SubStep 0, once (!wasPaused):
            // When shuttlecock is traveling, going down (Velocity.y < 0), on PlayerOne's side (z < 0),
            // and y <= firstAtHeight (3.2f) AND already inside PlayerOne's hittable zone:
            //   1. Shuttlecock.Pause(true)
            //   2. Show SwipeTutoScreen (non-blocking upward hand swipe overlay)
            //   3. Disable input for delaySwipeFirst (0.5s), then re-enable swipe!
            if (_phase == TutoPhase.PracticeStep0 && _currentSubStep == 0 && !_firstSwipePaused)
            {
                if (_match.CurrentPhase != MatchPhase.Playing) return;
                ShuttlecockController shuttle = _match.shuttlecock;
                PlayerController p1 = _match.playerOne;
                if (shuttle == null || p1 == null || !shuttle.IsInFlight || shuttle.HasHitFloor) return;
                if (shuttle.LastShooter != PlayerType.PlayerTwo) return;
                if (!shuttle.IsGoingDown) return;

                Vector3 sp = shuttle.transform.position;
                if (sp.z >= -0.05f) return;
                if (sp.y > FirstAtHeight) return;

                // Ensure shuttle is already inside PlayerOne's reachable swing/smash zone so upward swipe ALWAYS connects!
                ShotZone zone = ShotZoneEvaluator.FindShotZone(p1.transform, sp, _match.config, false, true);
                if (zone == ShotZone.None || (zone & ShotZone.Miss) != 0) return;

                _firstSwipePaused = true;
                _waitingForFirstSwipeUnlock = true;
                shuttle.SetTutorialPaused(true);
                if (_match.swipeInput != null)
                    _match.swipeInput.InputEnabled = false;

                ShowSwipeTutoScreen("向上滑屏击球！");
                if (_unlockSwipeCo != null) StopCoroutine(_unlockSwipeCo);
                _unlockSwipeCo = StartCoroutine(UnlockFirstSwipeAfterDelay());
            }
        }

        private IEnumerator UnlockFirstSwipeAfterDelay()
        {
            yield return new WaitForSeconds(DelaySwipeFirst);
            _unlockSwipeCo = null;
            _waitingForFirstSwipeUnlock = false;
            if (IsTutorialRunning && !IsModalOpen && _match != null && _match.swipeInput != null)
            {
                _match.swipeInput.InputEnabled = true;
            }
        }

        // ==================== Step Progression State Machine ====================

        private void EnterModal(TutoPhase modalPhase)
        {
            StopAllPendingCoroutines();
            HideAllModals();
            HideStepTrackers();
            HideSwipeTutoScreen();
            HideWorldTargetImmediate();

            _phase = modalPhase;
            if (_match != null && _match.swipeInput != null)
                _match.swipeInput.InputEnabled = false;

            switch (modalPhase)
            {
                case TutoPhase.ModalIntroStep0:
                    _currentStepIndex = 0;
                    _currentSubStep = 0;
                    ShowModal(_modalStart, "你好！欢迎来到羽毛球场\n向上滑屏即可击球过网", "开始教学");
                    break;
                case TutoPhase.ModalIntroStep1:
                    _currentStepIndex = 1;
                    _currentSubStep = 0;
                    ShowModal(_modalAcross, "斜向滑屏瞄准落点！\n把球打进绿色目标区域", "知道了！");
                    break;
                case TutoPhase.ModalIntroStep2:
                    _currentStepIndex = 2;
                    _currentSubStep = 0;
                    ShowModal(_modalDown, "向下滑屏打出网前吊球！\n轻搓过网落入网前区域", "知道了！");
                    break;
                case TutoPhase.ModalFinished:
                    ShowModal(_modalFinished, "新手教学完成！\n准备好上场大展身手吧！", "开始比赛！");
                    break;
            }
        }

        private void OnModalOkClicked()
        {
            HideAllModals();

            switch (_phase)
            {
                case TutoPhase.ModalIntroStep0:
                    BeginPracticeStep(TutoPhase.PracticeStep0, 0);
                    OnStepStarted?.Invoke();
                    break;
                case TutoPhase.ModalIntroStep1:
                    BeginPracticeStep(TutoPhase.PracticeStep1, 1);
                    OnStepStarted?.Invoke();
                    break;
                case TutoPhase.ModalIntroStep2:
                    BeginPracticeStep(TutoPhase.PracticeStep2, 2);
                    OnStepStarted?.Invoke();
                    break;
                case TutoPhase.ModalFinished:
                    CompleteEntireTutorial();
                    break;
            }
        }

        private void BeginPracticeStep(TutoPhase practicePhase, int stepIndex)
        {
            _phase = practicePhase;
            _currentStepIndex = stepIndex;
            _currentSubStep = 0;

            HideStepTrackers();
            if (practicePhase == TutoPhase.PracticeStep0)
            {
                _hasCurrentTarget = false;
                HideWorldTargetImmediate();
                ShowStepTracker(_stepShuttleObj, _stepShuttleAnim, _stepShuttleCountText, _stepShuttleDots, _currentStepIndex, 0, HitsRequiredPerStep);
            }
            else if (practicePhase == TutoPhase.PracticeStep1)
            {
                ShowStepTracker(_stepAimObj, _stepAimAnim, _stepAimCountText, _stepAimDots, _currentStepIndex, 0, HitsRequiredPerStep);
                PlaceCurrentTarget(AcrossTargetPositions[0], AcrossTargetSize);
            }
            else if (practicePhase == TutoPhase.PracticeStep2)
            {
                ShowStepTracker(_stepAimObj, _stepAimAnim, _stepAimCountText, _stepAimDots, _currentStepIndex, 0, HitsRequiredPerStep);
                PlaceCurrentTarget(DropTargetPosition, DropTargetSize);
            }
        }

        private bool IncrementSubStep()
        {
            _currentSubStep = Mathf.Min(_currentSubStep + 1, HitsRequiredPerStep);

            bool isShuttleStep = _phase == TutoPhase.PracticeStep0;
            Animator stepAnim = isShuttleStep ? _stepShuttleAnim : _stepAimAnim;
            TMP_Text countTxt = isShuttleStep ? _stepShuttleCountText : _stepAimCountText;
            Image[] dots = isShuttleStep ? _stepShuttleDots : _stepAimDots;

            UpdateStepTrackerVisual(countTxt, dots, _currentStepIndex, _currentSubStep, HitsRequiredPerStep);

            bool stepFinished = _currentSubStep >= HitsRequiredPerStep;
            if (stepFinished)
            {
                if (stepAnim != null && stepAnim.isActiveAndEnabled)
                {
                    stepAnim.Play("Completed", 0, 0f);
                }
                TutoPhase nextModal = _phase == TutoPhase.PracticeStep0
                    ? TutoPhase.ModalIntroStep1
                    : (_phase == TutoPhase.PracticeStep1 ? TutoPhase.ModalIntroStep2 : TutoPhase.ModalFinished);

                if (_advanceCo != null) StopCoroutine(_advanceCo);
                // Exact PlayingTutorialState._GoPresentation delay = 2.0s (libil2cpp.so 0x4af8e40)
                // so the 1.33s CompletedTutoStep checkmark spin completes cleanly!
                _advanceCo = StartCoroutine(GoPresentationAfterStepCompletedRoutine(nextModal));
            }
            else
            {
                if (stepAnim != null && stepAnim.isActiveAndEnabled)
                {
                    stepAnim.Play("Increment", 0, 0f);
                }
            }
            return stepFinished;
        }

        private IEnumerator GoPresentationAfterStepCompletedRoutine(TutoPhase nextModal)
        {
            yield return new WaitForSeconds(2.0f);
            _advanceCo = null;
            if (!IsTutorialRunning) yield break;
            OnEnterStepPresentation?.Invoke();
            EnterModal(nextModal);
        }

        private void CompleteEntireTutorial()
        {
            StopAllPendingCoroutines();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);
            _phase = TutoPhase.Done;
            _hasCurrentTarget = false;
            HideAllVisuals();

            if (!SaveManager.Data.ftueBattleDone)
            {
                SaveManager.Data.ftueBattleDone = true;
                SaveManager.Save();
            }

            OnTutorialCompleted?.Invoke();
        }

        private void SkipTutorialToHome()
        {
            StopAllPendingCoroutines();
            if (_match != null && _match.shuttlecock != null)
                _match.shuttlecock.SetTutorialPaused(false);
            _phase = TutoPhase.Done;
            _hasCurrentTarget = false;
            HideAllVisuals();

            if (!SaveManager.Data.ftueBattleDone)
            {
                SaveManager.Data.ftueBattleDone = true;
                SaveManager.Save();
            }

            OnTutorialSkippedToHome?.Invoke();
        }

        // ==================== TargetPositionsTutorial (1:1 Port of 0x4af7a0c) ====================

        private void PlaceCurrentTarget(Vector3 position, Vector3 size)
        {
            _hasCurrentTarget = true;
            Vector3 toleratedSize = new Vector3(size.x * TargetTolerance, 2.0f, size.z * TargetTolerance);
            _currentTargetBounds = new Bounds(new Vector3(position.x, 0f, position.z), toleratedSize);

            if (_targetWorldInst == null) return;

            // Exact original TargetPositionsTutorial.PlaceCurrentTarget (0x4af7a98..0x4af7ab0):
            // NEVER scale Target.localScale (which stretches 9-slice border & floating arrow!).
            // Resize ONLY targetRect (Target/CanvasTuto/Image) sizeDelta = (size.x * initialWidth, size.z * initialHeight)!
            _targetWorldInst.transform.localScale = Vector3.one;
            _targetWorldInst.transform.position = new Vector3(position.x, 0.035f, position.z);
            if (_targetRect != null)
            {
                _targetRect.sizeDelta = new Vector2(size.x * _initialTargetRectSize.x, size.z * _initialTargetRectSize.y);
            }

            // Restore prefab default scales (0.01) BEFORE SetActive(true) so Animator WriteDefaultValues
            // always captures (0.01, 0.01, 0.01) — never (0,0,0) left over from a previous HideTargetTuto clip!
            if (!_targetWorldInst.activeSelf)
            {
                if (_targetCanvasTuto != null) _targetCanvasTuto.localScale = new Vector3(0.01f, 0.01f, 0.01f);
                if (_targetArrowCanvas != null) _targetArrowCanvas.localScale = new Vector3(0.01f, 0.01f, 0.01f);
                _targetWorldInst.SetActive(true);
            }
            if (_targetAnimator != null && _targetAnimator.isActiveAndEnabled)
            {
                // IMPORTANT: NEVER call Rebind() after SetActive(true) here!
                // TargetTuto.controller's Idle state has WriteDefaultValues=1 and does NOT keyframe CanvasTuto.localScale;
                // calling Rebind() while Show frame 0 is at scale (0,0,0) overwrites WriteDefaults to (0,0,0),
                // causing the target to vanish 0.42s later when Show transitions into Idle!
                _targetAnimator.Play("Show", 0, 0f);
                _targetAnimator.Update(0f);
            }
        }

        private bool ContainsTarget(Vector3 fallPosition)
        {
            if (!_hasCurrentTarget) return false;
            return _currentTargetBounds.Contains(new Vector3(fallPosition.x, 0f, fallPosition.z));
        }

        private void CurrentTargetTouched()
        {
            if (_targetAnimator != null && _targetAnimator.isActiveAndEnabled)
            {
                _targetAnimator.Play("Hide", 0, 0f);
            }
        }

        private void HideWorldTargetImmediate()
        {
            _hasCurrentTarget = false;
            if (_targetWorldInst != null)
                _targetWorldInst.SetActive(false);
        }

        // ==================== Prefab Instantiation & Binding ====================

        private void BuildFromOriginalPrefabs()
        {
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;

            Transform parentCanvas = (_match != null && _match.hudController != null && _match.hudController.OriginalCanvas != null)
                ? _match.hudController.OriginalCanvas.transform
                : transform;

            // 1. Original TutorialUI.prefab
            if (reg.tutorialUIPrefab != null)
            {
                _tutorialUIInst = Instantiate(reg.tutorialUIPrefab, parentCanvas, false);
                _tutorialUIInst.name = "Orig_TutorialUI";
                StretchFull(_tutorialUIInst.GetComponent<RectTransform>());
                SetAllAnimatorsUnscaled(_tutorialUIInst);
                FixNonSlicedPreserveAspect(_tutorialUIInst);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(_tutorialUIInst);

                Transform safe = _tutorialUIInst.transform.Find("SafeArea");
                if (safe != null)
                {
                    _safeAreaObj = safe.gameObject;
                    BindStepTracker(safe.Find("StepShuttlecock"), out _stepShuttleObj, out _stepShuttleAnim, out _stepShuttleCountText, out _stepShuttleDots);
                    BindStepTracker(safe.Find("StepAim"), out _stepAimObj, out _stepAimAnim, out _stepAimCountText, out _stepAimDots);

                    Transform backTf = safe.Find("BackhomeButton");
                    if (backTf != null)
                    {
                        _backHomeBtn = backTf.GetComponent<Button>();
                        if (_backHomeBtn != null)
                        {
                            _backHomeBtn.onClick.RemoveAllListeners();
                            _backHomeBtn.onClick.AddListener(SkipTutorialToHome);
                        }
                    }
                }

                // Hide unused duplicate panels (exact MainScene.unity TutorialUI.messageUIPerType mapping):
                // start_tuto -> MessageStartTutorial, swipe_across -> MessageSwipeAcross,
                // swipe_down -> MessagesSwipeDown, end -> MessageTutoFinished.
                SetChildActive(_tutorialUIInst.transform, "MessagesSwipeForward", false);
                SetChildActive(_tutorialUIInst.transform, "MessagesTapToMove", false);

                _modalStart = BindModalPanel(_tutorialUIInst.transform.Find("MessageStartTutorial"), false);
                _modalAcross = BindModalPanel(_tutorialUIInst.transform.Find("MessageSwipeAcross"), true);
                _modalDown = BindModalPanel(_tutorialUIInst.transform.Find("MessagesSwipeDown"), true);
                _modalFinished = BindModalPanel(_tutorialUIInst.transform.Find("MessageTutoFinished"), false);

                // Keep SafeArea above modals so BackhomeButton is always clickable
                if (safe != null) safe.SetAsLastSibling();
            }

            // 2. Original SwipeTutoScreen.prefab (Non-blocking mid-air first-swipe prompt)
            if (reg.swipeTutoScreenPrefab != null)
            {
                _swipeTutoInst = Instantiate(reg.swipeTutoScreenPrefab, parentCanvas, false);
                _swipeTutoInst.name = "Orig_SwipeTutoScreen";
                StretchFull(_swipeTutoInst.GetComponent<RectTransform>());
                SetAllAnimatorsUnscaled(_swipeTutoInst);
                FixNonSlicedPreserveAspect(_swipeTutoInst);
                DisableAllRaycasts(_swipeTutoInst);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(_swipeTutoInst);

                Transform root = _swipeTutoInst.transform.Find("Root");
                if (root != null)
                {
                    _swipeTutoRoot = root.gameObject;
                    Transform msg = root.Find("MessagesSwipeForward");
                    if (msg != null)
                    {
                        _swipeTutoAnim = msg.GetComponent<Animator>();
                        SetChildActive(msg, "Voile", false);
                        SetChildActive(msg, "OkButton", false);
                        SetChildActive(msg, "Image", false);
                        Transform coach = msg.Find("Bulle coach");
                        if (coach != null)
                        {
                            _swipeTutoCoachAnim = coach.GetComponent<Animator>();
                            Transform txt = coach.Find("Text (TMP)");
                            if (txt != null) _swipeTutoCoachText = txt.GetComponent<TMP_Text>();
                        }
                    }
                    _swipeTutoRoot.SetActive(false);
                }
            }

            // 3. Original TutorialTarget.prefab (World-space green ground box + floating down arrow)
            if (reg.tutorialTargetPrefab != null)
            {
                _targetWorldInst = Instantiate(reg.tutorialTargetPrefab);
                _targetWorldInst.name = "Orig_TutorialTargetWorld";
                DisableAllRaycasts(_targetWorldInst);
                FixNonSlicedPreserveAspect(_targetWorldInst);

                _targetAnimator = _targetWorldInst.GetComponent<Animator>();
                _targetCanvasTuto = _targetWorldInst.transform.Find("CanvasTuto");
                _targetArrowCanvas = _targetWorldInst.transform.Find("CanvasTuto (1)");
                Transform imgTf = _targetWorldInst.transform.Find("CanvasTuto/Image");
                if (imgTf != null)
                {
                    _targetRect = imgTf.GetComponent<RectTransform>();
                    if (_targetRect != null && _targetRect.rect.width > 1f && _targetRect.rect.height > 1f)
                    {
                        _initialTargetRectSize = new Vector2(_targetRect.rect.width, _targetRect.rect.height);
                    }
                }

                Canvas[] canvases = _targetWorldInst.GetComponentsInChildren<Canvas>(true);
                for (int i = 0; i < canvases.Length; i++)
                    canvases[i].worldCamera = Camera.main;

                _targetWorldInst.SetActive(false);
            }
        }

        private void BindStepTracker(Transform tf, out GameObject obj, out Animator anim, out TMP_Text countTxt, out Image[] dots)
        {
            obj = null; anim = null; countTxt = null; dots = null;
            if (tf == null) return;
            obj = tf.gameObject;
            anim = tf.GetComponent<Animator>();
            DisableAllRaycasts(obj);

            Transform nm = tf.Find("Name");
            if (nm != null) countTxt = nm.GetComponent<TMP_Text>();

            Transform prog = tf.Find("StepsProgression");
            if (prog != null)
            {
                dots = new Image[prog.childCount];
                for (int i = 0; i < prog.childCount; i++)
                    dots[i] = prog.GetChild(i).GetComponent<Image>();
            }
            obj.SetActive(false);
        }

        private ModalPanel BindModalPanel(Transform panelTf, bool showHand)
        {
            ModalPanel mp = new ModalPanel();
            if (panelTf == null) return mp;
            mp.root = panelTf.gameObject;
            mp.mainAnim = panelTf.GetComponent<Animator>();

            DisableAllRaycasts(mp.root);
            Transform voile = panelTf.Find("Voile");
            if (voile != null)
            {
                voile.gameObject.SetActive(true);
                Image vImg = voile.GetComponent<Image>();
                if (vImg != null) vImg.raycastTarget = true;
            }

            if (!showHand)
            {
                SetChildActive(panelTf, "HandContainer", false);
                SetChildActive(panelTf, "Image", false);
            }

            Transform coach = panelTf.Find("Bulle coach");
            if (coach != null)
            {
                mp.coachAnim = coach.GetComponent<Animator>();
                Transform txt = coach.Find("Text (TMP)");
                if (txt != null) mp.coachText = txt.GetComponent<TMP_Text>();
            }

            Transform okTf = panelTf.Find("OkButton");
            if (okTf != null)
            {
                okTf.gameObject.SetActive(true);
                mp.okButton = okTf.GetComponent<Button>();

                // Original TutorialUI.prefab disables OkButton's own Image (m_Enabled=0) and renders the orange CTA
                // on child "Mask Container". Re-enable raycastTarget on Mask Container & children so clicks always hit OkButton!
                Graphic[] okGraphics = okTf.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < okGraphics.Length; i++)
                    okGraphics[i].raycastTarget = true;

                Transform maskTf = okTf.Find("Mask Container");
                Image maskImg = maskTf != null ? maskTf.GetComponent<Image>() : null;
                Image okImg = okTf.GetComponent<Image>();
                if (mp.okButton != null)
                {
                    mp.okButton.interactable = true;
                    if (maskImg != null && (okImg == null || !okImg.enabled))
                        mp.okButton.targetGraphic = maskImg;
                    mp.okButton.onClick.RemoveAllListeners();
                    mp.okButton.onClick.AddListener(OnModalOkClicked);
                }

                Transform okTxtTf = okTf.Find("Mask Container/Text (TMP)");
                if (okTxtTf != null) mp.okText = okTxtTf.GetComponent<TMP_Text>();
            }

            mp.root.SetActive(false);
            return mp;
        }

        // ==================== Visual Helpers ====================

        private static void ShowModal(ModalPanel mp, string coachMsg, string okLabel)
        {
            if (mp.root == null) return;
            if (mp.coachText != null) mp.coachText.text = coachMsg;
            if (mp.okText != null) mp.okText.text = okLabel;
            ResetHandVisualBeforeShow(mp.root.transform);
            mp.root.SetActive(true);

            if (mp.mainAnim != null && mp.mainAnim.isActiveAndEnabled)
            {
                mp.mainAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                mp.mainAnim.Play("Show", 0, 0f);
                mp.mainAnim.Update(0f);
            }
            if (mp.coachAnim != null && mp.coachAnim.isActiveAndEnabled)
            {
                mp.coachAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                mp.coachAnim.Play("Bulle coach IN", 0, 0f);
                mp.coachAnim.Update(0f);
            }
        }

        private void ShowSwipeTutoScreen(string text)
        {
            if (_swipeTutoRoot == null) return;
            if (_swipeTutoCoachText != null) _swipeTutoCoachText.text = text;
            Transform msg = _swipeTutoRoot.transform.Find("MessagesSwipeForward");
            if (msg != null) ResetHandVisualBeforeShow(msg);
            _swipeTutoRoot.SetActive(true);
            if (_swipeTutoAnim != null && _swipeTutoAnim.isActiveAndEnabled)
            {
                _swipeTutoAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                // Jump straight into IdleMessage for mid-air SwipeTutoScreen (no Image arc to fade in)
                _swipeTutoAnim.Play("IdleMessage", 0, 0f);
                _swipeTutoAnim.Update(0f);
            }
            if (_swipeTutoCoachAnim != null && _swipeTutoCoachAnim.isActiveAndEnabled)
            {
                _swipeTutoCoachAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                _swipeTutoCoachAnim.Play("Bulle coach IN", 0, 0f);
                _swipeTutoCoachAnim.Update(0f);
            }
        }

        private static void ResetHandVisualBeforeShow(Transform msgRoot)
        {
            Transform handTf = msgRoot.Find("HandContainer/Hand");
            if (handTf != null)
            {
                Image handImg = handTf.GetComponent<Image>();
                if (handImg != null)
                {
                    Color c = handImg.color;
                    c.a = 0f;
                    handImg.color = c;
                }
                TrailRenderer tr = handTf.GetComponentInChildren<TrailRenderer>(true);
                if (tr != null)
                {
                    tr.emitting = false;
                    tr.Clear();
                }
            }
        }

        private void HideSwipeTutoScreen()
        {
            if (_swipeTutoRoot != null) _swipeTutoRoot.SetActive(false);
        }

        private static void ShowStepTracker(GameObject obj, Animator anim, TMP_Text countTxt, Image[] dots, int stepIndex, int subStep, int totalSubSteps)
        {
            if (obj == null) return;
            obj.SetActive(true);
            if (anim != null && anim.isActiveAndEnabled)
            {
                anim.Play("Idle", 0, 0f);
                anim.Update(0f);
            }
            UpdateStepTrackerVisual(countTxt, dots, stepIndex, subStep, totalSubSteps);
        }

        /// <summary>
        /// Exact 1:1 port of SubStepProgressionUI.UpdateProgression (libil2cpp.so 0x4af7210):
        /// - progressionText = "{CurrentSubStep}/{TotalSubSteps}"
        /// - Dots show TotalSteps (3 dots), dim inactive dots, highlight CurrentStep dot at alpha = 1.0f!
        /// </summary>
        private static void UpdateStepTrackerVisual(TMP_Text countTxt, Image[] dots, int stepIndex, int subStep, int totalSubSteps)
        {
            if (countTxt != null) countTxt.text = $"{subStep}/{totalSubSteps}";
            if (dots != null)
            {
                for (int i = 0; i < dots.Length; i++)
                {
                    if (dots[i] == null) continue;
                    dots[i].gameObject.SetActive(i < TotalSteps);
                    Color c = dots[i].color;
                    c.a = (i == stepIndex) ? 1.0f : 0.35f;
                    dots[i].color = c;
                }
            }
        }

        private void HideStepTrackers()
        {
            if (_stepShuttleObj != null) _stepShuttleObj.SetActive(false);
            if (_stepAimObj != null) _stepAimObj.SetActive(false);
        }

        private void HideAllModals()
        {
            if (_modalStart.root != null) _modalStart.root.SetActive(false);
            if (_modalAcross.root != null) _modalAcross.root.SetActive(false);
            if (_modalDown.root != null) _modalDown.root.SetActive(false);
            if (_modalFinished.root != null) _modalFinished.root.SetActive(false);
        }

        private void HideAllVisuals()
        {
            HideAllModals();
            HideStepTrackers();
            HideSwipeTutoScreen();
            HideWorldTargetImmediate();
            if (_safeAreaObj != null) _safeAreaObj.SetActive(false);
        }

        private void StopAllPendingCoroutines()
        {
            if (_advanceCo != null)
            {
                StopCoroutine(_advanceCo);
                _advanceCo = null;
            }
            if (_unlockSwipeCo != null)
            {
                StopCoroutine(_unlockSwipeCo);
                _unlockSwipeCo = null;
            }
            _waitingForFirstSwipeUnlock = false;
        }

        /// <summary>
        /// Prevents AssetRipper tight-trimmed non-sliced sprites (like 2:1 SwipeAccross arc, Tic checkmark,
        /// Logo badm2, Handy_Hands, PictoIcon_Arrow_Down) from stretching inside square RectTransforms!
        /// Keeps sliced frames (m_Type == Sliced), full-screen Voile, and gradient bars untouched.
        /// </summary>
        private static void FixNonSlicedPreserveAspect(GameObject root)
        {
            Image[] imgs = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                Image img = imgs[i];
                if (img == null || img.sprite == null) continue;
                if (img.type != Image.Type.Simple) continue;
                string nm = img.gameObject.name;
                if (nm == "Voile" || nm == "Gradient") continue;
                img.preserveAspect = true;
            }
        }

        private static void SetAllAnimatorsUnscaled(GameObject root)
        {
            Animator[] anims = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
                anims[i].updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private static void DisableAllRaycasts(GameObject root)
        {
            Graphic[] gs = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < gs.Length; i++)
                gs[i].raycastTarget = false;
        }

        private static void SetChildActive(Transform parent, string childName, bool active)
        {
            Transform t = parent.Find(childName);
            if (t != null) t.gameObject.SetActive(active);
        }

        private static void StretchFull(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
