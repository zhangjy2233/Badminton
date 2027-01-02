using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Full-size 3-tab collapsible GM modal panel for BattleScene:
    /// - Tab 1 (场地与AI): Arena switcher, all 13 AI tiers (bot_0~12), AI/Player 4-stat levels (Lv.0~25), live effective parameter readout
    /// - Tab 2 (角色皮肤): Hot-swap any of the 11 locally bundled original 3D character skins for Player (P1) or Opponent (AI)
    /// - Tab 3 (Buff道具): Equip any of the 34 official Gadgets (12 Shoes + 11 Strings + 11 Drinks) at Lv.1~13 for P1 or AI, with live combat effects
    /// </summary>
    public class BattleDebugPanel : MonoBehaviour
    {
        public MatchController matchController;
        public GameObject contentRoot;
        public Button toggleButton;
        public Button arenaNextButton;
        public Button difficultyPrevButton;
        public Button difficultyNextButton;
        public Button restartButton;
        public Text arenaLabel;
        public Text difficultyLabel;
        public Text botDetailLabel;

        private BotTier _currentTier = BotTier.Bot_3;
        private int _currentBotStatLevel = 0;
        private int _currentPlayerStatLevel = 0;
        private bool _isOpen;
        private float _timeScaleBeforeOpen;

        // Tab & target states
        private int _activeTab = 0; // 0=Battle, 1=Skins, 2=Gadgets
        private PlayerType _skinTarget = PlayerType.PlayerOne;
        private PlayerType _gadgetTarget = PlayerType.PlayerOne;

        private GameObject _modalRoot;
        private ScrollRect _scrollRect;
        private Text _toggleText;

        // Tab containers & buttons
        private Image[] _tabBtnImages;
        private GameObject[] _tabPages;

        // Tab 1 widgets
        private Image[] _arenaBtnImages;
        private Image[] _botTierBtnImages;
        private Image[] _botStatPresetImages;
        private Image[] _playerStatPresetImages;
        private Text _botStatHeaderLabel;
        private Text _playerStatHeaderLabel;
        private Text _detailInfoText;

        // Tab 2 (Skins) widgets
        private Image _skinP1TabImg;
        private Image _skinP2TabImg;
        private Text _skinStatusText;
        private Image[] _skinBtnImages;

        // Tab 3 (Gadgets) widgets
        private Image _gadgetP1TabImg;
        private Image _gadgetP2TabImg;
        private Image[] _gadgetLvPresetImages;
        private Text _gadgetSummaryText;
        private readonly Dictionary<string, Image> _gadgetBtnImages = new Dictionary<string, Image>();
        private readonly Dictionary<GadgetCategory, Image> _gadgetNoneBtnImages = new Dictionary<GadgetCategory, Image>();

        private static readonly int[] StatPresets = { 0, 5, 10, 15, 20, 25 };
        private static readonly int[] GadgetLevelPresets = { 1, 5, 9, 13 };

        private static readonly Color ColCardBg = new Color(0.08f, 0.11f, 0.18f, 0.98f);
        private static readonly Color ColSectionBg = new Color(0.12f, 0.16f, 0.25f, 1f);
        private static readonly Color ColBtnIdle = new Color(0.20f, 0.26f, 0.38f, 1f);
        private static readonly Color ColBtnActiveTab = new Color(0.18f, 0.54f, 0.90f, 1f);
        private static readonly Color ColBtnActiveArena = new Color(0.16f, 0.56f, 0.92f, 1f);
        private static readonly Color ColBtnActiveBot = new Color(0.92f, 0.62f, 0.12f, 1f);
        private static readonly Color ColBtnActiveAiStat = new Color(0.14f, 0.68f, 0.62f, 1f);
        private static readonly Color ColBtnActiveP1Stat = new Color(0.24f, 0.68f, 0.36f, 1f);
        private static readonly Color ColBtnEquipped = new Color(0.16f, 0.72f, 0.42f, 1f);

        private void Awake()
        {
            BuildLargeModalUI();
        }

        private void Start()
        {
            if (matchController != null)
            {
                _currentTier = matchController.GetBotTier();
                _currentBotStatLevel = matchController.GetBotStatLevel();
                _currentPlayerStatLevel = matchController.GetPlayerStatLevel();
            }

            SetActiveTab(0);
            SetPanelOpen(false);
            RefreshUI();
        }

        private void OnDisable()
        {
            if (_isOpen)
                SetPanelOpen(false);
        }

        private void BuildLargeModalUI()
        {
            Font font = FindBestFont();

            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt != null)
            {
                rootRt.anchorMin = Vector2.zero;
                rootRt.anchorMax = Vector2.one;
                rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.offsetMin = Vector2.zero;
                rootRt.offsetMax = Vector2.zero;
            }

            if (contentRoot != null)
                contentRoot.SetActive(false);

            // Top-right toggle button
            if (toggleButton != null)
            {
                RectTransform trt = toggleButton.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.5f, 1f);
                trt.anchorMax = new Vector2(0.5f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.anchoredPosition = new Vector2(0f, -10f);
                trt.sizeDelta = new Vector2(138f, 48f);

                Image tImg = toggleButton.GetComponent<Image>();
                if (tImg != null) tImg.color = new Color(0.13f, 0.20f, 0.34f, 0.94f);

                _toggleText = toggleButton.GetComponentInChildren<Text>();
                if (_toggleText != null)
                {
                    _toggleText.font = font;
                    _toggleText.fontSize = 30;
                    _toggleText.fontStyle = FontStyle.Normal;
                    _toggleText.color = Color.white;
                    _toggleText.text = "GM 调试";
                }

                toggleButton.onClick.RemoveAllListeners();
                toggleButton.onClick.AddListener(TogglePanel);
            }

            // Full-screen dim backdrop
            _modalRoot = new GameObject("LargeDebugModal", typeof(RectTransform), typeof(Image));
            _modalRoot.transform.SetParent(transform, false);
            StretchFull(_modalRoot.GetComponent<RectTransform>());
            _modalRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.74f);

            Button backdropBtn = _modalRoot.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(() => SetPanelOpen(false));

            if (toggleButton != null)
                toggleButton.transform.SetAsLastSibling();

            // Main modal card (92% width, 90% height)
            GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_modalRoot.transform, false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.04f, 0.05f);
            cardRt.anchorMax = new Vector2(0.96f, 0.95f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = ColCardBg;

            // Header bar (fixed top 90px)
            GameObject header = CreateFixedBar(card.transform, "Header", true, 90f, new Color(0.11f, 0.17f, 0.29f, 1f));
            Text titleTxt = CreateText(header.transform, "Title", "GM 战斗调试面板（已暂停）", font, 36, Color.white, TextAnchor.MiddleLeft);
            RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(0.76f, 1f);
            titleRt.offsetMin = new Vector2(28f, 0f);
            titleRt.offsetMax = Vector2.zero;

            Button closeBtn = CreateStyledButton(header.transform, "CloseBtn", "✕ 收起", font, 28, new Color(0.76f, 0.26f, 0.26f, 1f), out _);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-20f, 0f);
            closeRt.sizeDelta = new Vector2(160f, 60f);
            closeBtn.onClick.AddListener(() => SetPanelOpen(false));

            // Tab bar right under Header (offset -90 to -168 = 78px tall)
            GameObject tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(Image));
            tabBar.transform.SetParent(card.transform, false);
            RectTransform tabBarRt = tabBar.GetComponent<RectTransform>();
            tabBarRt.anchorMin = new Vector2(0f, 1f);
            tabBarRt.anchorMax = new Vector2(1f, 1f);
            tabBarRt.pivot = new Vector2(0.5f, 1f);
            tabBarRt.anchoredPosition = new Vector2(0f, -90f);
            tabBarRt.sizeDelta = new Vector2(0f, 78f);
            tabBar.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.21f, 1f);

            HorizontalLayoutGroup tabHlg = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabHlg.padding = new RectOffset(20, 20, 10, 10);
            tabHlg.spacing = 14f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            string[] tabTitles = { "段位GM", "场地与AI", "皮肤 (11)", "道具 (34)", "声音 (43)" };
            _tabBtnImages = new Image[tabTitles.Length];
            for (int i = 0; i < tabTitles.Length; i++)
            {
                int tabIdx = i;
                Button tb = CreateStyledButton(tabBar.transform, "Tab_" + i, tabTitles[i], font, 26, ColBtnIdle, out Image timg);
                _tabBtnImages[i] = timg;
                tb.onClick.AddListener(() => SetActiveTab(tabIdx));
            }

            // Footer bar (fixed bottom 108px)
            GameObject footer = CreateFixedBar(card.transform, "Footer", false, 108f, new Color(0.10f, 0.14f, 0.22f, 1f));
            HorizontalLayoutGroup footerLayout = footer.AddComponent<HorizontalLayoutGroup>();
            footerLayout.padding = new RectOffset(24, 24, 16, 16);
            footerLayout.spacing = 20f;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true;
            footerLayout.childForceExpandHeight = true;

            Button applyCloseBtn = CreateStyledButton(footer.transform, "ApplyCloseBtn", "确定并收起", font, 32, new Color(0.16f, 0.66f, 0.36f, 1f), out _);
            applyCloseBtn.onClick.AddListener(() => SetPanelOpen(false));

            Button restartCloseBtn = CreateStyledButton(footer.transform, "RestartCloseBtn", "重新开局并收起", font, 32, new Color(0.84f, 0.34f, 0.22f, 1f), out _);
            restartCloseBtn.onClick.AddListener(() =>
            {
                SetPanelOpen(false);
                matchController?.StartNewMatch();
            });

            // Scrollable middle body between TabBar (168px from top) and Footer (108px from bottom)
            GameObject scrollObj = new GameObject("ScrollBody", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollObj.transform.SetParent(card.transform, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(0f, 108f);
            scrollRt.offsetMax = new Vector2(0f, -168f);
            scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

            _scrollRect = scrollObj.GetComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 35f;

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scrollObj.transform, false);
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 26);
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            _scrollRect.viewport = scrollRt;
            _scrollRect.content = contentRt;

            // Create tab pages inside Content
            _tabPages = new GameObject[tabTitles.Length];
            _tabPages[0] = CreateTabPage(content.transform, "Page_RankGM");
            _tabPages[1] = CreateTabPage(content.transform, "Page_Battle");
            _tabPages[2] = CreateTabPage(content.transform, "Page_Skins");
            _tabPages[3] = CreateTabPage(content.transform, "Page_Gadgets");
            _tabPages[4] = CreateTabPage(content.transform, "Page_Audio");

            BuildRankGmTab(_tabPages[0].transform, font);
            BuildBattleTab(_tabPages[1].transform, font);
            BuildSkinsTab(_tabPages[2].transform, font);
            BuildGadgetsTab(_tabPages[3].transform, font);
            BuildAudioTab(_tabPages[4].transform, font);
        }

        private void BuildRankGmTab(Transform parent, Font font)
        {
            var secQuick = CreateSection(parent, "SectionRankQuick", "1. 货币 / 礼盒 / 存档快捷测试", font);
            var row1 = CreateHorizontalRow(secQuick.transform, "Row1", 68f, 12f);
            CreateStyledButton(row1.transform, "AddCoins", "+5000 金币", font, 24, ColBtnActiveP1Stat, out _).onClick.AddListener(() => SaveManager.AddCoins(5000));
            CreateStyledButton(row1.transform, "ZeroCoins", "金币归零", font, 24, ColBtnActiveBot, out _).onClick.AddListener(() => { SaveManager.Data.coins = 0; SaveManager.Save(); });
            CreateStyledButton(row1.transform, "AddGems", "+500 钻石", font, 24, ColBtnActiveArena, out _).onClick.AddListener(() => SaveManager.AddGems(500));

            var row2 = CreateHorizontalRow(secQuick.transform, "Row2", 68f, 12f);
            CreateStyledButton(row2.transform, "FillChests", "塞满4槽(普/稀/史)", font, 22, ColBtnActiveTab, out _).onClick.AddListener(() =>
            {
                string[] ids = { "chest_common", "chest_rare", "chest_epic", "chest_common" };
                var slots = SaveManager.Data.chestSlots;
                for (int i = 0; i < slots.Count && i < ids.Length; i++)
                {
                    slots[i].chestId = ids[i];
                    slots[i].rankId = RankProgressionService.GetCurrentRank()?.rankId ?? "R00";
                    slots[i].StateEnum = ChestSlotState.Waiting;
                    slots[i].unlockEndUnixSec = 0;
                }
                SaveManager.Save();
            });
            CreateStyledButton(row2.transform, "FinishTimer", "秒完成计时槽", font, 22, ColBtnEquipped, out _).onClick.AddListener(() =>
            {
                var slots = SaveManager.Data.chestSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i].StateEnum == ChestSlotState.Counting)
                    {
                        slots[i].unlockEndUnixSec = RankProgressionService.GetSafeNowUnixSec() - 1;
                        slots[i].StateEnum = ChestSlotState.Ready;
                    }
                }
                SaveManager.Save();
            });
            CreateStyledButton(row2.transform, "ResetSave", "重置v3新号", font, 22, new Color(0.76f, 0.24f, 0.24f, 1f), out _).onClick.AddListener(() =>
            {
                SaveManager.ResetSave();
                SetPanelOpen(false);
                matchController?.EnterHomeMenu();
            });

            var secRanks = CreateSection(parent, "SectionAllRanks", "2. 一键跳转全部 22 阶段位 (R00 ~ R21) + 切换 8 套精选 YM 场馆", font);
            var ranks = RankConfigDatabase.Data.ranks;
            if (ranks != null)
            {
                const int cols = 3;
                int rows = Mathf.CeilToInt((float)ranks.Length / cols);
                for (int r = 0; r < rows; r++)
                {
                    var rr = CreateHorizontalRow(secRanks.transform, "RankRow_" + r, 72f, 10f);
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = r * cols + c;
                        if (idx < ranks.Length)
                        {
                            var rankCfg = ranks[idx];
                            string lbl = $"{rankCfg.rankId} {rankCfg.displayName}\n{rankCfg.minTrophies}杯 · {rankCfg.arenaName}";
                            CreateStyledButton(rr.transform, "Jump_" + rankCfg.rankId, lbl, font, 20, ColBtnIdle, out _).onClick.AddListener(() =>
                            {
                                var d = SaveManager.Data;
                                d.trophies = rankCfg.minTrophies;
                                if (d.peakTrophies < d.trophies) d.peakTrophies = d.trophies;
                                SaveManager.Save();
                                matchController?.SetArena(rankCfg.arenaIndex);
                                matchController?.homeUI?.RefreshUI();
                            });
                        }
                        else
                        {
                            var spacer = new GameObject("Spacer", typeof(RectTransform));
                            spacer.transform.SetParent(rr.transform, false);
                        }
                    }
                }
            }
        }

        private void BuildBattleTab(Transform parent, Font font)
        {
            // Section 1: Arena Selector (exact original 3-per-row button style, extended for all 11 arenas)
            GameObject secArena = CreateSection(parent, "SectionArena", "1. 球场切换", font);
            int arenaCount = StageProgressionCatalog.ArenaCount;
            _arenaBtnImages = new Image[arenaCount];
            const int arenaCols = 3;
            int arenaRows = Mathf.CeilToInt((float)arenaCount / arenaCols);
            for (int r = 0; r < arenaRows; r++)
            {
                GameObject arenaRow = CreateHorizontalRow(secArena.transform, "ArenaRow_" + r, 74f, 14f);
                for (int c = 0; c < arenaCols; c++)
                {
                    int idx = r * arenaCols + c;
                    if (idx < arenaCount)
                    {
                        Button b = CreateStyledButton(arenaRow.transform, "Arena_" + idx, StageProgressionCatalog.ArenaName(idx), font, 28, ColBtnIdle, out Image img);
                        _arenaBtnImages[idx] = img;
                        b.onClick.AddListener(() =>
                        {
                            matchController?.SetArena(idx);
                            RefreshUI();
                        });
                    }
                    else
                    {
                        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
                        spacer.transform.SetParent(arenaRow.transform, false);
                    }
                }
            }

            // Section 2: All 13 AI Strategy Tiers
            GameObject secBot = CreateSection(parent, "SectionBotTier", "2. AI 策略等级（原著 13 档直选：bot_0 ~ bot_12）", font);
            _botTierBtnImages = new Image[BotTierCatalog.TierCount];
            const int cols = 4;
            int rows = Mathf.CeilToInt((float)BotTierCatalog.TierCount / cols);
            for (int r = 0; r < rows; r++)
            {
                GameObject row = CreateHorizontalRow(secBot.transform, "BotRow_" + r, 92f, 12f);
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx < BotTierCatalog.TierCount)
                    {
                        BotTier tier = (BotTier)idx;
                        BotTierProfile prof = BotTierCatalog.GetProfile(tier);
                        string label = $"{prof.botId}\n{prof.aliasNote}";
                        Button b = CreateStyledButton(row.transform, prof.botId, label, font, 25, ColBtnIdle, out Image img);
                        _botTierBtnImages[idx] = img;
                        b.onClick.AddListener(() =>
                        {
                            _currentTier = tier;
                            matchController?.SetBotTier(tier);
                            RefreshUI();
                        });
                    }
                    else
                    {
                        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
                        spacer.transform.SetParent(row.transform, false);
                    }
                }
            }

            // Section 3: AI 4-Stat Level
            GameObject secAiStat = CreateSection(parent, "SectionAiStat", "3. AI 能力数值（全属性 Lv.0 ~ Lv.25）", font, out _botStatHeaderLabel);
            GameObject aiPresetRow = CreateHorizontalRow(secAiStat.transform, "AiPresetRow", 74f, 12f);
            _botStatPresetImages = new Image[StatPresets.Length];
            for (int i = 0; i < StatPresets.Length; i++)
            {
                int lv = StatPresets[i];
                Button b = CreateStyledButton(aiPresetRow.transform, "AiLv_" + lv, "Lv." + lv, font, 28, ColBtnIdle, out Image img);
                _botStatPresetImages[i] = img;
                b.onClick.AddListener(() =>
                {
                    _currentBotStatLevel = lv;
                    matchController?.SetBotStatLevel(lv);
                    RefreshUI();
                });
            }

            GameObject aiStepRow = CreateHorizontalRow(secAiStat.transform, "AiStepRow", 66f, 14f);
            Button aiMinus = CreateStyledButton(aiStepRow.transform, "AiMinus1", "AI 属性 -1", font, 28, new Color(0.26f, 0.36f, 0.48f, 1f), out _);
            aiMinus.onClick.AddListener(() =>
            {
                _currentBotStatLevel = Mathf.Clamp(_currentBotStatLevel - 1, 0, PlayerStatsProfile.MaxUpgradableLevel);
                matchController?.SetBotStatLevel(_currentBotStatLevel);
                RefreshUI();
            });
            Button aiPlus = CreateStyledButton(aiStepRow.transform, "AiPlus1", "AI 属性 +1", font, 28, new Color(0.26f, 0.36f, 0.48f, 1f), out _);
            aiPlus.onClick.AddListener(() =>
            {
                _currentBotStatLevel = Mathf.Clamp(_currentBotStatLevel + 1, 0, PlayerStatsProfile.MaxUpgradableLevel);
                matchController?.SetBotStatLevel(_currentBotStatLevel);
                RefreshUI();
            });

            // Section 4: Player 4-Stat Level
            GameObject secP1Stat = CreateSection(parent, "SectionP1Stat", "4. 玩家自身能力数值（全属性 Lv.0 ~ Lv.25）", font, out _playerStatHeaderLabel);
            GameObject p1PresetRow = CreateHorizontalRow(secP1Stat.transform, "P1PresetRow", 74f, 12f);
            _playerStatPresetImages = new Image[StatPresets.Length];
            for (int i = 0; i < StatPresets.Length; i++)
            {
                int lv = StatPresets[i];
                Button b = CreateStyledButton(p1PresetRow.transform, "P1Lv_" + lv, "Lv." + lv, font, 28, ColBtnIdle, out Image img);
                _playerStatPresetImages[i] = img;
                b.onClick.AddListener(() =>
                {
                    _currentPlayerStatLevel = lv;
                    matchController?.SetPlayerStatLevel(lv);
                    RefreshUI();
                });
            }

            // Section 5: Live Detailed Parameter Readout
            GameObject secDetail = CreateSection(parent, "SectionDetail", "5. 当前对手与 Buff 生效参数（实时）", font);
            _detailInfoText = CreateInfoBox(secDetail.transform, "DetailBox", font, 25, 390f);

            // Section 6: P0 Progression & Save GM Tools
            GameObject secSave = CreateSection(parent, "SectionSaveGM", "6. 抖音闯关存档快捷工具（GM）", font);
            GameObject saveRow = CreateHorizontalRow(secSave.transform, "SaveGmRow", 70f, 12f);
            Button addCoinsBtn = CreateStyledButton(saveRow.transform, "AddCoinsBtn", "+1000 金币", font, 24, new Color(0.82f, 0.56f, 0.14f, 1f), out _);
            addCoinsBtn.onClick.AddListener(() => { SaveManager.AddCoins(1000); RefreshUI(); });

            Button nextStageBtn = CreateStyledButton(saveRow.transform, "NextStageBtn", "跳下一关", font, 24, new Color(0.18f, 0.54f, 0.86f, 1f), out _);
            nextStageBtn.onClick.AddListener(() =>
            {
                SaveManager.Data.currentStage++;
                SaveManager.Save();
                SetPanelOpen(false);
                matchController?.StartStageMatch(SaveManager.Data.currentStage);
            });

            Button bossStageBtn = CreateStyledButton(saveRow.transform, "BossStageBtn", "直跳BOSS关", font, 24, new Color(0.76f, 0.24f, 0.20f, 1f), out _);
            bossStageBtn.onClick.AddListener(() =>
            {
                int cur = SaveManager.Data.currentStage;
                int nextBoss = ((cur - 1) / 5 + 1) * 5;
                if (cur == nextBoss) nextBoss += 5;
                SaveManager.Data.currentStage = nextBoss;
                SaveManager.Save();
                SetPanelOpen(false);
                matchController?.StartStageMatch(nextBoss);
            });

            Button resetSaveBtn = CreateStyledButton(saveRow.transform, "ResetSaveBtn", "重置存档", font, 24, new Color(0.38f, 0.24f, 0.46f, 1f), out _);
            resetSaveBtn.onClick.AddListener(() =>
            {
                SaveManager.ResetSave();
                SetPanelOpen(false);
                // Start Stage 1 immediately so testers can verify fresh-player FTUE flow right away
                matchController?.StartStageMatch(1);
            });
        }

        private void BuildSkinsTab(Transform parent, Font font)
        {
            // Target selector (Player vs AI)
            GameObject secTarget = CreateSection(parent, "SectionSkinTarget", "1. 选择要换装的一方", font);
            GameObject tgtRow = CreateHorizontalRow(secTarget.transform, "TargetRow", 74f, 16f);
            Button btnP1 = CreateStyledButton(tgtRow.transform, "SkinTargetP1", "我方角色 (P1)", font, 30, ColBtnIdle, out _skinP1TabImg);
            btnP1.onClick.AddListener(() => { _skinTarget = PlayerType.PlayerOne; RefreshUI(); });
            Button btnP2 = CreateStyledButton(tgtRow.transform, "SkinTargetP2", "对手角色 (AI)", font, 30, ColBtnIdle, out _skinP2TabImg);
            btnP2.onClick.AddListener(() => { _skinTarget = PlayerType.PlayerTwo; RefreshUI(); });

            // Current status info box
            _skinStatusText = CreateInfoBox(secTarget.transform, "SkinStatusBox", font, 24, 118f);

            // Skin grid (11 local original 3D skins)
            GameObject secGrid = CreateSection(parent, "SectionSkinGrid", "2. 原著全部本地 3D 角色皮肤（共 11 套，即点即换）", font);
            var skins = CharacterSkinCatalog.LocalSkins;
            _skinBtnImages = new Image[skins.Length];
            const int cols = 3;
            int rows = Mathf.CeilToInt((float)skins.Length / cols);
            for (int r = 0; r < rows; r++)
            {
                GameObject row = CreateHorizontalRow(secGrid.transform, "SkinRow_" + r, 110f, 12f);
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx < skins.Length)
                    {
                        var meta = skins[idx];
                        string lbl = $"{meta.chineseName}\n{meta.displayName}\n[{meta.sourceTag}]";
                        Button b = CreateStyledButton(row.transform, meta.id, lbl, font, 23, ColBtnIdle, out Image img);
                        _skinBtnImages[idx] = img;
                        b.onClick.AddListener(() =>
                        {
                            matchController?.SetPlayerSkin(_skinTarget, idx);
                            RefreshUI();
                        });
                    }
                    else
                    {
                        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
                        spacer.transform.SetParent(row.transform, false);
                    }
                }
            }
        }

        private void BuildGadgetsTab(Transform parent, Font font)
        {
            // Target & Level controls
            GameObject secCtrl = CreateSection(parent, "SectionGadgetCtrl", "1. 道具配置对象与强化等级（球鞋 / 拍线 / 饮料 3 槽位）", font);
            GameObject tgtRow = CreateHorizontalRow(secCtrl.transform, "GadgetTargetRow", 70f, 14f);
            Button btnP1 = CreateStyledButton(tgtRow.transform, "GadgetTargetP1", "我方道具 (P1)", font, 28, ColBtnIdle, out _gadgetP1TabImg);
            btnP1.onClick.AddListener(() => { _gadgetTarget = PlayerType.PlayerOne; RefreshUI(); });
            Button btnP2 = CreateStyledButton(tgtRow.transform, "GadgetTargetP2", "对手道具 (AI)", font, 28, ColBtnIdle, out _gadgetP2TabImg);
            btnP2.onClick.AddListener(() => { _gadgetTarget = PlayerType.PlayerTwo; RefreshUI(); });
            Button btnClear = CreateStyledButton(tgtRow.transform, "GadgetClearBtn", "清空全部", font, 28, new Color(0.68f, 0.24f, 0.24f, 1f), out _);
            btnClear.onClick.AddListener(() =>
            {
                matchController?.ClearGadgets(_gadgetTarget);
                RefreshUI();
            });

            GameObject lvRow = CreateHorizontalRow(secCtrl.transform, "GadgetLvRow", 66f, 12f);
            _gadgetLvPresetImages = new Image[GadgetLevelPresets.Length];
            for (int i = 0; i < GadgetLevelPresets.Length; i++)
            {
                int lv = GadgetLevelPresets[i];
                string lbl = lv == 13 ? "Lv.13 (满级)" : $"Lv.{lv}";
                Button b = CreateStyledButton(lvRow.transform, "GadgetLv_" + lv, lbl, font, 26, ColBtnIdle, out Image img);
                _gadgetLvPresetImages[i] = img;
                b.onClick.AddListener(() =>
                {
                    matchController?.SetGadgetLevel(_gadgetTarget, lv);
                    RefreshUI();
                });
            }

            // Live equipped summary & exact numeric breakdown
            _gadgetSummaryText = CreateInfoBox(secCtrl.transform, "GadgetSummaryBox", font, 23, 250f);

            // Category grids: Shoes (12), Strings (11), Drinks (11)
            BuildGadgetCategorySection(parent, font, GadgetCategory.Shoes, "2. 球鞋 Shoes（12 件，侧重敏捷/耐力/移速）");
            BuildGadgetCategorySection(parent, font, GadgetCategory.Strings, "3. 拍线 Strings（11 件，侧重力量/技术/干扰）");
            BuildGadgetCategorySection(parent, font, GadgetCategory.Drinks, "4. 饮料 Drinks（11 件，开局爆发/机制/削弱）");
        }

        private void BuildGadgetCategorySection(Transform parent, Font font, GadgetCategory category, string title)
        {
            GameObject sec = CreateSection(parent, "Section_" + category, title, font);
            var list = GadgetCatalog.GetByCategory(category);
            int totalButtons = list.Count + 1; // +1 for "不装备"
            const int cols = 3;
            int rows = Mathf.CeilToInt((float)totalButtons / cols);

            for (int r = 0; r < rows; r++)
            {
                GameObject row = CreateHorizontalRow(sec.transform, $"Row_{category}_{r}", 104f, 10f);
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx == 0)
                    {
                        Button noneBtn = CreateStyledButton(row.transform, "None_" + category, "不装备\n(卸下此槽位)", font, 23, ColBtnIdle, out Image img);
                        _gadgetNoneBtnImages[category] = img;
                        noneBtn.onClick.AddListener(() =>
                        {
                            matchController?.SetGadgetSlot(_gadgetTarget, category, "");
                            RefreshUI();
                        });
                    }
                    else if (idx - 1 < list.Count)
                    {
                        GadgetDefinition def = list[idx - 1];
                        string rarTag = CharacterSkinCatalog.GetRarityLabel(def.rarity);
                        string lbl = $"{def.chineseName}\n[{rarTag}] {def.shortEffectZh}";
                        Button b = CreateStyledButton(row.transform, def.id, lbl, font, 22, ColBtnIdle, out Image img);
                        _gadgetBtnImages[def.id] = img;
                        string capturedId = def.id;
                        b.onClick.AddListener(() =>
                        {
                            matchController?.SetGadgetSlot(_gadgetTarget, category, capturedId);
                            RefreshUI();
                        });
                    }
                    else
                    {
                        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
                        spacer.transform.SetParent(row.transform, false);
                    }
                }
            }
        }

        private Text previewLabel;
        private void StopAudioPreview()
        {
            if(matchController && matchController.audioManager) matchController.audioManager.StopPreview();
            if(previewLabel)previewLabel.text="试听会暂时静音其他声音。离开此页自动停止。";
        }

        private void BuildAudioTab(Transform parent,Font font)
        {
            var control=CreateSection(parent,"AudioControl","原包声音试听",font,out previewLabel);
            var controls=CreateHorizontalRow(control.transform,"Controls",68,12);
            CreateStyledButton(controls.transform,"StopAudioPreview","停止试听",font,26,ColBtnActiveP1Stat,out _)
                .onClick.AddListener(StopAudioPreview);
            void Section(string title,(GameSound cue,string label)[] items)
            {
                var section=CreateSection(parent,"AudioGroup",title,font);
                GameObject row=null;
                for(int i=0;i<items.Length;i++)
                {
                    if(i%3==0)row=CreateHorizontalRow(section.transform,"Clips",75f,12f);
                    var item=items[i];
                    var b=CreateStyledButton(row.transform,"Preview"+item.cue,item.label,font,26,ColBtnIdle,out _);
                    b.onClick.AddListener(()=>
                    {
                        var audio=matchController.audioManager;
                        if(!audio)return;
                        bool ok=audio.Preview(item.cue);
                        previewLabel.text=ok ? item.label+"   "+audio.bank[item.cue].length.ToString("0.00")+" 秒" :
                            "请先在主页开启对应的音乐或音效";
                    });
                }
            }
            Section("击球与落地",new[]{
                (GameSound.Hit1,"击球 1"),
                (GameSound.Hit3,"击球 3"),
                (GameSound.Smash,"扣杀"),
                (GameSound.NearDrop2,"近吊 2"),
                (GameSound.NearDrop3,"近吊 3"),
                (GameSound.FarDrop,"远吊"),
                (GameSound.Miss04,"挥空 04"),
                (GameSound.Miss07,"挥空 07"),
                (GameSound.BallDrop,"落地"),
            });
            Section("赛况与操作",new[]{
                (GameSound.IntroBanner,"开场"),
                (GameSound.ScoreBanner,"得分"),
                (GameSound.MatchPointBanner,"赛点"),
                (GameSound.Victory,"胜利"),
                (GameSound.Defeat,"失败"),
                (GameSound.GadgetActivation,"道具触发"),
                (GameSound.GadgetUpgrade,"道具升级"),
                (GameSound.StatsUpgrade,"属性升级"),
                (GameSound.Click,"按钮"),
            });
            Section("背景音乐与环境声",new[]{
                (GameSound.MainThemeLoop,"主页主题"),
                (GameSound.AlternateThemeLoop,"属性与商店"),
                (GameSound.Court,"球场环境"),
                (GameSound.SmashGameAmbiance,"备用环境"),
            });
            Section("球包与卡片",new[]{
                (GameSound.Bag_Appear,"球包出现"),
                (GameSound.Bag_Disappear,"球包汇总"),
                (GameSound.Bag_BonusLoop,"额外奖励"),
                (GameSound.Bag_ItemLvl1,"普通卡"),
                (GameSound.Bag_ItemLvl2,"球包槽"),
                (GameSound.Bag_ItemLvl3,"稀有卡"),
                (GameSound.Bag_ItemLvl4,"史诗卡"),
                (GameSound.Bag_ItemLvl5,"传奇卡"),
            });
            Section("奖励与收取",new[]{
                (GameSound.Coins_Appear,"金币出现"),
                (GameSound.Coins_Collect,"金币收取"),
                (GameSound.SkilPoint_Appear,"技能点出现"),
                (GameSound.SkilPoint_Collect,"技能点收取"),
                (GameSound.Gems_Appear,"钻石出现"),
                (GameSound.Gems_Collect,"钻石收取"),
                (GameSound.Ticket_Appear,"跳过券出现"),
                (GameSound.Ticket_Collect,"跳过券收取"),
                (GameSound.AchievementPoint_Appear,"成就点出现"),
                (GameSound.AchievementPoint_Collect,"成就点收取"),
                (GameSound.Trophies_Appear,"奖杯星出现"),
                (GameSound.Trophies_Collect,"奖杯星收取"),
                (GameSound.Badge_Collect,"徽章"),
            });
        }

        private void SetActiveTab(int tabIndex)
        {
            if(tabIndex!=3)StopAudioPreview();
            _activeTab = Mathf.Clamp(tabIndex,0,_tabPages.Length-1);
            if (_tabPages != null)
            {
                for (int i = 0; i < _tabPages.Length; i++)
                {
                    if (_tabPages[i] != null) _tabPages[i].SetActive(i == _activeTab);
                }
            }
            if (_tabBtnImages != null)
            {
                for (int i = 0; i < _tabBtnImages.Length; i++)
                {
                    if (_tabBtnImages[i] != null)
                        _tabBtnImages[i].color = (i == _activeTab) ? ColBtnActiveTab : ColBtnIdle;
                }
            }
            if (_scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                if (_scrollRect.content != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_scrollRect.content);
                _scrollRect.verticalNormalizedPosition = 1f;
            }

            RefreshUI();
        }

        private void TogglePanel()
        {
            SetPanelOpen(!_isOpen);
        }

        private void SetPanelOpen(bool open)
        {
            // The tutorial pauses only the shuttle. Never pause the serve clock
            // just because Start() runs after the first tutorial dialog opens.
            if(!open)StopAudioPreview();
            if (open != _isOpen)
            {
                if (open) _timeScaleBeforeOpen = Time.timeScale;
                Time.timeScale = open ? 0f : _timeScaleBeforeOpen;
                _isOpen = open;
            }
            if (_modalRoot != null)
                _modalRoot.SetActive(open);

            if (_toggleText != null)
                _toggleText.text = open ? "收起" : "GM 调试";

            if (open)
                RefreshUI();
        }

        private void RefreshUI()
        {
            if (matchController != null)
            {
                _currentTier = matchController.GetBotTier();
                _currentBotStatLevel = matchController.GetBotStatLevel();
                _currentPlayerStatLevel = matchController.GetPlayerStatLevel();
            }

            RefreshBattleTab();
            RefreshSkinsTab();
            RefreshGadgetsTab();
        }

        private void RefreshBattleTab()
        {
            int curArena = matchController != null ? matchController.CurrentArenaIndex : 0;
            if (_arenaBtnImages != null)
            {
                for (int i = 0; i < _arenaBtnImages.Length; i++)
                    if (_arenaBtnImages[i] != null)
                        _arenaBtnImages[i].color = (i == curArena) ? ColBtnActiveArena : ColBtnIdle;
            }

            if (_botTierBtnImages != null)
            {
                for (int i = 0; i < _botTierBtnImages.Length; i++)
                    if (_botTierBtnImages[i] != null)
                        _botTierBtnImages[i].color = (i == (int)_currentTier) ? ColBtnActiveBot : ColBtnIdle;
            }

            if (_botStatPresetImages != null)
            {
                for (int i = 0; i < StatPresets.Length; i++)
                    if (_botStatPresetImages[i] != null)
                        _botStatPresetImages[i].color = (StatPresets[i] == _currentBotStatLevel) ? ColBtnActiveAiStat : ColBtnIdle;
            }

            if (_playerStatPresetImages != null)
            {
                for (int i = 0; i < StatPresets.Length; i++)
                    if (_playerStatPresetImages[i] != null)
                        _playerStatPresetImages[i].color = (StatPresets[i] == _currentPlayerStatLevel) ? ColBtnActiveP1Stat : ColBtnIdle;
            }

            PlayerStatsProfile p1Eff = matchController != null && matchController.playerOne != null
                ? matchController.playerOne.EffectiveStats
                : PlayerStatsProfile.CreateUniform(_currentPlayerStatLevel);
            PlayerStatsProfile p2Eff = matchController != null && matchController.playerTwo != null
                ? matchController.playerTwo.EffectiveStats
                : PlayerStatsProfile.CreateUniform(_currentBotStatLevel);

            BotTierProfile prof = BotTierCatalog.GetProfile(_currentTier);
            float baseMove = prof.useOnBoardProperties ? prof.baseMovingSpeed : 3.5f;
            float aiMove = matchController != null && matchController.playerTwo != null
                ? matchController.playerTwo.EffectiveMovingSpeed
                : baseMove + p2Eff.AgilitySpeed;
            float p1Move = matchController != null && matchController.playerOne != null
                ? matchController.playerOne.EffectiveMovingSpeed
                : 3.5f + p1Eff.AgilitySpeed;

            if (_botStatHeaderLabel != null)
                _botStatHeaderLabel.text = $"3. AI 能力数值：基础 Lv.{_currentBotStatLevel} → 实战 敏{p2Eff.agilityLevel}/耐{p2Eff.enduranceLevel}/力{p2Eff.powerLevel}/技{p2Eff.techniqueLevel}";

            if (_playerStatHeaderLabel != null)
                _playerStatHeaderLabel.text = $"4. 玩家能力数值：基础 Lv.{_currentPlayerStatLevel} → 实战 敏{p1Eff.agilityLevel}/耐{p1Eff.enduranceLevel}/力{p1Eff.powerLevel}/技{p1Eff.techniqueLevel} ({p1Move:F2}m/s)";

            if (_detailInfoText != null)
            {
                string smashCap = prof.attackHeightMax <= 2.05f
                    ? $"{prof.attackHeightMax:F1}m（禁止扣杀）"
                    : $"{prof.attackHeightMax:F1}m（可扣杀）";
                string p1BuffStr = matchController != null ? matchController.Gadgets.GetModifiers(PlayerType.PlayerOne).activeStatusSummary : "无";
                string p2BuffStr = matchController != null ? matchController.Gadgets.GetModifiers(PlayerType.PlayerTwo).activeStatusSummary : "无";

                _detailInfoText.text =
                    $"策略档位: {prof.botId}（{prof.aliasNote}）   隐藏评分 R: {prof.botRating}\n" +
                    $"击球高度上限: {smashCap}   球路抬高: +{prof.angleModifier:F0}°\n" +
                    $"击球力度范围: {prof.shootStrengthMin * 100f:F0}% ~ {prof.shootStrengthMax * 100f:F0}%   发球延迟: {prof.serveDelayMin:F1}~{prof.serveDelayMax:F1}s\n" +
                    $"AI 实际移速: {aiMove:F2} m/s   玩家实际移速: {p1Move:F2} m/s\n" +
                    $"早打失误: {prof.missEarlyMaxProba * 100f:F0}%   迟打失误: {prof.missLateMaxProba * 100f:F0}%   接超杀: {prof.chanceToReturnSuperSmash * 100f:F0}%\n" +
                    $"回中概率: {prof.replaceAtCenterProbability * 100f:F0}%   智能变向: {(prof.intelligentDirection ? "开启" : "关闭")}   智能挑吊: {(prof.intelligentShootAngle ? "开启" : "关闭")}\n" +
                    $"我方道具状态: {p1BuffStr}\n" +
                    $"对手道具状态: {p2BuffStr}";
            }
        }

        private void RefreshSkinsTab()
        {
            if (_skinP1TabImg != null)
                _skinP1TabImg.color = _skinTarget == PlayerType.PlayerOne ? ColBtnActiveP1Stat : ColBtnIdle;
            if (_skinP2TabImg != null)
                _skinP2TabImg.color = _skinTarget == PlayerType.PlayerTwo ? ColBtnActiveBot : ColBtnIdle;

            int p1Idx = matchController != null ? matchController.GetPlayerSkinIndex(PlayerType.PlayerOne) : 0;
            int p2Idx = matchController != null ? matchController.GetPlayerSkinIndex(PlayerType.PlayerTwo) : 1;
            int curIdx = _skinTarget == PlayerType.PlayerOne ? p1Idx : p2Idx;

            var skins = CharacterSkinCatalog.LocalSkins;
            if (_skinBtnImages != null)
            {
                for (int i = 0; i < _skinBtnImages.Length; i++)
                {
                    if (_skinBtnImages[i] == null) continue;
                    if (i == curIdx)
                        _skinBtnImages[i].color = ColBtnEquipped;
                    else
                        _skinBtnImages[i].color = Color.Lerp(ColBtnIdle, CharacterSkinCatalog.GetRarityColor(skins[i].rarity), 0.35f);
                }
            }

            if (_skinStatusText != null)
            {
                string p1Name = (p1Idx >= 0 && p1Idx < skins.Length) ? $"{skins[p1Idx].chineseName} ({skins[p1Idx].displayName})" : "未知";
                string p2Name = (p2Idx >= 0 && p2Idx < skins.Length) ? $"{skins[p2Idx].chineseName} ({skins[p2Idx].displayName})" : "未知";
                _skinStatusText.text =
                    $"我方当前皮肤: {p1Name}     对手当前皮肤: {p2Name}\n" +
                    $"说明: 原著皮肤仅改变外观与语音，不加属性；APK 本地共含这 11 套完整 3D 模型，其余 23 套在原版走远端下载。";
            }
        }

        private void RefreshGadgetsTab()
        {
            if (_gadgetP1TabImg != null)
                _gadgetP1TabImg.color = _gadgetTarget == PlayerType.PlayerOne ? ColBtnActiveP1Stat : ColBtnIdle;
            if (_gadgetP2TabImg != null)
                _gadgetP2TabImg.color = _gadgetTarget == PlayerType.PlayerTwo ? ColBtnActiveBot : ColBtnIdle;

            GadgetLoadout loadout = matchController != null ? matchController.Gadgets.GetLoadout(_gadgetTarget) : GadgetLoadout.Empty;
            ComputedGadgetModifiers mods = matchController != null ? matchController.Gadgets.GetModifiers(_gadgetTarget) : default;

            if (_gadgetLvPresetImages != null)
            {
                for (int i = 0; i < GadgetLevelPresets.Length; i++)
                    if (_gadgetLvPresetImages[i] != null)
                        _gadgetLvPresetImages[i].color = (GadgetLevelPresets[i] == loadout.level) ? ColBtnActiveAiStat : ColBtnIdle;
            }

            // Highlight None buttons & equipped Gadget buttons
            foreach (var kv in _gadgetNoneBtnImages)
            {
                bool isEmpty = string.IsNullOrEmpty(loadout.GetSlot(kv.Key));
                if (kv.Value != null)
                    kv.Value.color = isEmpty ? new Color(0.32f, 0.44f, 0.60f, 1f) : ColBtnIdle;
            }

            foreach (var kv in _gadgetBtnImages)
            {
                GadgetDefinition def = GadgetCatalog.Get(kv.Key);
                if (def == null || kv.Value == null) continue;
                bool equipped = loadout.GetSlot(def.category) == def.id;
                kv.Value.color = equipped
                    ? ColBtnEquipped
                    : Color.Lerp(ColBtnIdle, CharacterSkinCatalog.GetRarityColor(def.rarity), 0.30f);
            }

            if (_gadgetSummaryText != null)
            {
                string targetLabel = _gadgetTarget == PlayerType.PlayerOne ? "我方 (P1)" : "对手 (AI)";
                GadgetDefinition shoes = GadgetCatalog.Get(loadout.shoesId);
                GadgetDefinition strings = GadgetCatalog.Get(loadout.stringsId);
                GadgetDefinition drink = GadgetCatalog.Get(loadout.drinkId);

                _gadgetSummaryText.text =
                    $"【{targetLabel} 当前装备 · 道具等级 Lv.{loadout.level}】\n" +
                    $"球鞋: {GadgetCatalog.FormatDescription(shoes, loadout.LevelFor(shoes?.id))}\n" +
                    $"拍线: {GadgetCatalog.FormatDescription(strings, loadout.LevelFor(strings?.id))}\n" +
                    $"饮料: {GadgetCatalog.FormatDescription(drink, loadout.LevelFor(drink?.id))}\n" +
                    $"实时属性变化: 敏捷 {FormatSigned(mods.agilityLevelDelta)} | 耐力 {FormatSigned(mods.enduranceLevelDelta)} | 力量 {FormatSigned(mods.powerLevelDelta)} | 技术 {FormatSigned(mods.techniqueLevelDelta)}   ({mods.activeStatusSummary})";
            }
        }

        private static string FormatSigned(float v)
        {
            if (Mathf.Abs(v) < 0.01f) return "+0";
            return v > 0f ? $"+{v:F1}" : $"{v:F1}";
        }

        // ==================== UI Builders ====================

        private static GameObject CreateTabPage(Transform parent, string name)
        {
            GameObject page = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            page.transform.SetParent(parent, false);
            VerticalLayoutGroup vlg = page.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return page;
        }

        private static GameObject CreateFixedBar(Transform parent, string name, bool isTop, float height, Color bgColor)
        {
            GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = isTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            bar.GetComponent<Image>().color = bgColor;
            return bar;
        }

        private static GameObject CreateSection(Transform parent, string name, string title, Font font)
        {
            return CreateSection(parent, name, title, font, out _);
        }

        private static GameObject CreateSection(Transform parent, string name, string title, Font font, out Text headerLabel)
        {
            GameObject sec = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            sec.transform.SetParent(parent, false);
            sec.GetComponent<Image>().color = ColSectionBg;

            VerticalLayoutGroup vlg = sec.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 16);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            headerLabel = CreateText(sec.transform, "Header", title, font, 28, new Color(0.95f, 0.86f, 0.42f, 1f), TextAnchor.MiddleLeft);
            headerLabel.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement hle = headerLabel.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = 46f;
            hle.preferredHeight = 52f;
            return sec;
        }

        private static Text CreateInfoBox(Transform parent, string name, Font font, int fontSize, float preferredHeight)
        {
            GameObject box = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            box.transform.SetParent(parent, false);
            box.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.96f);
            VerticalLayoutGroup vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text txt = CreateText(box.transform, "InfoText", "", font, fontSize, new Color(0.92f, 0.96f, 1f, 1f), TextAnchor.UpperLeft);
            txt.lineSpacing = 1.24f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement le = txt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;
            return txt;
        }

        private static GameObject CreateHorizontalRow(Transform parent, string name, float height, float spacing)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            LayoutElement le = row.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return row;
        }

        private static Button CreateStyledButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, out Image img)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;

            Text txt = CreateText(go.transform, "Label", label, font, fontSize, Color.white, TextAnchor.MiddleCenter);
            txt.lineSpacing = 1.12f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform trt = txt.GetComponent<RectTransform>();
            StretchFull(trt);
            trt.offsetMin = new Vector2(6f, 4f);
            trt.offsetMax = new Vector2(-6f, -4f);

            return btn;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.color = color;
            txt.alignment = alignment;
            txt.text = content;
            txt.raycastTarget = false;
            return txt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Font FindBestFont()
        {
            if (arenaLabel != null && arenaLabel.font != null) return arenaLabel.font;
            if (difficultyLabel != null && difficultyLabel.font != null) return difficultyLabel.font;
            if (botDetailLabel != null && botDetailLabel.font != null) return botDetailLabel.font;
            if (toggleButton != null)
            {
                Text t = toggleButton.GetComponentInChildren<Text>();
                if (t != null && t.font != null) return t.font;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
