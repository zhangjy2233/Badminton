using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of original SMASH Badminton 3-step interactive tutorial (from remote_config.json -> tutorial_config)
    /// using 100% authentic original prefabs & Animator Controllers (all localized in Chinese):
    /// - Step 0 (swipe_forward, 2x): MessagesSwipeForward (SwipeMessageTuto.overrideController) + StepShuttlecock (0/2 -> Completed) + SwipeTutoScreen serve hand
    /// - Step 1 (swipe_across, 2x):  MessageSwipeAcross (SwipeAcrossTuto.overrideController) + StepAim (0/2 -> Completed) + TutorialTarget at (-1.15, 0, 5.25) & (+1.15, 0, 5.25)
    /// - Step 2 (swipe_down, 2x):    MessagesSwipeDown (SwipeDownMessageTuto.overrideController) + StepAim (0/2 -> Completed) + TutorialTarget at (0, 0, 1.25) net drop zone
    /// - Finish (end):               MessageTutoFinished ("新手教学完成！" + "开始比赛！") -> transitions seamlessly into official Stage 1!
    /// </summary>
    public class BattleTutorialOverlay : MonoBehaviour
    {
        public event Action OnTutorialCompleted;
        public event Action OnTutorialSkippedToHome;

        private enum TutoPhase
        {
            Inactive,
            ModalIntroStep0,    // MessagesSwipeForward modal ("向上滑屏发球与击球")
            PracticeStep0,      // Complete 2 upward hits/serves
            ModalIntroStep1,    // MessageSwipeAcross modal ("斜向滑屏瞄准目标区")
            PracticeStep1,      // Complete 2 angled shots into left/right backcourt targets
            ModalIntroStep2,    // MessagesSwipeDown modal ("向下滑屏打出网前吊球")
            PracticeStep2,      // Complete 2 downward drop shots into front net target
            ModalFinished,      // MessageTutoFinished modal ("新手教学完成！")
            Done
        }

        private const int HitsRequiredPerStep = 2;

        // Exact coordinates from original remote_config.json -> tutorial_config
        private static readonly Vector3[] AcrossTargetPositions =
        {
            new Vector3(-1.15f, 0.03f, 5.25f),
            new Vector3(1.15f, 0.03f, 5.25f)
        };
        private static readonly Vector3 DropTargetPosition = new Vector3(0f, 0.03f, 1.25f);

        private MatchController _match;
        private TutoPhase _phase = TutoPhase.Inactive;
        private int _stepProgress;
        private bool _ownsTimeScalePause;
        private bool _ownsSlowMo;
        private float _slowMoElapsedReal;
        private bool _slowMoUsedInCurrentStep;
        private Coroutine _advanceCo;

        // Original prefab instances
        private GameObject _tutorialUIInst;
        private GameObject _swipeTutoInst;
        private GameObject _targetWorldInst;

        // SafeArea top step widgets (from TutorialUI.prefab)
        private GameObject _safeAreaObj;
        private GameObject _stepShuttleObj;
        private Animator _stepShuttleAnim;
        private TMP_Text _stepShuttleCountText;
        private GameObject _stepShuttleCompleted;
        private Image[] _stepShuttleDots;

        private GameObject _stepAimObj;
        private Animator _stepAimAnim;
        private TMP_Text _stepAimCountText;
        private GameObject _stepAimCompleted;
        private Image[] _stepAimDots;

        private Button _backHomeBtn;

        // Modal panels (from TutorialUI.prefab)
        private struct ModalPanel
        {
            public GameObject root;
            public Animator mainAnim;
            public Animator coachAnim;
            public TMP_Text coachText;
            public Button okButton;
            public TMP_Text okText;
        }

        private ModalPanel _modalForward;
        private ModalPanel _modalAcross;
        private ModalPanel _modalDown;
        private ModalPanel _modalFinished;

        // Non-blocking serve hand hint (from SwipeTutoScreen.prefab)
        private GameObject _serveHintRoot;
        private Animator _serveHintSwipeAnim;
        private Animator _serveHintCoachAnim;
        private TMP_Text _serveHintCoachText;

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
            RestoreTimeScaleIfOwned();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleIfOwned();
            if (_tutorialUIInst != null) Destroy(_tutorialUIInst);
            if (_swipeTutoInst != null) Destroy(_swipeTutoInst);
            if (_targetWorldInst != null) Destroy(_targetWorldInst);
        }

        // ==================== Public MatchController Hooks ====================

        public void BeginForMatch(int stageNumber)
        {
            StopPendingAdvance();
            RestoreTimeScaleIfOwned();

            if (stageNumber != 1 || SaveManager.Data.ftueBattleDone)
            {
                _phase = TutoPhase.Inactive;
                HideAllVisuals();
                return;
            }

            // Start the exact original 3-step tutorial!
            _stepProgress = 0;
            _slowMoUsedInCurrentStep = false;
            HideAllVisuals();
            if (_safeAreaObj != null) _safeAreaObj.SetActive(true);
            if (_backHomeBtn != null) _backHomeBtn.gameObject.SetActive(true);

            EnterModal(TutoPhase.ModalIntroStep0);
        }

        public void OnWaitingForServe(PlayerType server)
        {
            AbortSlowMoOnly();
            if (!IsTutorialRunning)
            {
                HideServeHint();
                return;
            }

            // Show non-blocking upward serve hand hint on Step 0 while waiting for player serve
            if (_phase == TutoPhase.PracticeStep0 && server == PlayerType.PlayerOne && _stepProgress == 0)
            {
                ShowServeHint("向上滑屏发球！");
            }
            else if (_phase == TutoPhase.PracticeStep1 && server == PlayerType.PlayerOne)
            {
                ShowServeHint("先向上发球，再用斜滑打向地面靶区！");
            }
            else if (_phase == TutoPhase.PracticeStep2 && server == PlayerType.PlayerOne)
            {
                ShowServeHint("先向上发球，回球时向下滑屏搓网前吊球！");
            }
            else
            {
                HideServeHint();
            }
        }

        public void OnPlayerHit(ShootDetails details)
        {
            if (!IsTutorialRunning || details.shooter != PlayerType.PlayerOne) return;

            HideServeHint();
            AbortSlowMoOnly();

            if (_advanceCo != null) return; // Already transitioning to next step

            switch (_phase)
            {
                case TutoPhase.PracticeStep0:
                {
                    // Step 0 (swipe_forward): any upward serve/shot counts!
                    if (!details.isDropSwipe)
                    {
                        IncrementCurrentStepProgress();
                    }
                    break;
                }
                case TutoPhase.PracticeStep1:
                {
                    // Step 1 (swipe_across): non-serve, non-drop shot aimed toward highlighted left/right backcourt target
                    if (!details.isServe && !details.isDropSwipe)
                    {
                        Vector3 tgt = AcrossTargetPositions[Mathf.Clamp(_stepProgress, 0, AcrossTargetPositions.Length - 1)];
                        Vector3 landing = _match != null && _match.shuttlecock != null
                            ? _match.shuttlecock.PredictedTargetPoint
                            : Vector3.zero;
                        bool aimedCorrectHalf = (tgt.x < 0f && (landing.x < 0.9f || details.swipeDirection.x < -0.10f))
                                             || (tgt.x > 0f && (landing.x > -0.9f || details.swipeDirection.x > 0.10f));
                        if (aimedCorrectHalf)
                        {
                            IncrementCurrentStepProgress();
                        }
                    }
                    break;
                }
                case TutoPhase.PracticeStep2:
                {
                    // Step 2 (swipe_down): downward drop-shot swipe toward the front net target!
                    bool isDrop = details.isDropSwipe ||
                                  (details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0;
                    if (!details.isServe && isDrop)
                    {
                        IncrementCurrentStepProgress();
                    }
                    break;
                }
            }
        }

        public void OnPointEnded()
        {
            AbortSlowMoOnly();
            HideServeHint();
        }

        public void OnMatchOver()
        {
            AbortAndRestoreTimeScale();
        }

        public void AbortAndRestoreTimeScale()
        {
            StopPendingAdvance();
            RestoreTimeScaleIfOwned();
            _phase = TutoPhase.Inactive;
            HideAllVisuals();
        }

        public void AbortSlowMoOnly()
        {
            if (_ownsSlowMo)
            {
                _ownsSlowMo = false;
                if (!_ownsTimeScalePause && Time.timeScale > 0.001f)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void RestoreTimeScaleIfOwned()
        {
            bool owned = _ownsSlowMo || _ownsTimeScalePause;
            _ownsSlowMo = false;
            _ownsTimeScalePause = false;
            if (owned)
            {
                Time.timeScale = 1f;
            }
        }

        private void StopPendingAdvance()
        {
            if (_advanceCo != null)
            {
                StopCoroutine(_advanceCo);
                _advanceCo = null;
            }
        }

        private void Update()
        {
            if (!IsTutorialRunning || _match == null) return;
            if (IsModalOpen) return;
            if (Time.timeScale <= 0.001f) return;

            // Gentle first-return bullet-time assist in Step 1 (across) & Step 2 (swipe down)
            // so brand-new players have a comfortable window to try diagonal swipe & downward drop swipe!
            if ((_phase == TutoPhase.PracticeStep1 || _phase == TutoPhase.PracticeStep2) && !_slowMoUsedInCurrentStep)
            {
                if (!_ownsSlowMo)
                {
                    TryStartGentleSlowMo();
                }
                else
                {
                    _slowMoElapsedReal += Time.unscaledDeltaTime;
                    if (_slowMoElapsedReal >= 2.2f)
                    {
                        _slowMoUsedInCurrentStep = true;
                        AbortSlowMoOnly();
                    }
                }
            }
        }

        private void TryStartGentleSlowMo()
        {
            if (_match.CurrentPhase != MatchPhase.Playing) return;
            ShuttlecockController shuttle = _match.shuttlecock;
            PlayerController p1 = _match.playerOne;
            if (shuttle == null || p1 == null || !shuttle.IsInFlight || shuttle.HasHitFloor) return;
            if (shuttle.LastShooter != PlayerType.PlayerTwo) return;

            ShotZone zone = ShotZoneEvaluator.FindShotZone(p1.transform, shuttle.transform.position, _match.config, false, true);
            bool inHitZone = zone != ShotZone.None && (zone & ShotZone.Miss) == 0;
            if (inHitZone && shuttle.transform.position.y > 0.45f)
            {
                _ownsSlowMo = true;
                _slowMoElapsedReal = 0f;
                Time.timeScale = 0.28f;
            }
        }

        // ==================== Step Progression State Machine ====================

        private void EnterModal(TutoPhase modalPhase)
        {
            AbortSlowMoOnly();
            HideAllModals();
            HideServeHint();
            HideWorldTarget();

            _phase = modalPhase;
            _ownsTimeScalePause = true;
            Time.timeScale = 0f;
            if (_match != null && _match.swipeInput != null)
                _match.swipeInput.InputEnabled = false;

            switch (modalPhase)
            {
                case TutoPhase.ModalIntroStep0:
                    ShowModal(_modalForward, "向上滑屏发球与击球！\n连续完成 2 次向上挥拍", "开始教学");
                    break;
                case TutoPhase.ModalIntroStep1:
                    ShowModal(_modalAcross, "斜向滑屏瞄准落点！\n把球打向对面高亮目标区", "知道了！");
                    break;
                case TutoPhase.ModalIntroStep2:
                    ShowModal(_modalDown, "向下滑屏打出网前吊球！\n轻搓过网落入网前区域", "知道了！");
                    break;
                case TutoPhase.ModalFinished:
                    HideStepTrackers();
                    ShowModal(_modalFinished, "新手教学完成！\n你已掌握全部核心技巧，上场吧！", "开始比赛！");
                    break;
            }
        }

        private void OnModalOkClicked()
        {
            HideAllModals();
            _ownsTimeScalePause = false;
            Time.timeScale = 1f;
            if (_match != null && _match.swipeInput != null)
                _match.swipeInput.InputEnabled = true;

            switch (_phase)
            {
                case TutoPhase.ModalIntroStep0:
                    BeginPracticeStep(TutoPhase.PracticeStep0);
                    break;
                case TutoPhase.ModalIntroStep1:
                    BeginPracticeStep(TutoPhase.PracticeStep1);
                    break;
                case TutoPhase.ModalIntroStep2:
                    BeginPracticeStep(TutoPhase.PracticeStep2);
                    break;
                case TutoPhase.ModalFinished:
                    CompleteEntireTutorial();
                    break;
            }
        }

        private void BeginPracticeStep(TutoPhase practicePhase)
        {
            _phase = practicePhase;
            _stepProgress = 0;
            _slowMoUsedInCurrentStep = false;

            HideStepTrackers();
            if (practicePhase == TutoPhase.PracticeStep0)
            {
                ShowStepTracker(_stepShuttleObj, _stepShuttleCountText, _stepShuttleCompleted, _stepShuttleDots, 0, HitsRequiredPerStep);
                HideWorldTarget();
            }
            else if (practicePhase == TutoPhase.PracticeStep1)
            {
                ShowStepTracker(_stepAimObj, _stepAimCountText, _stepAimCompleted, _stepAimDots, 0, HitsRequiredPerStep);
                ShowWorldTarget(AcrossTargetPositions[0], new Vector3(1.15f, 1f, 1.15f));
            }
            else if (practicePhase == TutoPhase.PracticeStep2)
            {
                ShowStepTracker(_stepAimObj, _stepAimCountText, _stepAimCompleted, _stepAimDots, 0, HitsRequiredPerStep);
                ShowWorldTarget(DropTargetPosition, new Vector3(1.75f, 1f, 1.10f));
            }

            if (_match != null && _match.CurrentPhase == MatchPhase.WaitingForServe && _match.CurrentServer == PlayerType.PlayerOne)
            {
                OnWaitingForServe(PlayerType.PlayerOne);
            }
        }

        private void IncrementCurrentStepProgress()
        {
            _stepProgress = Mathf.Min(_stepProgress + 1, HitsRequiredPerStep);
            _slowMoUsedInCurrentStep = true;

            bool isShuttleStep = _phase == TutoPhase.PracticeStep0;
            Animator stepAnim = isShuttleStep ? _stepShuttleAnim : _stepAimAnim;
            TMP_Text countTxt = isShuttleStep ? _stepShuttleCountText : _stepAimCountText;
            GameObject compObj = isShuttleStep ? _stepShuttleCompleted : _stepAimCompleted;
            Image[] dots = isShuttleStep ? _stepShuttleDots : _stepAimDots;

            UpdateStepTrackerVisual(countTxt, compObj, dots, _stepProgress, HitsRequiredPerStep);

            if (_stepProgress >= HitsRequiredPerStep)
            {
                if (compObj != null) compObj.SetActive(true);
                if (stepAnim != null && stepAnim.isActiveAndEnabled)
                {
                    stepAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                    stepAnim.Play("Completed", 0, 0f);
                }
                HideWorldTarget();
                TutoPhase nextModal = _phase == TutoPhase.PracticeStep0
                    ? TutoPhase.ModalIntroStep1
                    : (_phase == TutoPhase.PracticeStep1 ? TutoPhase.ModalIntroStep2 : TutoPhase.ModalFinished);
                _advanceCo = StartCoroutine(AdvanceAfterStepCompletedRoutine(nextModal));
            }
            else
            {
                if (stepAnim != null && stepAnim.isActiveAndEnabled)
                {
                    stepAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                    stepAnim.Play("Increment", 0, 0f);
                }
                // Move Step 1 target from left backcourt -> right backcourt for Hit #2!
                if (_phase == TutoPhase.PracticeStep1 && _stepProgress < AcrossTargetPositions.Length)
                {
                    ShowWorldTarget(AcrossTargetPositions[_stepProgress], new Vector3(1.15f, 1f, 1.15f));
                }
            }
        }

        private IEnumerator AdvanceAfterStepCompletedRoutine(TutoPhase nextModal)
        {
            yield return new WaitForSecondsRealtime(1.05f);
            _advanceCo = null;
            if (!IsTutorialRunning) yield break;
            EnterModal(nextModal);
        }

        private void CompleteEntireTutorial()
        {
            StopPendingAdvance();
            RestoreTimeScaleIfOwned();
            _phase = TutoPhase.Done;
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
            StopPendingAdvance();
            RestoreTimeScaleIfOwned();
            _phase = TutoPhase.Done;
            HideAllVisuals();

            if (!SaveManager.Data.ftueBattleDone)
            {
                SaveManager.Data.ftueBattleDone = true;
                SaveManager.Save();
            }

            OnTutorialSkippedToHome?.Invoke();
        }

        // ==================== Prefab Instantiation & Binding ====================

        private void BuildFromOriginalPrefabs()
        {
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;

            Transform parentCanvas = (_match != null && _match.hudController != null && _match.hudController.OriginalCanvas != null)
                ? _match.hudController.OriginalCanvas.transform
                : transform;

            // 1. Original TutorialUI.prefab (All step trackers + 4 modal screens with original hand & coach bubble animators)
            if (reg.tutorialUIPrefab != null)
            {
                _tutorialUIInst = Instantiate(reg.tutorialUIPrefab, parentCanvas, false);
                _tutorialUIInst.name = "Orig_TutorialUI";
                StretchFull(_tutorialUIInst.GetComponent<RectTransform>());
                SetAllAnimatorsUnscaled(_tutorialUIInst);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(_tutorialUIInst);

                Transform safe = _tutorialUIInst.transform.Find("SafeArea");
                if (safe != null)
                {
                    _safeAreaObj = safe.gameObject;
                    BindStepTracker(safe.Find("StepShuttlecock"), out _stepShuttleObj, out _stepShuttleAnim, out _stepShuttleCountText, out _stepShuttleCompleted, out _stepShuttleDots);
                    BindStepTracker(safe.Find("StepAim"), out _stepAimObj, out _stepAimAnim, out _stepAimCountText, out _stepAimCompleted, out _stepAimDots);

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

                // Hide unused MessageStartTutorial & MessagesTapToMove so we follow exact remote_config.json 3-step sequence
                SetChildActive(_tutorialUIInst.transform, "MessageStartTutorial", false);
                SetChildActive(_tutorialUIInst.transform, "MessagesTapToMove", false);

                _modalForward = BindModalPanel(_tutorialUIInst.transform.Find("MessagesSwipeForward"), true);
                _modalAcross = BindModalPanel(_tutorialUIInst.transform.Find("MessageSwipeAcross"), true);
                _modalDown = BindModalPanel(_tutorialUIInst.transform.Find("MessagesSwipeDown"), true);
                _modalFinished = BindModalPanel(_tutorialUIInst.transform.Find("MessageTutoFinished"), false);

                // Keep SafeArea (BackhomeButton + Step trackers) rendered above modals so BackhomeButton is always clickable
                if (safe != null) safe.SetAsLastSibling();
            }

            // 2. Original SwipeTutoScreen.prefab (Non-blocking serve hand swipe hint)
            if (reg.swipeTutoScreenPrefab != null)
            {
                _swipeTutoInst = Instantiate(reg.swipeTutoScreenPrefab, parentCanvas, false);
                _swipeTutoInst.name = "Orig_SwipeTutoScreen";
                StretchFull(_swipeTutoInst.GetComponent<RectTransform>());
                SetAllAnimatorsUnscaled(_swipeTutoInst);
                DisableAllRaycasts(_swipeTutoInst);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(_swipeTutoInst);

                Transform root = _swipeTutoInst.transform.Find("Root");
                if (root != null)
                {
                    _serveHintRoot = root.gameObject;
                    Transform msg = root.Find("MessagesSwipeForward");
                    if (msg != null)
                    {
                        _serveHintSwipeAnim = msg.GetComponent<Animator>();
                        SetChildActive(msg, "Voile", false);
                        SetChildActive(msg, "OkButton", false);
                        SetChildActive(msg, "Image", false);
                        Transform coach = msg.Find("Bulle coach");
                        if (coach != null)
                        {
                            _serveHintCoachAnim = coach.GetComponent<Animator>();
                            Transform txt = coach.Find("Text (TMP)");
                            if (txt != null) _serveHintCoachText = txt.GetComponent<TMP_Text>();
                        }
                    }
                    _serveHintRoot.SetActive(false);
                }
            }

            // 3. Original TutorialTarget.prefab (World-space glowing ground bullseye target ring)
            if (reg.tutorialTargetPrefab != null)
            {
                _targetWorldInst = Instantiate(reg.tutorialTargetPrefab);
                _targetWorldInst.name = "Orig_TutorialTargetWorld";
                DisableAllRaycasts(_targetWorldInst);
                Canvas[] canvases = _targetWorldInst.GetComponentsInChildren<Canvas>(true);
                for (int i = 0; i < canvases.Length; i++)
                    canvases[i].worldCamera = Camera.main;
                _targetWorldInst.SetActive(false);
            }
        }

        private void BindStepTracker(Transform tf, out GameObject obj, out Animator anim, out TMP_Text countTxt, out GameObject compObj, out Image[] dots)
        {
            obj = null; anim = null; countTxt = null; compObj = null; dots = null;
            if (tf == null) return;
            obj = tf.gameObject;
            anim = tf.GetComponent<Animator>();
            DisableAllRaycasts(obj);

            Transform nm = tf.Find("Name");
            if (nm != null) countTxt = nm.GetComponent<TMP_Text>();
            Transform cp = tf.Find("Completed");
            if (cp != null) compObj = cp.gameObject;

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

            // Disable raycast on non-interactive decorations, keep Voile & OkButton (including Mask Container!) interactive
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
                {
                    okGraphics[i].raycastTarget = true;
                }

                Transform maskTf = okTf.Find("Mask Container");
                Image maskImg = maskTf != null ? maskTf.GetComponent<Image>() : null;
                Image okImg = okTf.GetComponent<Image>();
                if (mp.okButton != null)
                {
                    mp.okButton.interactable = true;
                    if (maskImg != null && (okImg == null || !okImg.enabled))
                    {
                        mp.okButton.targetGraphic = maskImg;
                    }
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
            mp.root.SetActive(true);

            if (mp.mainAnim != null && mp.mainAnim.isActiveAndEnabled)
            {
                mp.mainAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                mp.mainAnim.Rebind();
                mp.mainAnim.Play("Show", 0, 0f);
            }
            if (mp.coachAnim != null && mp.coachAnim.isActiveAndEnabled)
            {
                mp.coachAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                mp.coachAnim.Rebind();
                mp.coachAnim.Play("Bulle coach IN", 0, 0f);
            }
        }

        private void ShowServeHint(string text)
        {
            if (_serveHintRoot == null) return;
            if (_serveHintCoachText != null) _serveHintCoachText.text = text;
            _serveHintRoot.SetActive(true);
            if (_serveHintSwipeAnim != null && _serveHintSwipeAnim.isActiveAndEnabled)
            {
                _serveHintSwipeAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                _serveHintSwipeAnim.Rebind();
                _serveHintSwipeAnim.Play("Show", 0, 0f);
            }
            if (_serveHintCoachAnim != null && _serveHintCoachAnim.isActiveAndEnabled)
            {
                _serveHintCoachAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                _serveHintCoachAnim.Rebind();
                _serveHintCoachAnim.Play("Bulle coach IN", 0, 0f);
            }
        }

        private void HideServeHint()
        {
            if (_serveHintRoot != null) _serveHintRoot.SetActive(false);
        }

        private void ShowWorldTarget(Vector3 pos, Vector3 scale)
        {
            if (_targetWorldInst == null) return;
            _targetWorldInst.transform.position = pos;
            _targetWorldInst.transform.localScale = scale;
            _targetWorldInst.SetActive(true);
            Animator anim = _targetWorldInst.GetComponent<Animator>();
            if (anim != null && anim.isActiveAndEnabled)
            {
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;
                anim.Rebind();
                anim.Play("Show", 0, 0f);
            }
        }

        private void HideWorldTarget()
        {
            if (_targetWorldInst != null) _targetWorldInst.SetActive(false);
        }

        private static void ShowStepTracker(GameObject obj, TMP_Text countTxt, GameObject compObj, Image[] dots, int current, int total)
        {
            if (obj == null) return;
            obj.SetActive(true);
            UpdateStepTrackerVisual(countTxt, compObj, dots, current, total);
        }

        private static void UpdateStepTrackerVisual(TMP_Text countTxt, GameObject compObj, Image[] dots, int current, int total)
        {
            if (countTxt != null) countTxt.text = $"{current}/{total}";
            if (compObj != null) compObj.SetActive(current >= total);
            if (dots != null)
            {
                for (int i = 0; i < dots.Length; i++)
                {
                    if (dots[i] == null) continue;
                    dots[i].gameObject.SetActive(i < total);
                    dots[i].color = i < current ? new Color(0.24f, 0.92f, 0.44f, 1f) : new Color(1f, 1f, 1f, 0.35f);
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
            if (_modalForward.root != null) _modalForward.root.SetActive(false);
            if (_modalAcross.root != null) _modalAcross.root.SetActive(false);
            if (_modalDown.root != null) _modalDown.root.SetActive(false);
            if (_modalFinished.root != null) _modalFinished.root.SetActive(false);
        }

        private void HideAllVisuals()
        {
            HideAllModals();
            HideStepTrackers();
            HideServeHint();
            HideWorldTarget();
            if (_safeAreaObj != null) _safeAreaObj.SetActive(false);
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
