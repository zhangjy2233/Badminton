using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Authentic 1:1 original Tutorial UI & gesture animation driver for Stage-1 FTUE:
    /// - Step 1 (First Serve): instantiates original SwipeTutoScreen.prefab
    ///   (Bulle coach + Bulle coach IN.anim + HandContainer + SwipeMessageTuto.overrideController / IdleMessageSwipeForward.anim).
    /// - Step 2 (First Return 0.22x Slow-Mo): instantiates original TutorialUI.prefab -> MessageSwipeAcross
    ///   (Bulle coach + Bulle coach IN.anim + HandContainer + SwipeAcrossTuto.overrideController / IdleMessageSwipeAcross.anim).
    /// All Animators run in UnscaledTime so hand swipe animations play smoothly during slow-motion,
    /// and all Graphics have raycastTarget = false so player swipes pass unobstructed to SwipeInputController.
    /// </summary>
    public class BattleTutorialOverlay : MonoBehaviour
    {
        private enum TutorialState
        {
            Inactive,
            ServeGuide,
            WaitingFirstReturn,
            ReturnSlowMoGuide,
            Completed
        }

        private const float SlowMoScale = 0.22f;
        private const float MaxSlowMoRealSeconds = 2.8f;

        private MatchController _match;
        private TutorialState _state = TutorialState.Inactive;
        private bool _ownsSlowMo;
        private float _slowMoElapsedReal;

        // Original prefab instances
        private GameObject _swipeTutoInst;
        private GameObject _serveRoot;
        private Animator _serveSwipeAnim;
        private Animator _serveCoachAnim;
        private TMP_Text _serveCoachText;

        private GameObject _tutorialUIInst;
        private GameObject _acrossRoot;
        private Animator _acrossSwipeAnim;
        private Animator _acrossCoachAnim;
        private TMP_Text _acrossCoachText;

        public bool IsServeGuideActive => _state == TutorialState.ServeGuide;
        public bool IsSlowMoActive => _ownsSlowMo;

        public void Initialize(MatchController match, Font unusedFallbackFont)
        {
            _match = match;
            BuildFromOriginalPrefabs();
            HideVisuals();
        }

        private void BuildFromOriginalPrefabs()
        {
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;

            Transform parentCanvas = (_match != null && _match.hudController != null && _match.hudController.OriginalCanvas != null)
                ? _match.hudController.OriginalCanvas.transform
                : transform;

            // 1. Original SwipeTutoScreen.prefab (Forward Serve swipe hand + Coach bubble)
            if (reg.swipeTutoScreenPrefab != null)
            {
                _swipeTutoInst = Instantiate(reg.swipeTutoScreenPrefab, parentCanvas, false);
                _swipeTutoInst.name = "Orig_SwipeTutoScreen";
                PrepareTutorialInstance(_swipeTutoInst);

                Transform root = _swipeTutoInst.transform.Find("Root");
                if (root != null)
                {
                    _serveRoot = root.gameObject;
                    Transform msg = root.Find("MessagesSwipeForward");
                    if (msg != null)
                    {
                        _serveSwipeAnim = msg.GetComponent<Animator>();
                        SetChildActive(msg, "Voile", false);
                        SetChildActive(msg, "OkButton", false);
                        SetChildActive(msg, "Image", false);
                        Transform coach = msg.Find("Bulle coach");
                        if (coach != null)
                        {
                            _serveCoachAnim = coach.GetComponent<Animator>();
                            Transform txtTf = coach.Find("Text (TMP)");
                            if (txtTf != null) _serveCoachText = txtTf.GetComponent<TMP_Text>();
                        }
                    }
                    _serveRoot.SetActive(false);
                }
            }

            // 2. Original TutorialUI.prefab -> MessageSwipeAcross (Diagonal Return / Smash swipe hand + Coach bubble)
            if (reg.tutorialUIPrefab != null)
            {
                _tutorialUIInst = Instantiate(reg.tutorialUIPrefab, parentCanvas, false);
                _tutorialUIInst.name = "Orig_TutorialUI";
                PrepareTutorialInstance(_tutorialUIInst);

                // Deactivate all other TutorialUI children so only MessageSwipeAcross is driven cleanly
                for (int i = 0; i < _tutorialUIInst.transform.childCount; i++)
                {
                    _tutorialUIInst.transform.GetChild(i).gameObject.SetActive(false);
                }

                Transform across = _tutorialUIInst.transform.Find("MessageSwipeAcross");
                if (across != null)
                {
                    _acrossRoot = across.gameObject;
                    _acrossSwipeAnim = across.GetComponent<Animator>();
                    SetChildActive(across, "Voile", false);
                    SetChildActive(across, "OkButton", false);
                    SetChildActive(across, "Image", false);

                    Transform coach = across.Find("Bulle coach");
                    if (coach != null)
                    {
                        _acrossCoachAnim = coach.GetComponent<Animator>();
                        Transform txtTf = coach.Find("Text (TMP)");
                        if (txtTf != null) _acrossCoachText = txtTf.GetComponent<TMP_Text>();
                    }
                    _acrossRoot.SetActive(false);
                }
            }
        }

        private static void PrepareTutorialInstance(GameObject inst)
        {
            RectTransform rt = inst.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one;
            }

            // Ensure swipes pass completely unobstructed through all tutorial visuals
            Graphic[] graphics = inst.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }

            // Run all tutorial hand & coach bubble animators in UnscaledTime so they animate cleanly in 0.22x bullet-time!
            Animator[] anims = inst.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                anims[i].updateMode = AnimatorUpdateMode.UnscaledTime;
            }

            BattleHUDController.EnsureTMPChineseFallbackOnTree(inst);
        }

        private static void SetChildActive(Transform parent, string childName, bool active)
        {
            Transform t = parent.Find(childName);
            if (t != null) t.gameObject.SetActive(active);
        }

        public void BeginForMatch(int stageNumber)
        {
            AbortSlowMoOnly();
            if (stageNumber != 1 || SaveManager.Data.ftueBattleDone)
            {
                _state = TutorialState.Inactive;
                HideVisuals();
                return;
            }

            _state = TutorialState.ServeGuide;
            HideVisuals();
        }

        public void OnWaitingForServe(PlayerType server)
        {
            AbortSlowMoOnly();
            if (SaveManager.Data.ftueBattleDone || _state == TutorialState.Inactive || _state == TutorialState.Completed)
            {
                HideVisuals();
                return;
            }

            if (_state == TutorialState.ServeGuide && server == PlayerType.PlayerOne)
            {
                ShowServePrompt();
            }
            else
            {
                HideVisuals();
            }
        }

        public void OnPlayerHit(ShootDetails details)
        {
            if (details.shooter != PlayerType.PlayerOne) return;

            if (_state == TutorialState.ServeGuide)
            {
                HideVisuals();
                _state = TutorialState.WaitingFirstReturn;
            }
            else if (_state == TutorialState.ReturnSlowMoGuide)
            {
                FinishBattleTutorial(true);
            }
        }

        public void OnPointEnded()
        {
            if (_state == TutorialState.ReturnSlowMoGuide)
            {
                AbortSlowMoOnly();
                HideVisuals();
                _state = TutorialState.WaitingFirstReturn;
            }
            else
            {
                AbortSlowMoOnly();
                HideVisuals();
            }
        }

        public void OnMatchOver()
        {
            if (_state != TutorialState.Inactive && _state != TutorialState.Completed)
            {
                FinishBattleTutorial(true);
            }
            else
            {
                AbortAndRestoreTimeScale();
            }
        }

        public void AbortAndRestoreTimeScale()
        {
            AbortSlowMoOnly();
            _state = TutorialState.Inactive;
            HideVisuals();
        }

        public void AbortSlowMoOnly()
        {
            if (_ownsSlowMo)
            {
                _ownsSlowMo = false;
                if (Time.timeScale > 0.001f)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void OnDisable()
        {
            AbortSlowMoOnly();
        }

        private void OnDestroy()
        {
            AbortSlowMoOnly();
            if (_swipeTutoInst != null) Destroy(_swipeTutoInst);
            if (_tutorialUIInst != null) Destroy(_tutorialUIInst);
        }

        private void Update()
        {
            if (_match == null) return;
            if (Time.timeScale <= 0.001f) return;

            if (_state == TutorialState.WaitingFirstReturn)
            {
                CheckTriggerReturnSlowMo();
            }
            else if (_state == TutorialState.ReturnSlowMoGuide)
            {
                _slowMoElapsedReal += Time.unscaledDeltaTime;
                if (_slowMoElapsedReal >= MaxSlowMoRealSeconds)
                {
                    FinishBattleTutorial(true);
                }
            }
        }

        private void CheckTriggerReturnSlowMo()
        {
            if (_match.CurrentPhase != MatchPhase.Playing) return;
            ShuttlecockController shuttle = _match.shuttlecock;
            PlayerController p1 = _match.playerOne;
            if (shuttle == null || p1 == null || !shuttle.IsInFlight || shuttle.HasHitFloor) return;
            if (shuttle.LastShooter != PlayerType.PlayerTwo) return;

            // Trigger right when the shuttle enters PlayerOne's hittable zone so an immediate swipe connects cleanly
            ShotZone zone = ShotZoneEvaluator.FindShotZone(p1.transform, shuttle.transform.position, _match.config, false, true);
            bool inHitZone = zone != ShotZone.None && (zone & ShotZone.Miss) == 0;
            if (inHitZone && shuttle.transform.position.y > 0.45f)
            {
                _state = TutorialState.ReturnSlowMoGuide;
                _slowMoElapsedReal = 0f;
                _ownsSlowMo = true;
                Time.timeScale = SlowMoScale;
                ShowReturnPrompt();
            }
        }

        private void FinishBattleTutorial(bool markSaved)
        {
            AbortSlowMoOnly();
            _state = TutorialState.Completed;
            HideVisuals();
            if (markSaved && !SaveManager.Data.ftueBattleDone)
            {
                SaveManager.Data.ftueBattleDone = true;
                SaveManager.Save();
            }
        }

        private void ShowServePrompt()
        {
            HideVisuals();
            if (_serveRoot == null) return;

            if (_serveCoachText != null)
                _serveCoachText.text = "向上滑屏发球！";

            _serveRoot.SetActive(true);
            ReplayOriginalTutoAnim(_serveSwipeAnim, _serveCoachAnim);
        }

        private void ShowReturnPrompt()
        {
            HideVisuals();
            if (_acrossRoot == null) return;

            if (_acrossCoachText != null)
                _acrossCoachText.text = "斜向滑屏打空档，快滑扣杀！";

            _acrossRoot.SetActive(true);
            ReplayOriginalTutoAnim(_acrossSwipeAnim, _acrossCoachAnim);
        }

        private static void ReplayOriginalTutoAnim(Animator swipeAnim, Animator coachAnim)
        {
            if (swipeAnim != null && swipeAnim.isActiveAndEnabled)
            {
                swipeAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                swipeAnim.Rebind();
                swipeAnim.Play("Show", 0, 0f);
            }
            if (coachAnim != null && coachAnim.isActiveAndEnabled)
            {
                coachAnim.updateMode = AnimatorUpdateMode.UnscaledTime;
                coachAnim.Rebind();
                coachAnim.Play("Bulle coach IN", 0, 0f);
            }
        }

        private void HideVisuals()
        {
            if (_serveRoot != null) _serveRoot.SetActive(false);
            if (_acrossRoot != null) _acrossRoot.SetActive(false);
        }
    }
}
