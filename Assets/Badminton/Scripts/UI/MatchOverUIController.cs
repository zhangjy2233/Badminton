using System;
using System.Collections;
using Badminton.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// End-of-match settlement controller.
    /// Automatically instantiates and drives the authentic original MatchOverScreen.prefab
    /// (Victory/Defeat panels, MatchOverMessageController ShowMessage reveal, SunLightEffectSlow Wheel spin,
    /// PS_Confetti_Single_Blast, Fx Fire victory/Defeat, PS_stars, StreakCounter, Coin_ico, Button_CTA)
    /// localized 100% into Chinese and adapted cleanly for Douyin Mini-Game stage progression.
    /// Falls back cleanly to legacy MatchOverUI_Runtime if the original prefab is unavailable.
    /// </summary>
    public class MatchOverUIController : MonoBehaviour
    {
        public CanvasGroup rootGroup;
        public RectTransform panelRect;
        public Text titleText;
        public Text finalScoreText;
        public Text statsSummaryText;
        public Button rematchButton;

        public event Action OnRematchClicked;
        public event Action OnHomeClicked;
        public event Action<RankMatchSetup, MatchSummaryStats> OnCompareStatsClicked;
        public event Action<RankMatchSettlement> OnPostMatchPromotionsReady;

        private Text _rematchBtnText;
        private Button _homeButton;
        private bool coinsShown, skillsShown;
        private Image _rewardIcon;
        private Sprite _trophyIcon;

        // Phase 1 Rank settlement UI overlays on top of Original MatchOverScreen
        private GameObject _otherRewardsContainer;
        private Transform _otherRewardIconSlot;
        private Text _otherRewardTitleTxt;
        private Text _otherRewardSubTxt;
        private Button _compareStatsBtn;
        private GameObject _rankStreakBannerObj;
        private Text _rankStreakBannerTxt;
        private RankMatchSetup _lastRankSetup;
        private MatchSummaryStats _lastSummary;
        private RankMatchSettlement _lastRankSettlement;

        // ==================== Original MatchOverScreen Bindings ====================
        private bool _usingOriginalUI;
        private GameObject _origCanvasRoot;
        private GameObject _origInst;
        private GameObject _origRootObj;
        private Animator _origRootAnim;
        private RawImage _patternScrolling;

        private GameObject _victoryPanel;
        private GameObject _defeatPanel;
        private TMP_Text _victoryTitleText;
        private TMP_Text _defeatTitleText;
        private Animator _wheelAnim;
        private ParticleSystem[] _victoryParticles;
        private ParticleSystem[] _defeatParticles;
        private ParticleSystem _bgStarsParticle;

        private TMP_Text _playerLeftName;
        private TMP_Text _playerRightName;
        private TMP_Text _scoreLeftText;
        private TMP_Text _scoreRightText;

        private GameObject _yourTrophiesGroup;
        private TMP_Text _yourTrophiesTitle;
        private TMP_Text _yourTrophiesAmount;

        private GameObject _priceRewardsGroup;
        private TMP_Text _priceRewardsTitle;
        private TMP_Text _priceRewardsAmount;

        private GameObject _gsRewardsGroup;
        private TMP_Text _gsRewardsTitle;
        private TMP_Text _gsRewardsAmount;

        private Button _origPrimaryBtn;
        private TMP_Text _origPrimaryBtnText;
        private Button _origHomeBtn;
        private TMP_Text _origHomeBtnText;

        private TMP_Text _topCoinsText;
        private GameObject _streakCounterObj;
        private Animator _streakAnim;
        private TMP_Text _streakTitleText;
        private TMP_Text _streakCountText;
        private TMP_Text _streakBonusText;
        private TMP_Text _streakPlusText;

        private Coroutine _showDelayCo;

        private void Awake()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveAllListeners();
                rematchButton.OnGameClick(() => OnRematchClicked?.Invoke());
                _rematchBtnText = rematchButton.GetComponentInChildren<Text>();
            }
            EnsureHomeButton();
        }

        private void OnDestroy()
        {
            if (_origCanvasRoot != null)
                Destroy(_origCanvasRoot);
        }

        private void Update()
        {
            if (_usingOriginalUI && _patternScrolling != null && _origCanvasRoot != null && _origCanvasRoot.activeSelf)
            {
                Rect uv = _patternScrolling.uvRect;
                uv.x += Time.unscaledDeltaTime * 0.045f;
                uv.y += Time.unscaledDeltaTime * 0.03f;
                _patternScrolling.uvRect = uv;
            }
        }

        private void EnsureOriginalUI()
        {
            if (_usingOriginalUI) return;

            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null || reg.matchOverScreenPrefab == null) return;

            BattleHUDController.EnsureDynamicChineseFallback(reg);

            _origCanvasRoot = new GameObject("OriginalMatchOverCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas cvs = _origCanvasRoot.GetComponent<Canvas>();
            cvs.renderMode = RenderMode.ScreenSpaceOverlay;
            cvs.sortingOrder = 15; // Above BattleHUD (2) and BattleUICanvas (10)

            CanvasScaler scaler = _origCanvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170f, 1421f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _origInst = Instantiate(reg.matchOverScreenPrefab, _origCanvasRoot.transform, false);
            _origInst.name = "Orig_MatchOverScreen";
            StretchFull(_origInst.GetComponent<RectTransform>());

            // Bind & prune unused original monetization/ad subtrees so Animator can never resurrect them
            Transform root = _origInst.transform.Find("Root");
            if (root == null)
            {
                Destroy(_origCanvasRoot);
                _origCanvasRoot = null;
                return;
            }
            _origRootObj = root.gameObject;
            _origRootAnim = root.GetComponent<Animator>();

            DestroyChild(root, "Versus zone/Fast pass banner");
            DestroyChild(root, "Versus zone/VIP Banner");
            DestroyChild(root, "Versus zone/Versus layout/PlayerLeft/ProfilButton");
            DestroyChild(root, "Versus zone/Versus layout/PlayerLeft/Trophies");
            DestroyChild(root, "Versus zone/Versus layout/PlayerRight/ProfilButton");
            DestroyChild(root, "Versus zone/Versus layout/PlayerRight/Trophies");
            DestroyChild(root, "Rewards/Panel/YourTrophies/VIP");
            DestroyChild(root, "Rewards/Panel/YourTrophies/Fast pass");
            DestroyChild(root, "Rewards/Panel/PriceRewards/VIP");
            DestroyChild(root, "Rewards/Panel/PriceRewards/Fast pass");
            DestroyChild(root, "Rewards/Panel/PriceRewards/DoubleCoinsEvent");
            DestroyChild(root, "FirstButtons/Continue/DoubleGS");
            DestroyChild(root, "FirstButtons/WinAdsButtons");
            DestroyChild(root, "FirstButtons/LoseAdButton");
            DestroyChild(root, "FirstButtons/TapToContinueRoot/TapToContinue/TapToContinueAfterRv");
            DestroyChild(root, "SafeArea/CompareStats");
            DestroyChild(root, "SafeArea/TopElements/StreakCounter");

            // Phase 1: Hide original mid Blue/Red score banner (5:2) and shift Rewards panel slightly up
            Transform bgColorsTr = root.Find("Versus zone/BG colors");
            if (bgColorsTr != null) bgColorsTr.gameObject.SetActive(false);
            Transform vsLayoutTr = root.Find("Versus zone/Versus layout");
            if (vsLayoutTr != null) vsLayoutTr.gameObject.SetActive(false);
            Transform scoresTr = root.Find("Versus zone/Scores");
            if (scoresTr != null) scoresTr.gameObject.SetActive(false);
            Transform rewardsPanelTr = root.Find("Rewards");
            if (rewardsPanelTr is RectTransform rewardsRt)
                rewardsRt.anchoredPosition += new Vector2(0f, 120f);

            // Background scrolling pattern & star particles
            Transform patTr = root.Find("Universal BG/BG Basic/PatternScrolling");
            if (patTr != null)
            {
                _patternScrolling = patTr.GetComponent<RawImage>();
                if (_patternScrolling != null)
                {
                    // Match original crisp repeating diagonal badminton/star wallpaper density
                    _patternScrolling.uvRect = new Rect(0f, 0f, 6f, 6f);
                    _patternScrolling.color = new Color(0.37f, 0.68f, 1f, 0.085f);
                }
            }
            Transform starsTr = root.Find("Universal BG/BG Basic/PS_stars");
            if (starsTr != null) _bgStarsParticle = starsTr.GetComponent<ParticleSystem>();

            // Restore 1:1 original diagonal Blue/Red score banner split & clipped racket watermarks
            // (replaces stripped Coffee.SoftMaskForUGUI SoftMask with standard Unity UI Mask on Shape!)
            SetupDiagonalScoreBannerMask(root, "Versus zone/BG colors/Left");
            SetupDiagonalScoreBannerMask(root, "Versus zone/BG colors/Right");

            // Victory & Defeat panels + VFX
            Transform vicTr = root.Find("Versus zone/Panel Cup/Victory panel");
            if (vicTr != null)
            {
                _victoryPanel = vicTr.gameObject;
                _victoryTitleText = FindTMP(vicTr, "Victory text");
                Transform wheelTr = vicTr.Find("Wheel");
                if (wheelTr != null) _wheelAnim = wheelTr.GetComponent<Animator>();
                _victoryParticles = vicTr.GetComponentsInChildren<ParticleSystem>(true);
                TuneCupFlameTransform(vicTr, "Fx Fire victory");
            }

            Transform defTr = root.Find("Versus zone/Panel Cup/Defeat panel");
            if (defTr != null)
            {
                _defeatPanel = defTr.gameObject;
                _defeatTitleText = FindTMP(defTr, "Defeat text");
                _defeatParticles = defTr.GetComponentsInChildren<ParticleSystem>(true);
                TuneCupFlameTransform(defTr, "Fx Fire Defeat");
            }

            // Player names & Scores
            _playerLeftName = FindTMP(root, "Versus zone/Versus layout/PlayerLeft/PlayerName");
            _playerRightName = FindTMP(root, "Versus zone/Versus layout/PlayerRight/PlayerName");
            _scoreLeftText = FindTMP(root, "Versus zone/Scores/Score/Image/ScoreAmount");
            _scoreRightText = FindTMP(root, "Versus zone/Scores/Score Adv/Image/ScoreAmount");

            // Rewards panel
            Transform ytTr = root.Find("Rewards/Panel/YourTrophies");
            if (ytTr != null)
            {
                _yourTrophiesGroup = ytTr.gameObject;
                _yourTrophiesTitle = FindTMP(ytTr, "YourTrophiesTitle");
                _yourTrophiesAmount = FindTMP(ytTr, "Trophies/TrophiesAmount");
                _rewardIcon = ytTr.Find("Trophies/Image")?.GetComponent<Image>();
                if (_rewardIcon) _trophyIcon = _rewardIcon.sprite;
            }
            Transform prTr = root.Find("Rewards/Panel/PriceRewards");
            if (prTr != null)
            {
                _priceRewardsGroup = prTr.gameObject;
                _priceRewardsTitle = FindTMP(prTr, "RewardsTitle");
                _priceRewardsAmount = FindTMP(prTr, "Rewards/RewardAmount");
            }
            Transform gsTr = root.Find("Rewards/Panel/GSRewards");
            if (gsTr != null)
            {
                _gsRewardsGroup = gsTr.gameObject;
                _gsRewardsTitle = FindTMP(gsTr, "RewardsTitle");
                _gsRewardsAmount = FindTMP(gsTr, "Rewards/RewardAmount");
            }

            // Buttons: Primary Continue CTA + Secondary TapToContinue (Back Home / Upgrade)
            Transform contGroup = root.Find("FirstButtons/Continue");
            if (contGroup != null) contGroup.gameObject.SetActive(true);
            Transform primaryTr = root.Find("FirstButtons/Continue/DoubleRewardsTrophy");
            if (primaryTr != null)
            {
                primaryTr.gameObject.SetActive(true);
                RectTransform prt = primaryTr.GetComponent<RectTransform>();
                if (prt != null) prt.sizeDelta = new Vector2(440f, 136f);
                _origPrimaryBtn = primaryTr.GetComponent<Button>();
                _origPrimaryBtnText = FindTMP(primaryTr, "Continue");
                if (_origPrimaryBtnText != null)
                {
                    RectTransform trt = _origPrimaryBtnText.GetComponent<RectTransform>();
                    if (trt != null) trt.sizeDelta = new Vector2(-40f, -24f);
                    _origPrimaryBtnText.fontSize = 46f;
                    _origPrimaryBtnText.enableAutoSizing = true;
                    _origPrimaryBtnText.fontSizeMin = 30f;
                    _origPrimaryBtnText.fontSizeMax = 48f;
                }
                if (_origPrimaryBtn != null)
                {
                    _origPrimaryBtn.onClick.RemoveAllListeners();
                    _origPrimaryBtn.OnGameClick(() => OnRematchClicked?.Invoke());
                }
            }

            Transform tapTr = root.Find("FirstButtons/TapToContinueRoot/TapToContinue/TapToContinue");
            if (tapTr != null)
            {
                tapTr.gameObject.SetActive(true);
                _origHomeBtn = tapTr.GetComponent<Button>();
                _origHomeBtnText = tapTr.GetComponent<TMP_Text>();
                if (_origHomeBtnText != null)
                {
                    _origHomeBtnText.color = new Color(0.75f, 0.82f, 0.96f, 0.78f);
                    _origHomeBtnText.fontSize = 36f;
                }
                if (_origHomeBtn != null)
                {
                    _origHomeBtn.onClick.RemoveAllListeners();
                    _origHomeBtn.OnGameClick(() => OnHomeClicked?.Invoke());
                }
            }

            // Top Coins & StreakCounter (hide unused '+' IAP icon)
            DestroyChild(root, "SafeArea/TopElements/CounterCoins/Icon_Add");
            _topCoinsText = FindTMP(root, "SafeArea/TopElements/CounterCoins/AmountText");
            Transform streakTr = root.Find("SafeArea/TopElements/StreakCounter");
            if (streakTr != null)
            {
                _streakCounterObj = streakTr.gameObject;
                _streakAnim = streakTr.GetComponent<Animator>();
                _streakTitleText = FindTMP(streakTr, "Root/WS text");
                _streakCountText = FindTMP(streakTr, "Root/StreakIcon/Streak Amount");
                _streakBonusText = FindTMP(streakTr, "Root/SupplementaryTrophies/TrophiesAmount");
                _streakPlusText = FindTMP(streakTr, "Root/SupplementaryTrophies/TrophiesAmount/TrophiesPlus");
            }

            // Attach UIParticleGraphic to every UI ParticleSystem so confetti/fire/embers/stars render in ScreenSpaceOverlay!
            ParticleSystem[] allPs = _origInst.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < allPs.Length; i++)
            {
                if (allPs[i] == null) continue;
                UIParticleGraphic g = allPs[i].GetComponent<UIParticleGraphic>();
                if (g == null) g = allPs[i].gameObject.AddComponent<UIParticleGraphic>();
                g.BindParticleSystem(allPs[i]);
            }

            // Disable non-button raycastTargets so buttons are crisp & responsive
            Graphic[] graphics = _origInst.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;
            EnableButtonRaycast(_origPrimaryBtn);
            EnableButtonRaycast(_origHomeBtn);

            // Patch Chinese TMP fallback font on all TMP_Text nodes
            BattleHUDController.EnsureTMPChineseFallbackOnTree(_origInst);

            // Build Phase 1 extensions: Streak flame banner, CompareStats button, Expandable Other Rewards container
            BuildPhase1RankExtensions(_origCanvasRoot.transform);

            // Hide legacy placeholder panel children
            HideLegacyPlaceholderChildren();

            _origCanvasRoot.SetActive(false);
            _usingOriginalUI = true;
        }

        private void BuildPhase1RankExtensions(Transform canvasParent)
        {
            Font font = Phase1UIHelper.ResolveChineseFont();

            // Win streak flame banner (visible only when won && winStreak >= 3)
            var streakBg = Phase1UIHelper.CreatePanel(canvasParent, "RankStreakFlame", new Color(0.88f, 0.34f, 0.10f, 0.95f));
            var stRt = streakBg.rectTransform;
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -110f);
            stRt.sizeDelta = new Vector2(360f, 58f);
            streakBg.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColGold;
            _rankStreakBannerTxt = Phase1UIHelper.CreateText(streakBg.transform, "Txt", "🔥 3连胜 (+1杯)", font, 28, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_rankStreakBannerTxt.rectTransform);
            _rankStreakBannerObj = streakBg.gameObject;
            _rankStreakBannerObj.SetActive(false);

            // Right-side "比较统计数据" button
            _compareStatsBtn = Phase1UIHelper.CreateButton(canvasParent, "CompareStatsBtn", "比较统计数据", font, 26, new Color(0.14f, 0.42f, 0.78f, 0.95f), out _, out _, () =>
            {
                OnCompareStatsClicked?.Invoke(_lastRankSetup, _lastSummary);
            });
            var csrt = (RectTransform)_compareStatsBtn.transform;
            csrt.anchorMin = csrt.anchorMax = new Vector2(1f, 1f);
            csrt.pivot = new Vector2(1f, 1f);
            csrt.anchoredPosition = new Vector2(-28f, -108f);
            csrt.sizeDelta = new Vector2(228f, 64f);

            // Expandable "其他奖励" dark container under the dual reward capsules
            var otherBg = Phase1UIHelper.CreatePanel(canvasParent, "OtherRewardsContainer", new Color(0.06f, 0.11f, 0.22f, 0.92f));
            var ort = otherBg.rectTransform;
            ort.anchorMin = ort.anchorMax = new Vector2(0.5f, 0.5f);
            ort.anchoredPosition = new Vector2(0f, -172f);
            ort.sizeDelta = new Vector2(740f, 152f);
            otherBg.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColPurple;

            var hdr = Phase1UIHelper.CreateText(otherBg.transform, "Header", "其他奖励", font, 22, Phase1UIHelper.ColMuted, TextAnchor.MiddleLeft);
            hdr.rectTransform.anchorMin = new Vector2(0.04f, 0.74f);
            hdr.rectTransform.anchorMax = new Vector2(0.40f, 0.96f);
            hdr.rectTransform.offsetMin = hdr.rectTransform.offsetMax = Vector2.zero;

            var icoSlot = new GameObject("IconSlot", typeof(RectTransform));
            icoSlot.transform.SetParent(otherBg.transform, false);
            var isrt = icoSlot.GetComponent<RectTransform>();
            isrt.anchorMin = isrt.anchorMax = new Vector2(0.14f, 0.42f);
            isrt.sizeDelta = new Vector2(96f, 96f);
            _otherRewardIconSlot = icoSlot.transform;

            _otherRewardTitleTxt = Phase1UIHelper.CreateText(otherBg.transform, "Title", "普通礼盒", font, 32, Phase1UIHelper.ColGold, TextAnchor.MiddleLeft, true);
            _otherRewardTitleTxt.rectTransform.anchorMin = new Vector2(0.26f, 0.38f);
            _otherRewardTitleTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            _otherRewardTitleTxt.rectTransform.offsetMin = _otherRewardTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _otherRewardSubTxt = Phase1UIHelper.CreateText(otherBg.transform, "Sub", "已放入主页礼盒槽", font, 24, Color.white, TextAnchor.MiddleLeft);
            _otherRewardSubTxt.rectTransform.anchorMin = new Vector2(0.26f, 0.08f);
            _otherRewardSubTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.42f);
            _otherRewardSubTxt.rectTransform.offsetMin = _otherRewardSubTxt.rectTransform.offsetMax = Vector2.zero;

            _otherRewardsContainer = otherBg.gameObject;
            _otherRewardsContainer.SetActive(false);
        }

        private static void SetupDiagonalScoreBannerMask(Transform root, string sidePath)
        {
            Transform side = root.Find(sidePath);
            if (side == null) return;
            // Disable the unmasked rectangular parent image so the diagonal Shape sprite defines the exact slanted edge!
            Image parentImg = side.GetComponent<Image>();
            if (parentImg != null) parentImg.enabled = false;

            Transform shape = side.Find("Shape");
            if (shape != null)
            {
                Image shapeImg = shape.GetComponent<Image>();
                if (shapeImg != null) shapeImg.enabled = true;
                Mask mask = shape.GetComponent<Mask>();
                if (mask == null) mask = shape.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = false;
            }
        }

        private static void TuneCupFlameTransform(Transform panelTr, string fxName)
        {
            Transform fx = panelTr.Find(fxName);
            if (fx == null) return;
            Transform fb = fx.Find("Fireback");
            if (fb != null)
            {
                RectTransform rt = fb.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.localScale = new Vector3(0.78f, 0.72f, 1f);
                    rt.anchoredPosition = new Vector2(0f, 292f);
                }
            }
            Transform ff = fx.Find("Firefront");
            if (ff != null)
            {
                RectTransform rt = ff.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.localScale = new Vector3(0.55f, 0.52f, 1f);
                    rt.anchoredPosition = new Vector2(0f, 286f);
                }
            }
        }

        private static void StyleTitleText(TMP_Text tmp, Color topCol, Color bottomCol, Color outlineCol)
        {
            if (tmp == null) return;
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradient = new VertexGradient(topCol, topCol, bottomCol, bottomCol);

            // Switch to our dynamic NotoSansSC SDF font so Chinese title glyphs directly receive the outline & gradient!
            TMP_FontAsset cn = BattleHUDController.EnsureDynamicChineseFallback(OriginalBattleUIRegistry.Load());
            if (cn != null && tmp.font != cn)
            {
                tmp.font = cn;
            }

            // Only modify outline on active TMP with initialized material (calling outlineWidth while inactive throws NRE in TMP!)
            if (tmp.gameObject.activeInHierarchy && tmp.fontSharedMaterial != null)
            {
                Material mat = tmp.fontMaterial;
                if (mat != null)
                {
                    mat.EnableKeyword("OUTLINE_ON");
                    if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
                    if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
                        mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineCol);
                }
            }
        }

        private void HideLegacyPlaceholderChildren()
        {
            if (panelRect != null) panelRect.gameObject.SetActive(false);
            if (rootGroup != null)
            {
                rootGroup.alpha = 0f;
                rootGroup.blocksRaycasts = false;
                rootGroup.interactable = false;
            }
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(false);
        }

        private void EnsureHomeButton()
        {
            if (_homeButton != null || rematchButton == null || rematchButton.transform.parent == null) return;

            GameObject clone = Instantiate(rematchButton.gameObject, rematchButton.transform.parent);
            clone.name = "BackHomeUpgradeBtn";
            _homeButton = clone.GetComponent<Button>();
            _homeButton.onClick.RemoveAllListeners();
            _homeButton.OnGameClick(() => OnHomeClicked?.Invoke());

            Image img = clone.GetComponent<Image>();
            if (img != null) img.color = new Color(0.20f, 0.34f, 0.56f, 1f);

            Text txt = clone.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = "返回主页";
                txt.color = Color.white;
            }

            void Place(RectTransform rect, float y, float w, float h)
            {
                if (!rect) return;
                rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
                rect.anchoredPosition=new Vector2(0,y);
                rect.sizeDelta=new Vector2(w,h);
            }
            void Caption(Text text,int fontSize)
            {
                if(!text)return;
                text.fontStyle=FontStyle.Normal;
                text.fontSize=fontSize;
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=22;
                text.resizeTextMaxSize=fontSize;
                text.alignment=TextAnchor.MiddleCenter;
                text.raycastTarget=false;
                foreach(var effect in text.GetComponents<Shadow>())effect.enabled=false;
            }
            var art=GadgetAssets.Load();
            if(panelRect)
            {
                Place(panelRect,0,884,872);
                var panel=panelRect.GetComponent<Image>();
                if(panel)
                {
                    panel.sprite=art.Art("RB_128px");
                    panel.type=Image.Type.Sliced;
                    panel.color=new Color(.049f,.137f,.284f,.989f);
                }
            }
            if(titleText)Place(titleText.rectTransform,335,820,105);
            if(finalScoreText)Place(finalScoreText.rectTransform,222,800,110);
            if(statsSummaryText)
            {
                Place(statsSummaryText.rectTransform,10,810,278);
                statsSummaryText.lineSpacing=1.14f;
            }
            Caption(titleText,59);
            Caption(finalScoreText,83);
            Caption(statsSummaryText,33);
            Caption(_rematchBtnText,38);
            Caption(txt,36);
            Place(rematchButton.GetComponent<RectTransform>(),-208,660,112);
            Place(clone.GetComponent<RectTransform>(),-340,660,104);
            foreach(var button in new[]{rematchButton,_homeButton})
            {
                var face=button.GetComponent<Image>();
                if(!face)continue;
                face.sprite=art.Art("RB_128px");
                face.type=Image.Type.Sliced;
                face.pixelsPerUnitMultiplier=2.6f;
            }
        }

        public void Show(MatchSummaryStats stats)
        {
            ShowWithRewards(stats, default, default);
        }

        public void ShowWithRankResult(MatchSummaryStats stats, RankMatchSettlement settlement, RankMatchSetup setup)
        {
            _lastSummary = stats;
            _lastRankSettlement = settlement;
            _lastRankSetup = setup;
            gameObject.SetActive(true);
            EnsureOriginalUI();

            if (_usingOriginalUI)
            {
                if (_showDelayCo != null) StopCoroutine(_showDelayCo);
                _showDelayCo = StartCoroutine(ShowOriginalRankMatchOverRoutine(stats, settlement, setup));
                return;
            }

            // Fallback when original prefab unavailable
            ShowWithRewards(stats, new MatchRewardResult { won = settlement.won, totalCoinsEarned = settlement.coinsEarned }, default);
            OnPostMatchPromotionsReady?.Invoke(settlement);
        }

        private IEnumerator ShowOriginalRankMatchOverRoutine(MatchSummaryStats stats, RankMatchSettlement settlement, RankMatchSetup setup)
        {
            if (_origCanvasRoot != null) _origCanvasRoot.SetActive(false);
            yield return new WaitForSeconds(0.85f);

            bool won = settlement.won;
            _origCanvasRoot.SetActive(true);
            if (_origRootObj != null) _origRootObj.SetActive(true);

            PopulateOriginalRankUI(settlement, won);

            if (_origRootAnim != null)
            {
                _origRootAnim.Rebind();
                _origRootAnim.Play("ShowMessage", 0, 0f);
            }
            if (_bgStarsParticle != null)
            {
                _bgStarsParticle.gameObject.SetActive(true);
                _bgStarsParticle.Clear(true);
                _bgStarsParticle.Play(true);
            }
            if (won)
            {
                if (_wheelAnim != null) { _wheelAnim.Rebind(); _wheelAnim.Play("WheelSpin", 0, 0f); }
                PlayParticleArray(_victoryParticles);
                StopParticleArray(_defeatParticles);
            }
            else
            {
                StopParticleArray(_victoryParticles);
                PlayParticleArray(_defeatParticles);
            }

            if (settlement.coinsEarned > 0)
            {
                coinsShown = true;
                BattleAudioManager.Current?.PlayCurrency(RewardCurrency.Coins, false);
            }

            // After 0.65s settle pop-in, trigger independent Rank Promotion modal queue if crossed new milestone(s)
            yield return new WaitForSecondsRealtime(0.65f);
            if (settlement.newPromotions != null && settlement.newPromotions.Count > 0)
                OnPostMatchPromotionsReady?.Invoke(settlement);

            _showDelayCo = null;
        }

        private void PopulateOriginalRankUI(RankMatchSettlement s, bool won)
        {
            if (_victoryPanel != null) _victoryPanel.SetActive(won);
            if (_defeatPanel != null) _defeatPanel.SetActive(!won);

            if (_victoryTitleText != null)
            {
                _victoryTitleText.text = "胜利!";
                _victoryTitleText.alignment = TextAlignmentOptions.Center;
                StyleTitleText(_victoryTitleText, new Color(1f, 0.96f, 0.62f, 1f), new Color(1f, 0.54f, 0.08f, 1f), new Color(0.36f, 0.13f, 0f, 1f));
            }
            if (_defeatTitleText != null)
            {
                _defeatTitleText.text = "失败";
                _defeatTitleText.alignment = TextAlignmentOptions.Center;
                StyleTitleText(_defeatTitleText, Color.white, new Color(0.56f, 0.66f, 0.84f, 1f), new Color(0.11f, 0.17f, 0.31f, 1f));
            }

            // Win streak flame banner (visible only on win && streak >= 3)
            bool showStreak = won && s.newWinStreak >= RankConfigDatabase.Data.streakMinCount;
            if (_rankStreakBannerObj != null)
            {
                _rankStreakBannerObj.SetActive(showStreak);
                if (showStreak)
                    _rankStreakBannerTxt.text = $"🔥 {s.newWinStreak}连胜 (额外 +{s.streakBonusTrophy}杯)";
            }
            if (_compareStatsBtn != null) _compareStatsBtn.gameObject.SetActive(true);

            // Capsule 1: Trophies
            if (_yourTrophiesGroup != null) _yourTrophiesGroup.SetActive(true);
            if (_rewardIcon != null && _trophyIcon != null) _rewardIcon.sprite = _trophyIcon;
            if (_yourTrophiesTitle != null)
            {
                var curRank = RankConfigDatabase.GetRankForTrophies(s.trophiesAfter);
                _yourTrophiesTitle.text = $"奖杯 · {curRank?.displayName ?? "新秀"}";
            }
            if (_yourTrophiesAmount != null)
            {
                if (s.newbieProtected)
                    _yourTrophiesAmount.text = "新手保护 · 0杯";
                else if (s.floorProtected)
                    _yourTrophiesAmount.text = "大段保底 · 0杯";
                else
                    _yourTrophiesAmount.text = s.trophyDelta >= 0 ? $"+{s.trophyDelta}" : s.trophyDelta.ToString();
            }

            // Capsule 2: Coins reward
            if (_priceRewardsGroup != null) _priceRewardsGroup.SetActive(true);
            if (_priceRewardsTitle != null)
                _priceRewardsTitle.text = won ? (s.isFreeFallback ? "保底场金币(50%)" : "你的奖励") : "败北保底";
            if (_priceRewardsAmount != null)
                _priceRewardsAmount.text = $"+{Phase1UIHelper.FormatNumber(s.coinsEarned)}";

            if (_gsRewardsGroup != null) _gsRewardsGroup.SetActive(false);

            // Layer 2: Expandable "其他奖励" (Timed Chest drop or Full slots notice)
            if (_otherRewardsContainer != null)
            {
                bool showOther = won && (!string.IsNullOrEmpty(s.droppedChestId) || s.chestSlotsWereFull);
                _otherRewardsContainer.SetActive(showOther);
                if (showOther)
                {
                    for (int i = _otherRewardIconSlot.childCount - 1; i >= 0; i--)
                        Destroy(_otherRewardIconSlot.GetChild(i).gameObject);

                    if (!string.IsNullOrEmpty(s.droppedChestId))
                    {
                        var reg = OriginalBattleUIRegistry.Load();
                        var bagPrefab = reg?.GetBagRendererPrefab(s.droppedChestId);
                        if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _otherRewardIconSlot, 0.34f);
                        _otherRewardTitleTxt.text = Phase1UIHelper.GetChestShortName(s.droppedChestId);
                        _otherRewardTitleTxt.color = Phase1UIHelper.GetChestColor(s.droppedChestId);
                        _otherRewardSubTxt.text = $"已放入主页第 {s.droppedSlotIndex + 1} 号礼盒槽";
                    }
                    else
                    {
                        _otherRewardTitleTxt.text = "礼盒槽已满，未获得";
                        _otherRewardTitleTxt.color = Phase1UIHelper.ColOrange;
                        _otherRewardSubTxt.text = "返回主页开启定时礼盒即可腾出空槽";
                    }
                }
            }

            if (_topCoinsText != null) _topCoinsText.text = Phase1UIHelper.FormatNumber(SaveManager.Data.coins);

            // Bottom buttons: Rematch with next rank's exact entry fee + Back Home (never locked on match 1)
            var nextRank = RankConfigDatabase.GetRankForTrophies(SaveManager.Data.trophies);
            bool nextFreeFallback = nextRank != null && nextRank.entryFee > 0 && SaveManager.Data.coins < nextRank.entryFee;
            string feeLabel = (nextRank == null || nextRank.entryFee == 0)
                ? "免费入场"
                : (nextFreeFallback ? "免门票保底场" : $"消耗 {Phase1UIHelper.FormatNumber(nextRank.entryFee)} 金币");

            if (_origPrimaryBtnText != null)
                _origPrimaryBtnText.text = $"再来一局（{feeLabel}）";
            if (_origHomeBtnText != null)
                _origHomeBtnText.text = "返回主页";
            if (_origHomeBtn != null)
                _origHomeBtn.gameObject.SetActive(true);

            BattleHUDController.EnsureTMPChineseFallbackOnTree(_origInst);
            if (won)
                StyleTitleText(_victoryTitleText, new Color(1f, 0.96f, 0.62f, 1f), new Color(1f, 0.54f, 0.08f, 1f), new Color(0.36f, 0.13f, 0f, 1f));
            else
                StyleTitleText(_defeatTitleText, Color.white, new Color(0.56f, 0.66f, 0.84f, 1f), new Color(0.11f, 0.17f, 0.31f, 1f));
        }

        public void ShowWithRewards(MatchSummaryStats stats, MatchRewardResult reward, StageConfig stage)
        {
            gameObject.SetActive(true);
            EnsureOriginalUI();

            if (_usingOriginalUI)
            {
                if (_showDelayCo != null) StopCoroutine(_showDelayCo);
                _showDelayCo = StartCoroutine(ShowOriginalMatchOverRoutine(stats, reward, stage));
                return;
            }

            // Legacy fallback if MatchOverScreen.prefab is missing
            ShowLegacyFallback(stats, reward, stage);
        }

        private IEnumerator ShowOriginalMatchOverRoutine(MatchSummaryStats stats, MatchRewardResult reward, StageConfig stage)
        {
            // Give the player a crisp 0.90s beat to see the 3D EndCamera Victory Jump / Defeat animation on court
            // before opening the full-screen original MatchOverScreen (mirrors original MatchOver state timing!)
            if (_origCanvasRoot != null) _origCanvasRoot.SetActive(false);
            yield return new WaitForSeconds(0.90f);

            bool won = stats.winner == PlayerType.PlayerOne;
            _origCanvasRoot.SetActive(true);
            if (_origRootObj != null) _origRootObj.SetActive(true);
            PopulateOriginalUI(stats, reward, stage, won);
            BeginRewards(reward);

            // Trigger original MatchOverMessageController ShowMessage animation (1.92s staggered pop-in!)
            if (_origRootAnim != null)
            {
                _origRootAnim.Rebind();
                _origRootAnim.Play("ShowMessage", 0, 0f);
            }

            // Start rotating golden rays & Victory/Defeat particles
            if (_bgStarsParticle != null)
            {
                _bgStarsParticle.gameObject.SetActive(true);
                _bgStarsParticle.Clear(true);
                _bgStarsParticle.Play(true);
            }

            if (won)
            {
                if (_wheelAnim != null)
                {
                    _wheelAnim.Rebind();
                    _wheelAnim.Play("WheelSpin", 0, 0f);
                }
                PlayParticleArray(_victoryParticles);
                StopParticleArray(_defeatParticles);

                if (_streakCounterObj != null && _streakCounterObj.activeSelf && _streakAnim != null)
                {
                    _streakAnim.Rebind();
                    _streakAnim.Play("Streak Anim", 0, 0f);
                }
            }
            else
            {
                StopParticleArray(_victoryParticles);
                PlayParticleArray(_defeatParticles);
            }

            _showDelayCo = null;
        }

        private void PopulateOriginalUI(MatchSummaryStats stats, MatchRewardResult reward, StageConfig stage, bool won)
        {
            // Victory vs Defeat panel
            if (_victoryPanel != null) _victoryPanel.SetActive(won);
            if (_defeatPanel != null) _defeatPanel.SetActive(!won);

            if (_victoryTitleText != null)
            {
                // Use half-width '!' (or clean centered text) so CJK full-width '！' trailing advance never shifts title left!
                _victoryTitleText.text = (stage.stageNumber > 0 && stage.isBossStage) ? "首领击破!" : "胜利!";
                _victoryTitleText.alignment = TextAlignmentOptions.Center;
                RectTransform vrt = _victoryTitleText.GetComponent<RectTransform>();
                if (vrt != null) vrt.anchoredPosition = new Vector2(0f, vrt.anchoredPosition.y);
                StyleTitleText(_victoryTitleText,
                    new Color(1f, 0.96f, 0.62f, 1f),
                    new Color(1f, 0.54f, 0.08f, 1f),
                    new Color(0.36f, 0.13f, 0f, 1f));
            }
            if (_defeatTitleText != null)
            {
                _defeatTitleText.text = "失败";
                _defeatTitleText.alignment = TextAlignmentOptions.Center;
                RectTransform drt = _defeatTitleText.GetComponent<RectTransform>();
                if (drt != null) drt.anchoredPosition = new Vector2(0f, drt.anchoredPosition.y);
                StyleTitleText(_defeatTitleText,
                    new Color(1f, 1f, 1f, 1f),
                    new Color(0.56f, 0.66f, 0.84f, 1f),
                    new Color(0.11f, 0.17f, 0.31f, 1f));
            }

            // Player & Opponent names
            int p1SkinIdx = Mathf.Clamp(SaveManager.Data.equippedSkinIndex, 0, CharacterSkinCatalog.LocalSkins.Length - 1);
            string p1Name = CharacterSkinCatalog.LocalSkins[p1SkinIdx].chineseName;
            string p2Name = !string.IsNullOrEmpty(stage.opponentName) ? stage.opponentName : "对手";
            if (_playerLeftName != null) _playerLeftName.text = p1Name;
            if (_playerRightName != null) _playerRightName.text = p2Name;

            // Final scores
            if (_scoreLeftText != null) _scoreLeftText.text = stats.playerOneScore.ToString();
            if (_scoreRightText != null) _scoreRightText.text = stats.playerTwoScore.ToString();

            // Rewards: Coins (always shown when > 0)
            if (_priceRewardsGroup != null) _priceRewardsGroup.SetActive(reward.totalCoinsEarned > 0);
            if (_priceRewardsTitle != null) _priceRewardsTitle.text = won ? "获得金币" : "败北保底";
            if (_priceRewardsAmount != null) _priceRewardsAmount.text = $"+{reward.totalCoinsEarned}";

            // Rewards: Golden Shuttle bonus (shown when golden coins earned)
            bool hasGolden = reward.goldenShuttleCoins > 0;
            if (_gsRewardsGroup != null) _gsRewardsGroup.SetActive(hasGolden);
            if (_gsRewardsTitle != null) _gsRewardsTitle.text = "黄金球赏金";
            if (_gsRewardsAmount != null) _gsRewardsAmount.text = $"+{reward.goldenShuttleCoins}";

            // The original rewards panel has three slots. Keep skill points visible on skin unlocks too.
            bool unlockedSkin = reward.unlockedSkinIndex >= 0 && reward.unlockedSkinIndex < CharacterSkinCatalog.LocalSkins.Length;
            if (_yourTrophiesGroup != null) _yourTrophiesGroup.SetActive(unlockedSkin || reward.skillPoints > 0);
            if (_rewardIcon) _rewardIcon.sprite = unlockedSkin ? _trophyIcon : GadgetAssets.Load().Art("Icon_Skill_flat_256");
            if (_yourTrophiesTitle != null) _yourTrophiesTitle.text = unlockedSkin ? "解锁新角色" : "技能点";
            if (_yourTrophiesAmount != null)
                _yourTrophiesAmount.text = unlockedSkin ? CharacterSkinCatalog.LocalSkins[reward.unlockedSkinIndex].chineseName : $"+{reward.skillPoints}";
            if (unlockedSkin && reward.skillPoints > 0 && _priceRewardsTitle != null)
                _priceRewardsTitle.text = $"金币 · 技能点 +{reward.skillPoints}";

            // Top Coins (StreakCounter hidden for now per user preference)
            if (_topCoinsText != null) _topCoinsText.text = SaveManager.Data.coins.ToString();
            if (_streakCounterObj != null) _streakCounterObj.SetActive(false);

            // Primary CTA & Secondary Back Home buttons
            bool shouldGuideToHomeUpgrade = !SaveManager.Data.ftueUpgradeDone && SaveManager.Data.totalMatchesPlayed <= 1;
            if (_origPrimaryBtnText != null)
            {
                if (shouldGuideToHomeUpgrade)
                    _origPrimaryBtnText.text = "回主页升级变强";
                else
                    _origPrimaryBtnText.text = won
                        ? $"挑战第 {SaveManager.Data.currentStage} 关"
                        : $"再战第 {SaveManager.Data.currentStage} 关";
            }

            if (_origHomeBtnText != null)
            {
                _origHomeBtnText.text = "返回主页 / 升级属性";
            }
            if (_origHomeBtn != null)
            {
                _origHomeBtn.gameObject.SetActive(!shouldGuideToHomeUpgrade);
            }

            // Re-ensure dynamic Chinese font glyphs are populated for any newly set characters
            BattleHUDController.EnsureTMPChineseFallbackOnTree(_origInst);
            // Re-apply metallic Gold / Silver gradients after font fallback check
            if (won)
            {
                StyleTitleText(_victoryTitleText,
                    new Color(1f, 0.96f, 0.62f, 1f),
                    new Color(1f, 0.54f, 0.08f, 1f),
                    new Color(0.36f, 0.13f, 0f, 1f));
            }
            else
            {
                StyleTitleText(_defeatTitleText,
                    new Color(1f, 1f, 1f, 1f),
                    new Color(0.56f, 0.66f, 0.84f, 1f),
                    new Color(0.11f, 0.17f, 0.31f, 1f));
            }
        }

        private void ShowLegacyFallback(MatchSummaryStats stats, MatchRewardResult reward, StageConfig stage)
        {
            EnsureHomeButton();
            bool won = stats.winner == PlayerType.PlayerOne;
            BeginRewards(reward);

            if (titleText != null)
            {
                if (stage.stageNumber > 0)
                {
                    titleText.text = won
                        ? (stage.isBossStage ? $"首领击破！第 {stage.stageNumber} 关通关" : $"第 {stage.stageNumber} 关 通关！")
                        : $"第 {stage.stageNumber} 关 惜败";
                }
                else
                {
                    titleText.text = won ? "比赛胜利！" : "惜败对手";
                }
                titleText.color = won ? new Color(1f, 0.84f, 0.18f) : new Color(1f, 0.38f, 0.32f);
            }

            if (finalScoreText != null)
                finalScoreText.text = $"{stats.playerOneScore}  -  {stats.playerTwoScore}";

            if (statsSummaryText != null)
            {
                string rewardLine = "";
                if (reward.totalCoinsEarned > 0)
                {
                    string parts = $"基础 +{reward.baseCoins}";
                    if (reward.streakBonusCoins > 0) parts += $"  连胜 +{reward.streakBonusCoins}";
                    if (reward.goldenShuttleCoins > 0) parts += $"  黄金球 +{reward.goldenShuttleCoins}";
                    if (reward.coinBonus>0) parts+=$"  加成 +{reward.coinBonus}";
                    if (reward.bag!=null) parts+=$"  球包 +{reward.bag.coins}";
                    rewardLine = $"\n获得金币 +{reward.totalCoinsEarned}（{parts}）\n金币余额 {SaveManager.Data.coins}";
                    if(reward.skillPoints>0)rewardLine+="     技能点 +"+reward.skillPoints;
                }
                if (reward.unlockedSkinIndex >= 0 && reward.unlockedSkinIndex < CharacterSkinCatalog.LocalSkins.Length)
                {
                    var sk = CharacterSkinCatalog.LocalSkins[reward.unlockedSkinIndex];
                    rewardLine += $"\n解锁新角色 {sk.chineseName}！";
                }
                else if (!won)
                {
                    rewardLine += "\n回到主页可升级敏捷和力量";
                }

                if (reward.bag!=null && reward.bag.cards.Count>0)
                    rewardLine += "\n本场获得 "+reward.bag.cards.Count+" 种道具卡，已加入收藏";
                statsSummaryText.resizeTextForBestFit = true;
                statsSummaryText.resizeTextMinSize = 22;
                statsSummaryText.resizeTextMaxSize = statsSummaryText.fontSize;
                statsSummaryText.verticalOverflow = VerticalWrapMode.Truncate;
                statsSummaryText.text =
                    $"回合 {stats.totalRallies}    最长连打 {stats.longestRally} 拍    扣杀 {stats.playerSmashes}    完美 {stats.playerPerfects}" +
                    rewardLine;
            }

            if (_rematchBtnText != null)
            {
                bool shouldGuideToHomeUpgrade = !SaveManager.Data.ftueUpgradeDone && SaveManager.Data.totalMatchesPlayed <= 1;
                if (shouldGuideToHomeUpgrade)
                    _rematchBtnText.text = "回主页升级变强 →";
                else
                    _rematchBtnText.text = won
                        ? $"挑战下一关（第 {SaveManager.Data.currentStage} 关）"
                        : $"再战第 {SaveManager.Data.currentStage} 关";
            }

            if (rootGroup != null)
            {
                rootGroup.alpha = 0f;
                SimpleTween.FadeCanvasGroup(this, rootGroup, 1f, 0.25f);
            }
            if (panelRect != null)
            {
                panelRect.localScale = Vector3.one * 0.8f;
                SimpleTween.ScaleTo(this, panelRect, Vector3.one, 0.28f, EaseType.OutBack);
            }
        }

        Transform RewardParent => _usingOriginalUI && _origCanvasRoot ? _origCanvasRoot.transform : transform;

        private void BeginRewards(MatchRewardResult reward)
        {
            coinsShown = reward.totalCoinsEarned > 0;
            skillsShown = reward.skillPoints > 0;
            if (coinsShown || skillsShown || reward.bag != null) StartCoroutine(RevealRewards(reward));
        }

        private IEnumerator RevealRewards(MatchRewardResult reward)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            var audio=BattleAudioManager.Current;
            if(audio && coinsShown) audio.PlayCurrency(RewardCurrency.Coins,false);
            if(skillsShown)
            {
                yield return new WaitForSecondsRealtime(.22f);
                if(audio) audio.PlayCurrency(RewardCurrency.SkillPoints,false);
            }
            if(reward.bag==null) yield break;
            yield return new WaitForSecondsRealtime(0.6f);
            var parent = RewardParent;
            var font = statsSummaryText ? statsSummaryText.font : OriginalBattleUIRegistry.Load().chineseTtfFont;
            GadgetScreen.ShowBag(parent, font, reward.bag);
            if (_usingOriginalUI && parent is RectTransform canvas)
            {
                var bag = parent.Find("Bag_Reveal");
                float scale = Mathf.Min(canvas.rect.width / 1080f, canvas.rect.height / 1920f);
                if (bag && scale > 0f) bag.localScale = Vector3.one * scale;
            }
        }

        public void Hide()
        {
            if(BattleAudioManager.Current)
            {
                if(coinsShown) BattleAudioManager.Current.PlayCurrency(RewardCurrency.Coins,true);
                if(skillsShown) BattleAudioManager.Current.PlayCurrency(RewardCurrency.SkillPoints,true);
            }
            coinsShown=skillsShown=false;
            var overlay = RewardParent.Find("Bag_Reveal");
            if(overlay) Destroy(overlay.gameObject);
            if (_showDelayCo != null)
            {
                StopCoroutine(_showDelayCo);
                _showDelayCo = null;
            }
            StopParticleArray(_victoryParticles);
            StopParticleArray(_defeatParticles);
            if (_bgStarsParticle != null) _bgStarsParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_origCanvasRoot != null) _origCanvasRoot.SetActive(false);
            gameObject.SetActive(false);
        }

        // ==================== Helpers ====================

        private static void PlayParticleArray(ParticleSystem[] arr)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) continue;
                arr[i].gameObject.SetActive(true);
                arr[i].Clear(true);
                arr[i].Play(true);
            }
        }

        private static void StopParticleArray(ParticleSystem[] arr)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) continue;
                arr[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private static void DestroyChild(Transform root, string path)
        {
            if (root == null) return;
            Transform t = root.Find(path);
            if (t != null) Destroy(t.gameObject);
        }

        private static TMP_Text FindTMP(Transform root, string path)
        {
            if (root == null) return null;
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private static void EnableButtonRaycast(Button btn)
        {
            if (btn == null) return;
            if (btn.targetGraphic != null) btn.targetGraphic.raycastTarget = true;
            Graphic g = btn.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;
            Graphic[] children = btn.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] is Image || children[i] is TMP_Text)
                    children[i].raycastTarget = true;
            }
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
