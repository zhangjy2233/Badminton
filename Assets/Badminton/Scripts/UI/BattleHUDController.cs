using System;
using System.Collections;
using System.Collections.Generic;
using Badminton.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Authentic 1:1 original in-battle HUD & animation controller.
    /// Drives all 5 reconstructed original UI prefabs and their original Animator Controllers:
    /// - GameCanvas (Bande Up Optimized: P1/Opponent/Boss panels, dual-layer yellow trailing stamina sliders,
    ///   3-slot Gadget Mini Rack, Panel_GS glow, GoldenShuttleAppears Event_GS_Appear anim, Settings button)
    /// - ScoreScreen (ShowScore 1.95s anim + GoldenShuttlePanel GoldenShuttle_ScoreShow + SunWheel spin)
    /// - MessageScreen (Points to win, MatchPoint, Boss Ui intro, GoldenShuttleCollected_AlertBanner)
    /// - ServeCanvas (ServeCounter 3-2-1 countdown)
    /// - FeedbackMessage (World-space MessageVfx.controller: Perfect / Good / TooLate / TooEarly)
    /// </summary>
    public class BattleHUDController : MonoBehaviour
    {
        [Header("Legacy Scene Fallbacks (Auto-hidden when Original UI active)")]
        public Text playerOneScoreText;
        public Text playerTwoScoreText;
        public Text rallyCountText;
        public GameObject matchPointBadge;
        public Image playerOneEnergyFill;
        public Image playerTwoEnergyFill;
        public GameObject servePromptRoot;
        public Text servePromptText;
        public Text feedbackText;
        public CanvasGroup bannerGroup;
        public Text bannerText;

        public bool IsUsingOriginalUI { get; private set; }
        public Canvas OriginalCanvas { get; private set; }

        private MatchController _match;
        private Action _onBackHome;

        // Original prefab instances
        private GameObject _origCanvasRoot;
        private GameObject _gameCanvasInst;
        private GameObject _scoreScreenInst;
        private GameObject _serveCanvasInst;
        private GameObject _messageScreenInst;
        private GameObject _feedbackWorldInst;

        // GameCanvas -> Bande Up Optimized bindings
        private Animator _bandeUpAnimator;
        private GameObject _p1Panel;
        private GameObject _p2NormalPanel;
        private GameObject _p2BossPanel;
        private bool _isBossMode;

        private struct PlayerHudPanel
        {
            public GameObject root;
            public GameObject goldenBadge;
            public Slider energySlider;
            public Slider tempYellowSlider;
            public TMP_Text nameText;
            public TMP_Text scoreText;
            public TMP_Text trophiesText;
            public Image slotStringsIcon;
            public Image slotShoesIcon;
            public Image slotDrinksIcon;
        }

        private PlayerHudPanel _p1Hud;
        private PlayerHudPanel _p2NormalHud;
        private PlayerHudPanel _p2BossHud;
        private float _p1EnergyTarget = 1f;
        private float _p2EnergyTarget = 1f;
        private float _p1YellowEnergy = 1f;
        private float _p2YellowEnergy = 1f;

        // GoldenShuttleAppears (inside GameCanvas)
        private GameObject _gsAppearsObj;
        private Animator _gsAppearsAnim;

        // ScoreScreen bindings
        private GameObject _scoreRoot;
        private Animator _scoreAnim;
        private TMP_Text _scoreP1Num;
        private TMP_Text _scoreP1Name;
        private GameObject _scoreP1GsPanel;
        private Animator _scoreP1GsAnim;
        private TMP_Text _scoreP1GsAmount;
        private TMP_Text _scoreP2Num;
        private TMP_Text _scoreP2Name;
        private GameObject _scoreP2GsPanel;
        private Animator _scoreP2GsAnim;
        private TMP_Text _scoreP2GsAmount;

        // ServeCanvas bindings
        private GameObject _serveCounterObj;
        private TMP_Text _serveCounterText;

        // MessageScreen bindings
        private GameObject _pointsToWinObj;
        private Animator _pointsToWinAnim;
        private TMP_Text _pointsToWinLabel;
        private TMP_Text _pointsToWinCount;
        private GameObject _matchPointObj;
        private Animator _matchPointAnim;
        private TMP_Text _matchPointLabel;
        private GameObject _bossIntroObj;
        private Animator _bossIntroAnim;
        private TMP_Text _bossIntroTitle;
        private TMP_Text _bossIntroDesc;
        private GameObject _gsCollectedObj;
        private Animator _gsCollectedAnim;
        private TMP_Text _gsCollectedAmount;
        private TMP_Text _gsCollectedSub;

        // FeedbackMessage (world space) bindings
        private Animator _feedbackAnim;
        private Canvas _feedbackWorldCanvas;
        private TMP_Text _fbPerfect;
        private TMP_Text _fbGood;
        private TMP_Text _fbTooLate;
        private TMP_Text _fbTooEarly;

        // Coroutines
        private Coroutine _scoreScreenCo;
        private Coroutine _messageCo;
        private Coroutine _gsAppearsCo;
        private Coroutine _gsCollectedCo;
        private Coroutine _feedbackCo;
        private Coroutine _bannerCo;

        private string _p1DisplayName = "卢卡斯";
        private string _p2DisplayName = "埃莉诺";

        private static readonly Dictionary<string, Sprite> GadgetSpriteCache = new Dictionary<string, Sprite>();
        private static TMP_FontAsset _dynamicChineseFallback;
        private Font badgeFont;
        private readonly Dictionary<Image,Text> liveBadges=new Dictionary<Image,Text>();
        private static readonly Color EnergyNormal = new Color(0.24f, 0.88f, 0.44f);
        private static readonly Color EnergyLow = new Color(0.95f, 0.28f, 0.24f);

        public void EnsureOriginalHUD(MatchController match, Font fallbackFont, Action onBackHome)
        {
            _match = match;
            badgeFont=fallbackFont;
            _onBackHome = onBackHome;

            if (IsUsingOriginalUI) return;

            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null || reg.gameCanvasPrefab == null)
            {
                EnsureStageHeaderUI(fallbackFont, onBackHome);
                return;
            }

            EnsureDynamicChineseFallback(reg);

            // Ensure existing BattleUICanvas (HomeUI, MatchOverUI, BattleDebugPanel) stays on top of OriginalBattleUICanvas
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.sortingOrder < 10)
            {
                parentCanvas.sortingOrder = 10;
            }

            // Create dedicated root canvas at exact original 1170x1421 reference resolution
            _origCanvasRoot = new GameObject("OriginalBattleUICanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            OriginalCanvas = _origCanvasRoot.GetComponent<Canvas>();
            OriginalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            OriginalCanvas.sortingOrder = 2;

            CanvasScaler scaler = _origCanvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170f, 1421f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Hide legacy procedural placeholder HUD children (keep this GameObject active for coroutines & GadgetFeedbackUI!)
            HideLegacyPlaceholderChildren();

            // 1. GameCanvas (top HUD + GoldenShuttleAppears)
            _gameCanvasInst = InstantiateIntoOriginalCanvas(reg.gameCanvasPrefab, "Orig_GameCanvas");
            BindGameCanvas(_gameCanvasInst);

            // 2. ServeCanvas (3-2-1 serve countdown)
            if (reg.serveCanvasPrefab != null)
            {
                _serveCanvasInst = InstantiateIntoOriginalCanvas(reg.serveCanvasPrefab, "Orig_ServeCanvas");
                BindServeCanvas(_serveCanvasInst);
            }

            // 3. ScoreScreen (between-point score popup + GoldenShuttlePanel)
            if (reg.scoreScreenPrefab != null)
            {
                _scoreScreenInst = InstantiateIntoOriginalCanvas(reg.scoreScreenPrefab, "Orig_ScoreScreen");
                BindScoreScreen(_scoreScreenInst);
            }

            // 4. MessageScreen (Points to win / MatchPoint / Boss intro / GoldenShuttleCollected)
            if (reg.messageScreenPrefab != null)
            {
                _messageScreenInst = InstantiateIntoOriginalCanvas(reg.messageScreenPrefab, "Orig_MessageScreen");
                BindMessageScreen(_messageScreenInst);
            }

            // 5. FeedbackMessage (World-space hit feedback VFX)
            if (reg.feedbackMessagePrefab != null)
            {
                _feedbackWorldInst = Instantiate(reg.feedbackMessagePrefab);
                _feedbackWorldInst.name = "Orig_FeedbackMessageWorld";
                BindFeedbackWorld(_feedbackWorldInst);
            }

            IsUsingOriginalUI = true;
            _origCanvasRoot.SetActive(gameObject.activeSelf);
        }

        private void OnDestroy()
        {
            if (_origCanvasRoot != null) Destroy(_origCanvasRoot);
            if (_feedbackWorldInst != null) Destroy(_feedbackWorldInst);
        }

        private float nextGadgetUpdate;
        void UpdateRack(PlayerHudPanel panel,PlayerType side)
        {
            UpdateSlot(panel.slotStringsIcon,side,GadgetCategory.Strings);
            UpdateSlot(panel.slotShoesIcon,side,GadgetCategory.Shoes);
            UpdateSlot(panel.slotDrinksIcon,side,GadgetCategory.Drinks);
        }
        void UpdateSlot(Image img,PlayerType side,GadgetCategory cat)
        {
            if(!img) return;
            Transform disabled=img.transform.Find("GadgetDeactivated");
            liveBadges.TryGetValue(img,out var badge);
            if(!img.enabled)
            {
                if(disabled)disabled.gameObject.SetActive(false);
                if(badge)badge.transform.parent.gameObject.SetActive(false);
                return;
            }
            var value=_match.Gadgets.GetSlotLiveBadge(side,cat,out bool blocked,out bool expired);
            bool show=!string.IsNullOrEmpty(value) && !value.StartsWith("Lv.",StringComparison.Ordinal);
            if(show && !badge)
            {
                var bg=new GameObject("EffectStatus",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                bg.transform.SetParent(img.transform,false);
                var r=bg.rectTransform;
                r.anchorMin=r.anchorMax=new Vector2(.5f,0);
                r.pivot=new Vector2(.5f,.7f);
                r.sizeDelta=new Vector2(86,39);
                bg.raycastTarget=false;
                bg.sprite=GadgetAssets.Load().Art("RB_128px");
                bg.type=Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier=5;
                badge=new GameObject("Counter",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                badge.transform.SetParent(r,false);
                badge.rectTransform.anchorMin=Vector2.zero;
                badge.rectTransform.anchorMax=Vector2.one;
                badge.rectTransform.offsetMin=badge.rectTransform.offsetMax=Vector2.zero;
                badge.alignment=TextAnchor.MiddleCenter;
                badge.font=badgeFont?badgeFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                badge.fontSize=29;
                badge.resizeTextForBestFit=true;
                badge.resizeTextMinSize=13;
                badge.resizeTextMaxSize=29;
                badge.raycastTarget=false;
                liveBadges[img]=badge;
            }
            if(badge)
            {
                var parent=badge.transform.parent;
                if(parent.gameObject.activeSelf!=show)parent.gameObject.SetActive(show);
                if(show && badge.text!=value)
                {
                    badge.text=value;
                    parent.GetComponent<Image>().color=blocked?new Color(.77f,.12f,.2f):expired?new Color(.19f,.23f,.31f):new Color(.03f,.5f,.32f);
                    ((RectTransform)parent).sizeDelta=new Vector2(Mathf.Clamp(value.Length*27,72,106),39);
                }
            }
            img.color=blocked||expired?new Color(.48f,.5f,.59f,.74f):Color.white;
            if(blocked && !disabled)
            {
                var a=GadgetAssets.Load();
                var id=_match.Gadgets.GetLoadout(side).GetSlot(cat);
                var template=a.Card(id,true)?.transform.Find("GadgetDeactivated");
                if(template)
                {
                    disabled=Instantiate(template,img.transform,false);
                    disabled.name="GadgetDeactivated";
                    var rt=(RectTransform)disabled;
                    rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;
                    rt.anchoredPosition=Vector2.zero;
                    rt.sizeDelta=new Vector2(140,160);
                    rt.localScale=Vector3.one*Mathf.Clamp(img.rectTransform.rect.width/140f,.28f,1f);
                    var animator=disabled.GetComponent<Animator>()??disabled.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController=a.disabled;
                }
            }
            if(disabled && disabled.gameObject.activeSelf!=blocked)disabled.gameObject.SetActive(blocked);
            if(blocked && badge && badge.transform.parent.GetSiblingIndex()!=img.transform.childCount-1)
                badge.transform.parent.SetAsLastSibling();
        }

        private void Update()
        {
            if (!IsUsingOriginalUI) return;

            if(_match && !_match.IsInHomeMenu && Time.unscaledTime>=nextGadgetUpdate)
            {
                nextGadgetUpdate=Time.unscaledTime+.12f;
                UpdateRack(_p1Hud,PlayerType.PlayerOne);
                UpdateRack(ActiveP2Hud,PlayerType.PlayerTwo);
            }
            // Smooth original yellow trailing stamina bar (follows downward drop with classic arcade lag!)
            float dt = Time.deltaTime;
            _p1YellowEnergy = UpdateTrailingEnergy(_p1YellowEnergy, _p1EnergyTarget, dt);
            _p2YellowEnergy = UpdateTrailingEnergy(_p2YellowEnergy, _p2EnergyTarget, dt);

            if (_p1Hud.tempYellowSlider != null) _p1Hud.tempYellowSlider.value = _p1YellowEnergy;
            PlayerHudPanel p2 = ActiveP2Hud;
            if (p2.tempYellowSlider != null) p2.tempYellowSlider.value = _p2YellowEnergy;

            // Keep world FeedbackMessage facing Main Camera
            if (_feedbackWorldInst != null && _feedbackWorldInst.activeSelf && Camera.main != null)
            {
                _feedbackWorldInst.transform.rotation = Camera.main.transform.rotation;
            }
        }

        private static float UpdateTrailingEnergy(float currentYellow, float target, float dt)
        {
            if (target >= currentYellow) return target;
            return Mathf.MoveTowards(currentYellow, target, dt * 0.42f);
        }

        private PlayerHudPanel ActiveP2Hud => _isBossMode ? _p2BossHud : _p2NormalHud;

        public void Show()
        {
            gameObject.SetActive(true);
            if (_origCanvasRoot != null) _origCanvasRoot.SetActive(true);
        }

        public void SetTopScoreboardVisible(bool visible)
        {
            if (_gameCanvasInst != null) _gameCanvasInst.SetActive(visible);
        }

        public void Hide()
        {
            if (_origCanvasRoot != null) _origCanvasRoot.SetActive(false);
            if (_feedbackWorldInst != null) _feedbackWorldInst.SetActive(false);
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
            if (_pointsToWinObj != null) _pointsToWinObj.SetActive(false);
            if (_matchPointObj != null) _matchPointObj.SetActive(false);
            if (_bossIntroObj != null) _bossIntroObj.SetActive(false);
            if (_gsAppearsObj != null) _gsAppearsObj.SetActive(false);
            if (_gsCollectedObj != null) _gsCollectedObj.SetActive(false);
            gameObject.SetActive(false);
        }

        public void OnMatchStarted(string p1Name, string p2Name, int stageNumber, bool isBoss, int p1BadgeNum, int p2BadgeNum)
        {
            _p1DisplayName = string.IsNullOrEmpty(p1Name) ? "玩家" : p1Name;
            _p2DisplayName = string.IsNullOrEmpty(p2Name) ? "对手" : p2Name;
            _isBossMode = isBoss;

            if (!IsUsingOriginalUI) return;

            if (_p2NormalPanel != null) _p2NormalPanel.SetActive(!isBoss);
            if (_p2BossPanel != null) _p2BossPanel.SetActive(isBoss);

            if (_p1Hud.nameText != null) _p1Hud.nameText.text = _p1DisplayName;
            if (_p1Hud.trophiesText != null) _p1Hud.trophiesText.text = $"第{Mathf.Max(1, stageNumber)}关";

            PlayerHudPanel p2 = ActiveP2Hud;
            if (p2.nameText != null) p2.nameText.text = _p2DisplayName;
            if (p2.trophiesText != null) p2.trophiesText.text = isBoss ? "首领" : $"{p2BadgeNum}级";

            // Replay original Bande Up intro slide-in animation!
            if (_bandeUpAnimator != null && _bandeUpAnimator.isActiveAndEnabled)
            {
                _bandeUpAnimator.Play("Score panels appear", 0, 0f);
            }

            // Reset transient overlays
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
            if (_gsAppearsObj != null) _gsAppearsObj.SetActive(false);
            if (_matchPointObj != null) _matchPointObj.SetActive(false);
            if (_bossIntroObj != null) _bossIntroObj.SetActive(false);
            if (_pointsToWinObj != null) _pointsToWinObj.SetActive(false);

            _p1EnergyTarget = _p1YellowEnergy = 1f;
            _p2EnergyTarget = _p2YellowEnergy = 1f;
            SetPlayerOneEnergy(1f);
            SetPlayerTwoEnergy(1f);
            RefreshGadgetMiniRacks();
        }

        public void RefreshGadgetMiniRacks()
        {
            if (!IsUsingOriginalUI || _match == null) return;
            ApplyGadgetRack(_p1Hud, _match.Gadgets.GetLoadout(PlayerType.PlayerOne));
            ApplyGadgetRack(ActiveP2Hud, _match.Gadgets.GetLoadout(PlayerType.PlayerTwo));
        }

        private static void ApplyGadgetRack(PlayerHudPanel hud, GadgetLoadout loadout)
        {
            SetGadgetSlotIcon(hud.slotStringsIcon, loadout.stringsId, GadgetCategory.Strings);
            SetGadgetSlotIcon(hud.slotShoesIcon, loadout.shoesId, GadgetCategory.Shoes);
            SetGadgetSlotIcon(hud.slotDrinksIcon, loadout.drinkId, GadgetCategory.Drinks);
        }

        private static void SetGadgetSlotIcon(Image img, string gadgetId, GadgetCategory category)
        {
            if (img == null) return;
            if (string.IsNullOrEmpty(gadgetId))
            {
                img.enabled = false;
                return;
            }
            Sprite sp = LoadGadgetSprite(gadgetId);
            if (sp != null)
            {
                img.sprite = sp;
                img.preserveAspect = true;
                img.color = Color.white;
                img.enabled = true;
            }
            else
            {
                img.enabled = false;
            }
        }

        public static Sprite LoadGadgetSprite(string gadgetId)
        {
            if (string.IsNullOrEmpty(gadgetId)) return null;
            if (GadgetSpriteCache.TryGetValue(gadgetId, out Sprite cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("GadgetIcons/" + gadgetId);
            if (tex == null)
            {
                GadgetSpriteCache[gadgetId] = null;
                return null;
            }
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            GadgetSpriteCache[gadgetId] = sp;
            return sp;
        }

        public void EnsureStageHeaderUI(Font font, Action onBackHome)
        {
            _onBackHome = onBackHome;
            // Kept for backward compatibility if Original UI isn't active
        }

        public void SetGoldenRound(bool active)
        {
            if (!IsUsingOriginalUI) return;

            if (_p1Hud.goldenBadge != null) _p1Hud.goldenBadge.SetActive(active);
            if (_p2NormalHud.goldenBadge != null) _p2NormalHud.goldenBadge.SetActive(active);
            if (_p2BossHud.goldenBadge != null) _p2BossHud.goldenBadge.SetActive(active);

            if (active && _gsAppearsObj != null && isActiveAndEnabled)
            {
                if (_gsAppearsCo != null) StopCoroutine(_gsAppearsCo);
                _gsAppearsCo = StartCoroutine(PlayGoldenShuttleAppearsRoutine());
            }
            else if (!active && _gsAppearsObj != null)
            {
                _gsAppearsObj.SetActive(false);
            }
        }

        private IEnumerator PlayGoldenShuttleAppearsRoutine()
        {
            _gsAppearsObj.SetActive(true);
            if (_gsAppearsAnim != null)
            {
                _gsAppearsAnim.Rebind();
                _gsAppearsAnim.Play("Event_GS_Appear", 0, 0f);
            }
            yield return new WaitForSeconds(1.15f);
            if (_gsAppearsObj != null) _gsAppearsObj.SetActive(false);
        }

        public void SetStageInfo(string stageLabel, bool isBoss)
        {
            _isBossMode = isBoss;
            if (!IsUsingOriginalUI) return;
            if (_p2NormalPanel != null) _p2NormalPanel.SetActive(!isBoss);
            if (_p2BossPanel != null) _p2BossPanel.SetActive(isBoss);
        }

        public void SetScore(int p1, int p2, bool isMatchPoint)
        {
            if (IsUsingOriginalUI)
            {
                if (_p1Hud.scoreText != null) _p1Hud.scoreText.text = p1.ToString();
                if (_p2NormalHud.scoreText != null) _p2NormalHud.scoreText.text = p2.ToString();
                if (_p2BossHud.scoreText != null) _p2BossHud.scoreText.text = p2.ToString();
                return;
            }

            if (playerOneScoreText != null)
            {
                playerOneScoreText.text = p1.ToString();
                SimpleTween.PunchScale(this, playerOneScoreText.transform, Vector3.one * 0.25f, 0.25f);
            }
            if (playerTwoScoreText != null)
            {
                playerTwoScoreText.text = p2.ToString();
                SimpleTween.PunchScale(this, playerTwoScoreText.transform, Vector3.one * 0.25f, 0.25f);
            }
            if (matchPointBadge != null) matchPointBadge.SetActive(isMatchPoint);
        }

        public void SetRallyCount(int rally)
        {
            if (!IsUsingOriginalUI && rallyCountText != null)
                rallyCountText.text = rally > 0 ? $"连拍 ×{rally}" : "";
        }

        public void SetPlayerOneEnergy(float normalized)
        {
            _p1EnergyTarget = Mathf.Clamp01(normalized);
            if (IsUsingOriginalUI)
            {
                if (_p1Hud.energySlider != null) _p1Hud.energySlider.value = _p1EnergyTarget;
            }
            else
            {
                UpdateLegacyEnergyBar(playerOneEnergyFill, _p1EnergyTarget);
            }
        }

        public void SetPlayerTwoEnergy(float normalized)
        {
            _p2EnergyTarget = Mathf.Clamp01(normalized);
            if (IsUsingOriginalUI)
            {
                if (_p2NormalHud.energySlider != null) _p2NormalHud.energySlider.value = _p2EnergyTarget;
                if (_p2BossHud.energySlider != null) _p2BossHud.energySlider.value = _p2EnergyTarget;
            }
            else
            {
                UpdateLegacyEnergyBar(playerTwoEnergyFill, _p2EnergyTarget);
            }
        }

        private static void UpdateLegacyEnergyBar(Image fill, float normalized)
        {
            if (fill == null) return;
            fill.fillAmount = Mathf.Clamp01(normalized);
            fill.color = normalized <= 0.15f ? EnergyLow : EnergyNormal;
        }

        public void SetServePrompt(bool isPlayerServing, float secondsLeft)
        {
            if (IsUsingOriginalUI)
            {
                // Exact original ServeCanvas behavior: show big countdown ONLY in the final 3 seconds!
                bool showCountdown = isPlayerServing && secondsLeft > 0f && secondsLeft <= 3.05f;
                if (_serveCounterObj != null) _serveCounterObj.SetActive(showCountdown);
                if (showCountdown && _serveCounterText != null)
                {
                    _serveCounterText.text = Mathf.CeilToInt(secondsLeft).ToString();
                }
                return;
            }

            if (servePromptRoot != null) servePromptRoot.SetActive(true);
            if (servePromptText != null)
            {
                servePromptText.text = isPlayerServing
                    ? $"向上滑动发球 ({Mathf.CeilToInt(secondsLeft)}s)"
                    : "对手发球中...";
            }
        }

        public void HideServePrompt()
        {
            if (_serveCounterObj != null) _serveCounterObj.SetActive(false);
            if (servePromptRoot != null) servePromptRoot.SetActive(false);
        }

        /// <summary>
        /// Plays the authentic original ScoreScreen ShowScore animation (1.95s) + GoldenShuttlePanel if golden round!
        /// Matches original ScoreScreen: displays previous score first, then flips to new score at ~0.55s peak.
        /// </summary>
        public void ShowPointScoreAnimation(int prevP1, int prevP2, int newP1, int newP2, bool p1Scored, bool wasGolden, int goldenCoins)
        {
            if (!IsUsingOriginalUI || _scoreRoot == null || !isActiveAndEnabled) return;
            if (_scoreScreenCo != null) StopCoroutine(_scoreScreenCo);
            _scoreScreenCo = StartCoroutine(PointScoreRoutine(prevP1, prevP2, newP1, newP2, p1Scored, wasGolden, goldenCoins));
        }

        private IEnumerator PointScoreRoutine(int prevP1, int prevP2, int newP1, int newP2, bool p1Scored, bool wasGolden, int goldenCoins)
        {
            // Hide any MessageScreen overlays so ScoreScreen never overlaps them
            HideAllMessagePanels();

            if (_scoreP1Num != null) _scoreP1Num.text = prevP1.ToString();
            if (_scoreP2Num != null) _scoreP2Num.text = prevP2.ToString();
            if (_scoreP1Name != null) _scoreP1Name.text = _p1DisplayName;
            if (_scoreP2Name != null) _scoreP2Name.text = _p2DisplayName;

            if (_scoreP1GsPanel != null) _scoreP1GsPanel.SetActive(wasGolden && p1Scored);
            if (_scoreP2GsPanel != null) _scoreP2GsPanel.SetActive(wasGolden && !p1Scored);
            if (wasGolden && p1Scored && _scoreP1GsAmount != null)
            {
                _scoreP1GsAmount.gameObject.SetActive(true);
                _scoreP1GsAmount.text = "+1";
            }
            if (wasGolden && !p1Scored && _scoreP2GsAmount != null)
            {
                _scoreP2GsAmount.gameObject.SetActive(true);
                _scoreP2GsAmount.text = "+1";
            }

            _scoreRoot.SetActive(true);
            if (_scoreAnim != null)
            {
                _scoreAnim.Rebind();
                _scoreAnim.Play("ShowScore", 0, 0f);
            }
            if (wasGolden && p1Scored && _scoreP1GsAnim != null)
            {
                _scoreP1GsAnim.Rebind();
                _scoreP1GsAnim.Play("GoldenShuttle_ScoreShow", 0, 0f);
            }
            else if (wasGolden && !p1Scored && _scoreP2GsAnim != null)
            {
                _scoreP2GsAnim.Rebind();
                _scoreP2GsAnim.Play("GoldenShuttle_ScoreShow", 0, 0f);
            }

            if (wasGolden && p1Scored && goldenCoins > 0)
            {
                ShowGoldenShuttleCollectedBanner(goldenCoins);
            }

            // Flip score digits at ShowScore.anim midpoint (0.55s) just like original ScoreScreen.IncrementScore()
            yield return new WaitForSeconds(0.55f);
            if (_scoreP1Num != null) _scoreP1Num.text = newP1.ToString();
            if (_scoreP2Num != null) _scoreP2Num.text = newP2.ToString();

            // Complete full original ShowScore.anim duration (1.95s total)
            yield return new WaitForSeconds(1.38f);
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
        }

        public void ShowPointsToWinBanner(int pointsToWin, float duration = 1.05f)
        {
            if (!IsUsingOriginalUI || _pointsToWinObj == null || !isActiveAndEnabled) return;
            if (_messageCo != null) StopCoroutine(_messageCo);
            _messageCo = StartCoroutine(PointsToWinRoutine(pointsToWin, duration));
        }

        private IEnumerator PointsToWinRoutine(int pointsToWin, float duration)
        {
            HideAllMessagePanels();
            // Exact original layout: Points count = single big digit ("3"/"5"), Text points = label right below!
            if (_pointsToWinCount != null) _pointsToWinCount.text = pointsToWin.ToString();
            if (_pointsToWinLabel != null) _pointsToWinLabel.text = "分获胜";
            _pointsToWinObj.SetActive(true);
            if (_pointsToWinAnim != null)
            {
                _pointsToWinAnim.Rebind();
                _pointsToWinAnim.Play("Appear", 0, 0f);
            }
            yield return new WaitForSeconds(Mathf.Clamp(duration, 0.75f, 1.50f));
            if (_pointsToWinAnim != null && _pointsToWinObj.activeInHierarchy)
            {
                _pointsToWinAnim.Play("Disappear", 0, 0f);
                // Info Points disappear.anim is 0.667s (loop=1); stop at 0.60s so it never loops back!
                yield return new WaitForSeconds(0.60f);
            }
            if (_pointsToWinObj != null) _pointsToWinObj.SetActive(false);
        }

        public void ShowBossIntroBanner(string bossName, string description, float duration = 1.85f)
        {
            if (!IsUsingOriginalUI || _bossIntroObj == null || !isActiveAndEnabled) return;
            if (_messageCo != null) StopCoroutine(_messageCo);
            _messageCo = StartCoroutine(BossIntroRoutine(bossName, description, duration));
        }

        private IEnumerator BossIntroRoutine(string bossName, string description, float duration)
        {
            HideAllMessagePanels();
            if (_bossIntroTitle != null) _bossIntroTitle.text = bossName;
            if (_bossIntroDesc != null) _bossIntroDesc.text = description;
            _bossIntroObj.SetActive(true);
            if (_bossIntroAnim != null)
            {
                _bossIntroAnim.Rebind();
                _bossIntroAnim.Play("Boss intro", 0, 0f);
            }
            yield return new WaitForSeconds(Mathf.Clamp(duration, 1.2f, 2.9f));
            if (_bossIntroObj != null) _bossIntroObj.SetActive(false);
        }

        public void ShowMatchPointBanner(float duration = 1.25f)
        {
            if (!IsUsingOriginalUI || _matchPointObj == null || !isActiveAndEnabled) return;
            if (_scoreScreenCo != null) { StopCoroutine(_scoreScreenCo); _scoreScreenCo = null; }
            if (_scoreRoot != null) _scoreRoot.SetActive(false);
            if (_messageCo != null) StopCoroutine(_messageCo);
            _messageCo = StartCoroutine(MatchPointRoutine(duration));
        }

        private IEnumerator MatchPointRoutine(float duration)
        {
            HideAllMessagePanels();
            if (_matchPointLabel != null) _matchPointLabel.text = "赛点时刻！";
            _matchPointObj.SetActive(true);
            if (_matchPointAnim != null)
            {
                _matchPointAnim.Rebind();
                _matchPointAnim.Play("Appear", 0, 0f);
            }
            yield return new WaitForSeconds(Mathf.Clamp(duration, 0.85f, 1.50f));
            if (_matchPointAnim != null && _matchPointObj.activeInHierarchy)
            {
                _matchPointAnim.Play("Disappear", 0, 0f);
                // Info matchpoint disappear.anim is 0.667s (loop=1); stop at 0.60s so it never loops back!
                yield return new WaitForSeconds(0.60f);
            }
            if (_matchPointObj != null) _matchPointObj.SetActive(false);
        }

        public void ShowGoldenShuttleCollectedBanner(int bonusCoins)
        {
            if (!IsUsingOriginalUI || _gsCollectedObj == null || !isActiveAndEnabled) return;
            if (_gsCollectedCo != null) StopCoroutine(_gsCollectedCo);
            _gsCollectedCo = StartCoroutine(GoldenCollectedRoutine(bonusCoins));
        }

        private IEnumerator GoldenCollectedRoutine(int bonusCoins)
        {
            if (_gsCollectedAmount != null) _gsCollectedAmount.text = $"+{bonusCoins}";
            if (_gsCollectedSub != null) _gsCollectedSub.text = "黄金球赏金!";
            _gsCollectedObj.SetActive(true);
            if (_gsCollectedAnim != null)
            {
                _gsCollectedAnim.Rebind();
                _gsCollectedAnim.Play("Show", 0, 0f);
            }
            yield return new WaitForSeconds(2.15f);
            if (_gsCollectedObj != null) _gsCollectedObj.SetActive(false);
        }

        private void HideAllMessagePanels()
        {
            if (_pointsToWinObj != null) _pointsToWinObj.SetActive(false);
            if (_matchPointObj != null) _matchPointObj.SetActive(false);
            if (_bossIntroObj != null) _bossIntroObj.SetActive(false);
        }

        public void ShowFeedback(FeedbackMessage msg)
        {
            Vector3 fallbackPos = _match != null && _match.playerOne != null
                ? _match.playerOne.transform.position + Vector3.up * 1.95f
                : new Vector3(0f, 1.95f, -3f);
            ShowFeedbackAtWorldPos(msg, fallbackPos);
        }

        public void ShowFeedbackAtWorldPos(FeedbackMessage msg, Vector3 worldPos)
        {
            if (msg == FeedbackMessage.None || !isActiveAndEnabled) return;

            if (IsUsingOriginalUI && _feedbackWorldInst != null)
            {
                // Original FeedbackMessage handles Perfect/Super/Good/TooLate/TooEarly right above the hitter!
                // (IN/OUT already have the original 3D InOutIndicator VFX on the court!)
                if (msg == FeedbackMessage.In || msg == FeedbackMessage.Out) return;

                if (_feedbackCo != null) StopCoroutine(_feedbackCo);
                _feedbackCo = StartCoroutine(OriginalFeedbackWorldRoutine(msg, worldPos));
                return;
            }

            if (feedbackText == null) return;
            if (_feedbackCo != null) StopCoroutine(_feedbackCo);
            _feedbackCo = StartCoroutine(LegacyFeedbackRoutine(msg));
        }

        private IEnumerator OriginalFeedbackWorldRoutine(FeedbackMessage msg, Vector3 worldPos)
        {
            if (_feedbackWorldCanvas != null && _feedbackWorldCanvas.worldCamera == null)
                _feedbackWorldCanvas.worldCamera = Camera.main;

            _feedbackWorldInst.transform.position = worldPos + Vector3.up * 1.85f;
            if (Camera.main != null)
                _feedbackWorldInst.transform.rotation = Camera.main.transform.rotation;

            if (_fbPerfect != null) _fbPerfect.gameObject.SetActive(false);
            if (_fbGood != null) _fbGood.gameObject.SetActive(false);
            if (_fbTooLate != null) _fbTooLate.gameObject.SetActive(false);
            if (_fbTooEarly != null) _fbTooEarly.gameObject.SetActive(false);

            switch (msg)
            {
                case FeedbackMessage.Super:
                    if (_fbPerfect != null) { _fbPerfect.text = "超杀！"; _fbPerfect.gameObject.SetActive(true); }
                    break;
                case FeedbackMessage.Perfect:
                    if (_fbPerfect != null) { _fbPerfect.text = "完美！"; _fbPerfect.gameObject.SetActive(true); }
                    break;
                case FeedbackMessage.Good:
                    if (_fbGood != null) { _fbGood.text = "不错"; _fbGood.gameObject.SetActive(true); }
                    break;
                case FeedbackMessage.TooLate:
                    if (_fbTooLate != null) { _fbTooLate.text = "太晚了"; _fbTooLate.gameObject.SetActive(true); }
                    break;
                case FeedbackMessage.TooEarly:
                    if (_fbTooEarly != null) { _fbTooEarly.text = "太早了"; _fbTooEarly.gameObject.SetActive(true); }
                    break;
            }

            _feedbackWorldInst.SetActive(true);
            if (_feedbackAnim != null)
            {
                _feedbackAnim.Rebind();
                _feedbackAnim.Play("New State", 0, 0f);
            }
            yield return new WaitForSeconds(0.9f);
            if (_feedbackWorldInst != null) _feedbackWorldInst.SetActive(false);
        }

        private IEnumerator LegacyFeedbackRoutine(FeedbackMessage msg)
        {
            feedbackText.gameObject.SetActive(true);
            switch (msg)
            {
                case FeedbackMessage.Super: feedbackText.text = "超杀！"; break;
                case FeedbackMessage.Perfect: feedbackText.text = "完美！"; break;
                case FeedbackMessage.Good: feedbackText.text = "不错"; break;
                case FeedbackMessage.TooLate: feedbackText.text = "太晚了"; break;
                case FeedbackMessage.TooEarly: feedbackText.text = "太早了"; break;
                case FeedbackMessage.Out: feedbackText.text = "出界！"; break;
                case FeedbackMessage.In: feedbackText.text = "界内！"; break;
                default: feedbackText.text = ""; break;
            }
            feedbackText.color = Color.white;
            yield return new WaitForSeconds(0.75f);
            feedbackText.gameObject.SetActive(false);
        }

        public void ShowBanner(string text, Color color, float duration)
        {
            if (IsUsingOriginalUI) return; // Original UI uses PointsToWin / MatchPoint / BossIntro / ScoreScreen!
            if (bannerGroup == null || bannerText == null || !isActiveAndEnabled) return;
            if (_bannerCo != null) StopCoroutine(_bannerCo);
            _bannerCo = StartCoroutine(LegacyBannerRoutine(text, color, duration));
        }

        private IEnumerator LegacyBannerRoutine(string text, Color color, float duration)
        {
            bannerGroup.gameObject.SetActive(true);
            bannerText.text = text;
            bannerText.color = color;
            bannerGroup.alpha = 1f;
            yield return new WaitForSeconds(Mathf.Max(0.3f, duration));
            bannerGroup.gameObject.SetActive(false);
        }

        // ==================== Prefab Instantiation & Binding ====================

        private GameObject InstantiateIntoOriginalCanvas(GameObject prefab, string instanceName)
        {
            GameObject inst = Instantiate(prefab, _origCanvasRoot.transform, false);
            inst.name = instanceName;

            // Remove nested Canvas/CanvasScaler/GraphicRaycaster on prefab root so it shares OriginalBattleUICanvas cleanly
            GraphicRaycaster gr = inst.GetComponent<GraphicRaycaster>();
            if (gr != null) Destroy(gr);
            CanvasScaler cs = inst.GetComponent<CanvasScaler>();
            if (cs != null) Destroy(cs);
            Canvas c = inst.GetComponent<Canvas>();
            if (c != null) Destroy(c);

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

            // Disable raycastTarget on ALL graphics so court swipes are NEVER blocked; buttons re-enable their own target!
            Graphic[] graphics = inst.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }
            EnsureTMPChineseFallbackOnTree(inst);
            return inst;
        }

        public static TMP_FontAsset EnsureDynamicChineseFallback(OriginalBattleUIRegistry reg)
        {
            if (_dynamicChineseFallback != null) return _dynamicChineseFallback;
            Font ttf = reg != null ? reg.chineseTtfFont : null;
            if (ttf == null) return null;

            _dynamicChineseFallback = TMP_FontAsset.CreateFontAsset(ttf);
            if (_dynamicChineseFallback != null)
            {
                _dynamicChineseFallback.name = "Runtime_NotoSansSC_Black_SDF";
                if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(_dynamicChineseFallback))
                {
                    TMP_Settings.fallbackFontAssets.Insert(0, _dynamicChineseFallback);
                }
            }
            return _dynamicChineseFallback;
        }

        public static void EnsureTMPChineseFallbackOnTree(GameObject root)
        {
            if (root == null) return;
            TMP_FontAsset cn = EnsureDynamicChineseFallback(OriginalBattleUIRegistry.Load());
            TMP_Text[] tmps = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                TMP_Text t = tmps[i];
                if (t == null) continue;

                // Repair any TMP material missing _MainTex (e.g., empty dynamic Noto preset)
                if (t.fontSharedMaterial != null && t.fontSharedMaterial.HasProperty("_MainTex") && t.fontSharedMaterial.GetTexture("_MainTex") == null)
                {
                    if (t.font != null && t.font.atlasTexture != null)
                    {
                        t.fontSharedMaterial.SetTexture("_MainTex", t.font.atlasTexture);
                    }
                    else if (cn != null)
                    {
                        t.font = cn;
                    }
                }

                if (cn != null && t.font != null && t.font != cn)
                {
                    if (t.font.fallbackFontAssetTable == null)
                        t.font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!t.font.fallbackFontAssetTable.Contains(cn))
                        t.font.fallbackFontAssetTable.Insert(0, cn);
                }
            }
        }

        private void HideLegacyPlaceholderChildren()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform ch = transform.GetChild(i);
                if (ch.GetComponent<GadgetFeedbackUI>() != null || ch.GetComponent<BattleTutorialOverlay>() != null)
                    continue;
                ch.gameObject.SetActive(false);
            }
        }

        private void BindGameCanvas(GameObject inst)
        {
            Transform bandeUp = inst.transform.Find("SafeArea/Bande Up Optimized");
            if (bandeUp != null)
            {
                _bandeUpAnimator = bandeUp.GetComponent<Animator>();

                Transform p1 = bandeUp.Find("Panel_Players");
                Transform p2 = bandeUp.Find("Panel_Players_Opponent");
                Transform p2Boss = bandeUp.Find("Panel_Players_Boss");
                Transform p2Surv = bandeUp.Find("Panel_Players_Survival");

                _p1Panel = p1 != null ? p1.gameObject : null;
                _p2NormalPanel = p2 != null ? p2.gameObject : null;
                _p2BossPanel = p2Boss != null ? p2Boss.gameObject : null;
                if (p2Surv != null) p2Surv.gameObject.SetActive(false);

                _p1Hud = BindPlayerHudPanel(p1);
                _p2NormalHud = BindPlayerHudPanel(p2);
                _p2BossHud = BindPlayerHudPanel(p2Boss);

                // Wire original Settings button to return to Home Menu!
                Transform settingsTf = bandeUp.Find("Settings button");
                if (settingsTf != null)
                {
                    Button settingsBtn = settingsTf.GetComponent<Button>();
                    if (settingsBtn != null)
                    {
                        if (settingsBtn.targetGraphic != null)
                            settingsBtn.targetGraphic.raycastTarget = true;
                        else
                        {
                            Image img = settingsTf.GetComponentInChildren<Image>(true);
                            if (img != null) img.raycastTarget = true;
                        }
                        settingsBtn.onClick.RemoveAllListeners();
                        settingsBtn.OnGameClick(() => _onBackHome?.Invoke());
                    }
                }

                // Hide unused CompareStats button during match
                Transform cmpTf = bandeUp.Find("CompareStats");
                if (cmpTf != null) cmpTf.gameObject.SetActive(false);
            }

            Transform gsApp = inst.transform.Find("SafeArea/GoldenShuttleAppears/GoldenShuttle_Appears");
            if (gsApp != null)
            {
                _gsAppearsObj = gsApp.gameObject;
                _gsAppearsAnim = gsApp.GetComponent<Animator>();
                TMP_Text t1 = FindTMP(gsApp, "Panel_GS/TItleEvent");
                TMP_Text t2 = FindTMP(gsApp, "Panel_GS/TItleEvent2");
                if (t1 != null) t1.text = "黄金";
                if (t2 != null) t2.text = "羽毛球";
                _gsAppearsObj.SetActive(false);
            }
        }

        private static PlayerHudPanel BindPlayerHudPanel(Transform panelRoot)
        {
            PlayerHudPanel hud = new PlayerHudPanel();
            if (panelRoot == null) return hud;

            hud.root = panelRoot.gameObject;
            Transform gs = panelRoot.Find("Panel_GS");
            hud.goldenBadge = gs != null ? gs.gameObject : null;
            if (hud.goldenBadge != null) hud.goldenBadge.SetActive(false);

            Transform sMain = panelRoot.Find("Panel Energy/Slider");
            Transform sYellow = panelRoot.Find("Panel Energy/Slider Temp yellow");
            hud.energySlider = sMain != null ? sMain.GetComponent<Slider>() : null;
            hud.tempYellowSlider = sYellow != null ? sYellow.GetComponent<Slider>() : null;
            if (hud.energySlider != null) { hud.energySlider.minValue = 0f; hud.energySlider.maxValue = 1f; hud.energySlider.value = 1f; }
            if (hud.tempYellowSlider != null) { hud.tempYellowSlider.minValue = 0f; hud.tempYellowSlider.maxValue = 1f; hud.tempYellowSlider.value = 1f; }

            hud.nameText = FindTMP(panelRoot, "Texts/Name");
            hud.scoreText = FindTMP(panelRoot, "Texts/Score");
            hud.trophiesText = FindTMP(panelRoot, "Texts/Trophies");

            hud.slotStringsIcon = FindImage(panelRoot, "Panel Gear/Player Mini rack/Layout/Slot1 Cordages/GS_Mini card Empty slot/Content/Image");
            hud.slotShoesIcon = FindImage(panelRoot, "Panel Gear/Player Mini rack/Layout/Slot2 Shoes/GS_Mini card Empty slot/Content/Image");
            hud.slotDrinksIcon = FindImage(panelRoot, "Panel Gear/Player Mini rack/Layout/Slot3 Drinks/GS_Mini card Empty slot/Content/Image");
            return hud;
        }

        private void BindServeCanvas(GameObject inst)
        {
            Transform cnt = inst.transform.Find("Serve/ServeCounter");
            if (cnt != null)
            {
                _serveCounterObj = cnt.gameObject;
                _serveCounterText = cnt.GetComponent<TMP_Text>();
                _serveCounterObj.SetActive(false);
            }
        }

        private void BindScoreScreen(GameObject inst)
        {
            Transform root = inst.transform.Find("Root");
            if (root == null) return;
            _scoreRoot = root.gameObject;
            _scoreAnim = root.GetComponent<Animator>();

            _scoreP1Num = FindTMP(root, "Score Player/ScoreAmount");
            _scoreP1Name = FindTMP(root, "Score Player/PlayerName");
            Transform p1Gs = root.Find("Score Player/GoldenShuttlePanel");
            if (p1Gs != null)
            {
                _scoreP1GsPanel = p1Gs.gameObject;
                _scoreP1GsAnim = p1Gs.GetComponent<Animator>();
                _scoreP1GsAmount = FindTMP(p1Gs, "Root/Amount");
                TMP_Text t1 = FindTMP(p1Gs, "Root/TItle1");
                TMP_Text t2 = FindTMP(p1Gs, "Root/TItle2");
                if (t1 != null) t1.text = "黄金";
                if (t2 != null) t2.text = "羽毛球";
            }

            _scoreP2Num = FindTMP(root, "Score Opponent/ScoreAmount");
            _scoreP2Name = FindTMP(root, "Score Opponent/PlayerName");
            Transform p2Gs = root.Find("Score Opponent/GoldenShuttlePanel");
            if (p2Gs != null)
            {
                _scoreP2GsPanel = p2Gs.gameObject;
                _scoreP2GsAnim = p2Gs.GetComponent<Animator>();
                _scoreP2GsAmount = FindTMP(p2Gs, "Root/Amount");
                TMP_Text t1 = FindTMP(p2Gs, "Root/TItle1");
                TMP_Text t2 = FindTMP(p2Gs, "Root/TItle2");
                if (t1 != null) t1.text = "黄金";
                if (t2 != null) t2.text = "羽毛球";
            }

            _scoreRoot.SetActive(false);
        }

        private void BindMessageScreen(GameObject inst)
        {
            Transform ptw = inst.transform.Find("Root/Points to win");
            if (ptw != null)
            {
                _pointsToWinObj = ptw.gameObject;
                _pointsToWinAnim = ptw.GetComponent<Animator>();
                _pointsToWinLabel = FindTMP(ptw, "Points to win panel/Text points");
                _pointsToWinCount = FindTMP(ptw, "Points to win panel/Points count");
                _pointsToWinObj.SetActive(false);
            }

            Transform mp = inst.transform.Find("Root/MatchPoint");
            if (mp != null)
            {
                _matchPointObj = mp.gameObject;
                _matchPointAnim = mp.GetComponent<Animator>();
                _matchPointLabel = FindTMP(mp, "MatchPoint panel/Text points");
                _matchPointObj.SetActive(false);
            }

            Transform boss = inst.transform.Find("Root/Boss Ui intro");
            if (boss != null)
            {
                _bossIntroObj = boss.gameObject;
                _bossIntroAnim = boss.GetComponent<Animator>();
                _bossIntroTitle = FindTMP(boss, "Title");
                _bossIntroDesc = FindTMP(boss, "Description");
                _bossIntroObj.SetActive(false);
            }

            Transform surv = inst.transform.Find("Root/Survival Ui intro");
            if (surv != null) surv.gameObject.SetActive(false);

            Transform gsc = inst.transform.Find("GoldenShuttleCollectedBanner/GoldenShuttleCollected_AlertBanner");
            if (gsc != null)
            {
                _gsCollectedObj = gsc.gameObject;
                _gsCollectedAnim = gsc.GetComponent<Animator>();
                _gsCollectedAmount = FindTMP(gsc, "Root/Amount");
                _gsCollectedSub = FindTMP(gsc, "Root/Subtitle");
                _gsCollectedObj.SetActive(false);
            }
        }

        private void BindFeedbackWorld(GameObject inst)
        {
            _feedbackWorldCanvas = inst.GetComponentInChildren<Canvas>(true);
            Transform root = inst.transform.Find("Canvas/Root");
            if (root != null)
            {
                _feedbackAnim = root.GetComponent<Animator>();
                _fbPerfect = FindTMP(root, "PerfectMessage");
                _fbGood = FindTMP(root, "GoodMessage");
                _fbTooLate = FindTMP(root, "TooLate");
                _fbTooEarly = FindTMP(root, "TooEarly");
            }
            Graphic[] gs = inst.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < gs.Length; i++) gs[i].raycastTarget = false;
            EnsureTMPChineseFallbackOnTree(inst);
            inst.SetActive(false);
        }

        private static TMP_Text FindTMP(Transform root, string path)
        {
            if (root == null) return null;
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private static Image FindImage(Transform root, string path)
        {
            if (root == null) return null;
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<Image>() : null;
        }
    }
}
