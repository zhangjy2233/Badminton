using System;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Phase 1 Main Home UI Controller (hides legacy HomeTabBar bottom tab bar):
    /// - Top bar: Coins (+) &amp; Gems (+) -> Shop, top-right Music/SFX toggles
    /// - Trophy progress bar + Right "Next Unlock Reward" icon (4-type deterministic mapping, MAX at 110,000)
    /// - Current rank card (IconLeague_1~8) + Win streak pill (>= 3 wins)
    /// - Symmetrical side entries: Left "角色" (with actionable red-dot count) / Center live 3D hero / Right "商城" ("传说盒" badge)
    /// - Hero nameplate under 3D model ("{角色名} Lv.{lv} · 战力 {power}" + "可升级" tag) -> Character screen
    /// - Bottom 4-slot timed chests (Empty / Waiting / Counting / Ready; Epic-only gem instant open) + Play Match CTA
    /// - Orchestrates TrophyRoad, Phase1Character, Phase1Shop, ChestModals, PromotionAndCompare &amp; SearchingMatch
    /// </summary>
    public class HomeUIController : MonoBehaviour
    {
        public event Action OnPlayStageClicked;
        public event Action<int> OnSkinEquipped;
        public event Action OnStatsUpgraded;

        public TrophyRoadUIController TrophyRoad { get; private set; }
        public Phase1CharacterUIController CharacterUI { get; private set; }
        public Phase1ShopUIController ShopUI { get; private set; }
        public ChestModalsUIController ChestModals { get; private set; }
        public PromotionAndCompareUIController PromoAndCompare { get; private set; }
        public SearchingMatchUIController SearchingMatchUI { get; private set; }

        private MatchController _match;
        private Font _font;
        private OriginalBattleUIRegistry _reg;

        // Top currencies & audio
        private Text _coinsTxt;
        private Text _gemsTxt;
        private Text _musicToggleTxt;
        private Image _musicToggleBg;
        private Text _sfxToggleTxt;
        private Image _sfxToggleBg;

        // Trophy progress bar & right next reward
        private Image _trophyFillImg;
        private Text _trophyProgressTxt;
        private Transform _nextRewardIconHolder;
        private Image _nextRewardBg;
        private Text _nextRewardQtyTxt;

        // Current rank & win streak
        private Transform _rankBadgeSlot;
        private Text _rankNameTxt;
        private GameObject _streakPill;
        private Text _streakTxt;

        // Side entries & hero nameplate
        private GameObject _charRedDotObj;
        private Text _charRedDotTxt;
        private Text _heroNameplateTxt;
        private GameObject _heroUpgradableBadge;

        // 4 Chest slots
        private readonly Button[] _slotBtns = new Button[4];
        private readonly Image[] _slotBgs = new Image[4];
        private readonly Outline[] _slotOutlines = new Outline[4];
        private readonly Transform[] _slotIconHolders = new Transform[4];
        private readonly Text[] _slotTopTxts = new Text[4];
        private readonly Text[] _slotBotTxts = new Text[4];
        private readonly string[] _slotCachedVisualKey = new string[4];

        // Main Play CTA
        private Button _playBtn;
        private Text _playMainTxt;
        private Text _playSubTxt;

        // Lightweight toast
        private GameObject _toastObj;
        private Text _toastTxt;
        private float _toastTimer;

        private float _timerRefreshAccum;
        private bool _pendingAbandonNotice;
        private string _abandonNoticeText;

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();

            BuildUI();
            BuildSubControllers();

            SaveManager.OnSaveChanged += RefreshUI;
            RefreshUI();
        }

        private void OnDestroy()
        {
            SaveManager.OnSaveChanged -= RefreshUI;
        }

        private void BuildSubControllers()
        {
            Transform parent = transform.parent != null ? transform.parent : transform;

            TrophyRoad = CreateSub<TrophyRoadUIController>(parent, "TrophyRoadController");
            TrophyRoad.Initialize(_font);
            TrophyRoad.OnClosed += () => { if (_match != null && _match.IsInHomeMenu) Show(); };
            TrophyRoad.OnOpenChestPreview += chestId => ChestModals?.ShowChestPreviewOnly(chestId);

            CharacterUI = CreateSub<Phase1CharacterUIController>(parent, "Phase1CharacterController");
            CharacterUI.Initialize(_match, _font);
            CharacterUI.OnClosed += () =>
            {
                if (_match != null)
                {
                    // Confirmed rule: returning from Character page always lands cleanly on Home
                    // and replays any remaining queued promotion popups!
                    if (!_match.IsInHomeMenu) _match.EnterHomeMenu();
                    else
                    {
                        Show();
                        ProcessPendingHomePopups();
                    }
                }
            };
            CharacterUI.OnNavigateToTrophyRoad += OpenTrophyRoad;
            CharacterUI.OnNavigateToShop += OpenShop;

            ShopUI = CreateSub<Phase1ShopUIController>(parent, "Phase1ShopController");
            ShopUI.Initialize(_font);
            ShopUI.OnClosed += () => { if (_match != null && _match.IsInHomeMenu) Show(); };
            ShopUI.OnChestPurchased += result => ChestModals?.ShowBagReveal(result, null);

            ChestModals = CreateSub<ChestModalsUIController>(parent, "ChestModalsController");
            ChestModals.Initialize(_match, _font);
            ChestModals.OnNavigateToCharacterUpgrade += charId =>
            {
                // Close MatchOver if we jumped from rank-up chest reveal -> always return to Home later
                _match?.matchOverUI?.Hide();
                OpenCharacterPage(charId);
            };
            ChestModals.OnNavigateToShop += OpenShop;

            PromoAndCompare = CreateSub<PromotionAndCompareUIController>(parent, "PromoAndCompareController");
            PromoAndCompare.Initialize(_match, _font);

            SearchingMatchUI = CreateSub<SearchingMatchUIController>(parent, "SearchingMatchController");
            SearchingMatchUI.Initialize(_font);
        }

        private static T CreateSub<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        public void QueueAbandonNotice(string message)
        {
            _pendingAbandonNotice = true;
            _abandonNoticeText = message;
        }

        public void ShowToast(string msg, float duration = 2.4f)
        {
            if (_toastObj == null || _toastTxt == null) return;
            _toastTxt.text = msg;
            _toastObj.SetActive(true);
            _toastTimer = duration;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _match?.audioManager?.PlayHome();
            RefreshUI();

            if (_pendingAbandonNotice)
            {
                _pendingAbandonNotice = false;
                ShowToast(_abandonNoticeText, 3.6f);
            }
            ProcessPendingHomePopups();
        }

        public void Hide()
        {
            if (TrophyRoad != null && TrophyRoad.IsOpen) TrophyRoad.Close();
            if (CharacterUI != null && CharacterUI.IsOpen) CharacterUI.Close();
            if (ShopUI != null && ShopUI.IsOpen) ShopUI.Close();
            ChestModals?.CloseInfoModal();
            gameObject.SetActive(false);
        }

        public void OpenTrophyRoad()
        {
            gameObject.SetActive(false);
            TrophyRoad?.Open();
        }

        public void OpenCharacterPage(string focusCharId = null)
        {
            gameObject.SetActive(false);
            CharacterUI?.Open(focusCharId);
        }

        public void OpenShop()
        {
            gameObject.SetActive(false);
            ShopUI?.Open();
        }

        /// <summary>
        /// Crash-recovery &amp; mid-queue recovery on entering Home:
        /// 1. Any unopened instant chests (M03/M07/M15 or shop) -> auto-launch Bag_Reveal
        /// 2. Any unshown promotion popups -> show sequentially
        /// </summary>
        public void ProcessPendingHomePopups()
        {
            if (_match == null || !_match.IsInHomeMenu) return;
            if (ChestModals != null && ChestModals.IsAnyModalOpen) return;
            if (PromoAndCompare != null && PromoAndCompare.IsPromotionOpen) return;

            var d = SaveManager.Data;
            if (d.pendingOpenChests != null && d.pendingOpenChests.Count > 0)
            {
                if (RankProgressionService.TryOpenPendingChest(0, out var res))
                {
                    ChestModals?.ShowBagReveal(res, ProcessPendingHomePopups);
                    return;
                }
            }

            if (d.pendingPromotions != null && d.pendingPromotions.Count > 0)
            {
                var nextPromo = d.pendingPromotions[0];
                PromoAndCompare?.ShowPromotion(nextPromo, HandleOpenMilestoneChestFromPromo, ProcessPendingHomePopups);
            }
        }

        public void HandleOpenMilestoneChestFromPromo(string milestoneId, Action onAfterReveal)
        {
            var d = SaveManager.Data;
            int idx = d.pendingOpenChests != null
                ? d.pendingOpenChests.FindIndex(x => x != null && x.milestoneId == milestoneId)
                : -1;
            if (idx < 0 && d.pendingOpenChests != null && d.pendingOpenChests.Count > 0)
                idx = 0;

            if (idx >= 0 && RankProgressionService.TryOpenPendingChest(idx, out var res))
                ChestModals?.ShowBagReveal(res, onAfterReveal);
            else
                onAfterReveal?.Invoke();
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastObj != null)
                    _toastObj.SetActive(false);
            }

            // Tick 4-slot countdown visuals once every 0.5s
            _timerRefreshAccum += Time.unscaledDeltaTime;
            if (_timerRefreshAccum >= 0.5f)
            {
                _timerRefreshAccum = 0f;
                RankProgressionService.RefreshChestTimers();
                RefreshChestSlotsUI();
            }
        }

        public void RefreshUI()
        {
            if (_coinsTxt == null) return;
            var d = SaveManager.Data;
            var curRank = RankConfigDatabase.GetRankForTrophies(d.trophies);

            // Currencies
            _coinsTxt.text = Phase1UIHelper.FormatNumber(d.coins);
            _gemsTxt.text = Phase1UIHelper.FormatNumber(d.gems);
            RefreshAudioToggles();

            // Trophy progress bar + right Next Unlock Reward
            RefreshTrophyBar(d, curRank);

            // Current rank badge & win streak (>= 3 only)
            for (int i = _rankBadgeSlot.childCount - 1; i >= 0; i--)
                Destroy(_rankBadgeSlot.GetChild(i).gameObject);
            var badgePrefab = _reg?.GetLeagueIconPrefab(curRank != null ? curRank.majorTierIndex : 0);
            if (badgePrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(badgePrefab, _rankBadgeSlot, 0.36f);
            _rankNameTxt.text = $"{curRank?.displayName ?? "新秀"}  ·  {curRank?.arenaName ?? "校园体育馆"}";

            int cfgMinStreak = RankConfigDatabase.Data.streakMinCount;
            bool showStreak = d.winStreak >= cfgMinStreak;
            _streakPill.SetActive(showStreak);
            if (showStreak && curRank != null)
            {
                int bonus = RankConfigDatabase.ComputeWinStreakBonus(curRank.trophyMultiplier * RankConfigDatabase.Data.baseWinTrophy, d.winStreak);
                _streakTxt.text = $"🔥 {d.winStreak}连胜 (+{bonus}杯)";
            }

            // Side red-dot & Hero nameplate
            int actionable = RankProgressionService.GetActionableCharacterCount();
            _charRedDotObj.SetActive(actionable > 0);
            if (actionable > 0) _charRedDotTxt.text = actionable.ToString();

            var eqCfg = RankProgressionService.GetEquippedCharacterConfig();
            var eqProg = RankProgressionService.GetEquippedCharacterProgress();
            int eqLv = eqProg != null ? Mathf.Clamp(eqProg.level, 1, 5) : 1;
            int eqPower = eqCfg != null ? eqCfg.GetPowerAtLevel(eqLv) : 400;
            _heroNameplateTxt.text = $"{eqCfg?.chineseName ?? "卢卡斯"} Lv.{eqLv}  ·  战力 {eqPower}";
            bool eqCanUpgrade = RankProgressionService.CanCharacterUpgrade(eqProg, eqCfg, d.coins);
            _heroUpgradableBadge.SetActive(eqCanUpgrade);

            // 4 Chest slots
            RefreshChestSlotsUI();

            // Main Play CTA button
            if (curRank != null)
            {
                int nextWinTotal = RankConfigDatabase.ComputeWinTotalTrophy(curRank, d.winStreak);
                bool freeFallback = curRank.entryFee > 0 && d.coins < curRank.entryFee;
                int winCoins = freeFallback
                    ? (int)Math.Round(curRank.winCoins * RankConfigDatabase.Data.freeFallbackWinCoinRatio, MidpointRounding.AwayFromZero)
                    : curRank.winCoins;
                string feeText = curRank.entryFee == 0
                    ? "免费入场"
                    : (freeFallback ? "免门票保底场(50%金币)" : $"门票 {Phase1UIHelper.FormatNumber(curRank.entryFee)} 金币");
                _playMainTxt.text = "开始比赛";
                _playSubTxt.text = $"胜 +{nextWinTotal}杯 · {Phase1UIHelper.FormatNumber(winCoins)}金币 · {feeText}";
            }
        }

        private void RefreshTrophyBar(PlayerSaveData d, RankTierConfig curRank)
        {
            var nextNode = RankConfigDatabase.GetNextMilestone(d.peakTrophies, out int prevTrophy);

            for (int i = _nextRewardIconHolder.childCount - 1; i >= 0; i--)
                Destroy(_nextRewardIconHolder.GetChild(i).gameObject);

            if (nextNode == null)
            {
                _trophyFillImg.rectTransform.anchorMax = new Vector2(1f, 1f);
                _trophyProgressTxt.text = $"{Phase1UIHelper.FormatNumber(d.trophies)}  (MAX)";
                _nextRewardBg.color = Phase1UIHelper.ColGold;
                _nextRewardQtyTxt.text = "MAX";
                var maxBadge = _reg?.GetLeagueIconPrefab(7);
                if (maxBadge != null) Phase1UIHelper.SpawnUIPrefabIcon(maxBadge, _nextRewardIconHolder, 0.34f);
                return;
            }

            float span = Mathf.Max(1, nextNode.requiredTrophy - prevTrophy);
            float fill = Mathf.Clamp01((d.trophies - prevTrophy) / span);
            _trophyFillImg.rectTransform.anchorMax = new Vector2(fill, 1f);
            _trophyProgressTxt.text = $"{Phase1UIHelper.FormatNumber(d.trophies)} / {Phase1UIHelper.FormatNumber(nextNode.requiredTrophy)}";

            // Deterministic 4-type mapping: UnlockCharacter / Gems / Coins / Chest
            if (nextNode.rewardType == "UnlockCharacter")
            {
                var c = RankConfigDatabase.GetCharacter(nextNode.rewardId);
                _nextRewardBg.color = c != null ? CharacterSkinCatalog.GetRarityColor(c.RarityEnum) : Phase1UIHelper.ColBlue;
                SpawnMiniSprite(_nextRewardIconHolder, _reg?.GetCharacterIconById(nextNode.rewardId));
                _nextRewardQtyTxt.text = c != null ? c.chineseName : "角色";
            }
            else if (nextNode.rewardType == "Gems")
            {
                _nextRewardBg.color = new Color(0.14f, 0.56f, 0.90f, 1f);
                SpawnMiniSprite(_nextRewardIconHolder, _reg?.gemIconSprite);
                _nextRewardQtyTxt.text = Phase1UIHelper.FormatNumber(nextNode.rewardQty);
            }
            else if (nextNode.rewardType == "Coins")
            {
                _nextRewardBg.color = new Color(0.86f, 0.64f, 0.12f, 1f);
                SpawnMiniSprite(_nextRewardIconHolder, _reg?.coinIconSprite);
                _nextRewardQtyTxt.text = Phase1UIHelper.FormatNumber(nextNode.rewardQty);
            }
            else // Chest
            {
                _nextRewardBg.color = Phase1UIHelper.ColPurple;
                var bagPrefab = _reg?.GetBagRendererPrefab(nextNode.rewardId);
                if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _nextRewardIconHolder, 0.28f);
                _nextRewardQtyTxt.text = "史诗盒";
            }
        }

        private static void SpawnMiniSprite(Transform parent, Sprite sp)
        {
            if (sp == null || parent == null) return;
            var go = new GameObject("Ico", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Phase1UIHelper.StretchFull(img.rectTransform);
            img.rectTransform.offsetMin = new Vector2(5f, 5f);
            img.rectTransform.offsetMax = new Vector2(-5f, -5f);
        }

        private void RefreshChestSlotsUI()
        {
            var slots = SaveManager.Data.chestSlots;
            if (slots == null) return;

            for (int i = 0; i < 4 && i < slots.Count; i++)
            {
                var s = slots[i];
                if (_slotBgs[i] == null) continue;

                string visKey = $"{s.state}_{s.chestId}";
                if (_slotCachedVisualKey[i] != visKey)
                {
                    _slotCachedVisualKey[i] = visKey;
                    for (int k = _slotIconHolders[i].childCount - 1; k >= 0; k--)
                        Destroy(_slotIconHolders[i].GetChild(k).gameObject);
                    if (s.StateEnum != ChestSlotState.Empty)
                    {
                        var bagPrefab = _reg?.GetBagRendererPrefab(s.chestId);
                        if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _slotIconHolders[i], 0.34f);
                    }
                }

                var cfg = s.StateEnum != ChestSlotState.Empty ? RankConfigDatabase.GetChest(s.chestId) : null;
                Color chestCol = Phase1UIHelper.GetChestColor(s.chestId);

                switch (s.StateEnum)
                {
                    case ChestSlotState.Empty:
                        _slotBgs[i].color = new Color(0.08f, 0.12f, 0.20f, 0.72f);
                        _slotOutlines[i].effectColor = new Color(0.26f, 0.34f, 0.48f, 0.65f);
                        _slotTopTxts[i].text = "";
                        _slotBotTxts[i].text = "空槽";
                        _slotBotTxts[i].color = Phase1UIHelper.ColMuted;
                        break;

                    case ChestSlotState.Waiting:
                        _slotBgs[i].color = new Color(0.11f, 0.19f, 0.33f, 0.94f);
                        _slotOutlines[i].effectColor = chestCol;
                        _slotTopTxts[i].text = cfg?.displayName ?? "礼盒";
                        _slotTopTxts[i].color = chestCol;
                        _slotBotTxts[i].text = Phase1UIHelper.FormatDurationShort(cfg != null ? cfg.slotDurationMinutes : 5);
                        _slotBotTxts[i].color = Color.white;
                        break;

                    case ChestSlotState.Counting:
                        long rem = RankProgressionService.GetSlotRemainingSeconds(s);
                        int gemCost = RankProgressionService.GetSlotInstantOpenGemCost(s);
                        _slotBgs[i].color = new Color(0.13f, 0.26f, 0.46f, 0.96f);
                        _slotOutlines[i].effectColor = Phase1UIHelper.ColGold;
                        _slotTopTxts[i].text = Phase1UIHelper.FormatCountdown(rem);
                        _slotTopTxts[i].color = Phase1UIHelper.ColGold;
                        // Strictly: ONLY Epic shows gem cost; Common & Rare NEVER show gem cost
                        _slotBotTxts[i].text = gemCost > 0 ? $"{gemCost}钻秒开" : "倒计时中";
                        _slotBotTxts[i].color = gemCost > 0 ? Phase1UIHelper.ColCyan : Color.white;
                        break;

                    case ChestSlotState.Ready:
                        _slotBgs[i].color = new Color(0.12f, 0.44f, 0.26f, 0.98f);
                        _slotOutlines[i].effectColor = Phase1UIHelper.ColGold;
                        _slotTopTxts[i].text = cfg?.displayName ?? "礼盒";
                        _slotTopTxts[i].color = Phase1UIHelper.ColGold;
                        _slotBotTxts[i].text = "可开启!";
                        _slotBotTxts[i].color = Phase1UIHelper.ColGold;
                        break;
                }
            }
        }

        private void HandleChestSlotClicked(int slotIndex)
        {
            RankProgressionService.RefreshChestTimers();
            var slots = SaveManager.Data.chestSlots;
            if (slotIndex < 0 || slotIndex >= slots.Count) return;
            var s = slots[slotIndex];

            switch (s.StateEnum)
            {
                case ChestSlotState.Empty:
                    ShowToast("赢得比赛即可掉落定时礼盒！");
                    break;

                case ChestSlotState.Waiting:
                    if (RankProgressionService.FindCountingChestSlotIndex() < 0)
                    {
                        // One-tap instant countdown start (no confirm modal!)
                        if (RankProgressionService.TryStartChestCountdown(slotIndex))
                        {
                            _match?.audioManager?.PlayClick();
                            RefreshChestSlotsUI();
                        }
                    }
                    else
                    {
                        ChestModals?.ShowSlotChestInfo(slotIndex);
                    }
                    break;

                case ChestSlotState.Counting:
                    ChestModals?.ShowSlotChestInfo(slotIndex);
                    break;

                case ChestSlotState.Ready:
                    if (RankProgressionService.TryOpenSlotChest(slotIndex, false, out var res))
                    {
                        RefreshChestSlotsUI();
                        ChestModals?.ShowBagReveal(res, RefreshUI);
                    }
                    break;
            }
        }

        private void HandlePlayClicked()
        {
            if (RankProgressionService.AreAllChestSlotsFull())
            {
                ChestModals?.ShowFullSlotsWarning(() => OnPlayStageClicked?.Invoke());
                return;
            }
            OnPlayStageClicked?.Invoke();
        }

        private void RefreshAudioToggles()
        {
            var audio = _match != null ? _match.audioManager : null;
            if (audio == null) return;
            if (_musicToggleTxt != null)
            {
                _musicToggleTxt.text = audio.MusicMuted ? "音乐 关" : "音乐 开";
                _musicToggleBg.color = audio.MusicMuted ? Phase1UIHelper.ColDisabled : new Color(0.10f, 0.34f, 0.56f, 0.92f);
            }
            if (_sfxToggleTxt != null)
            {
                _sfxToggleTxt.text = audio.SoundMuted ? "音效 关" : "音效 开";
                _sfxToggleBg.color = audio.SoundMuted ? Phase1UIHelper.ColDisabled : new Color(0.10f, 0.34f, 0.56f, 0.92f);
            }
        }

        private void BuildUI()
        {
            var rt = GetComponent<RectTransform>();
            Phase1UIHelper.StretchFull(rt);

            // === 1. TOP BAR: Dual Currencies (+) + Top-Right Music/SFX ===
            var topBar = new GameObject("TopBar", typeof(RectTransform));
            topBar.transform.SetParent(transform, false);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -20f);
            topRt.sizeDelta = new Vector2(0f, 76f);

            BuildCurrencyPill(topBar.transform, "CoinPill", 24f, Phase1UIHelper.ColGold, _reg?.coinIconSprite, "币", out _coinsTxt);
            BuildCurrencyPill(topBar.transform, "GemPill", 282f, Phase1UIHelper.ColCyan, _reg?.gemIconSprite, "钻", out _gemsTxt);

            // Top-right lightweight Music / SFX toggles
            var sfxBtn = Phase1UIHelper.CreateButton(topBar.transform, "SfxBtn", "音效 开", _font, 24, new Color(0.10f, 0.34f, 0.56f, 0.92f), out _sfxToggleBg, out _sfxToggleTxt, () =>
            {
                if (_match?.audioManager != null)
                {
                    _match.audioManager.SetSoundMuted(!_match.audioManager.SoundMuted);
                    RefreshAudioToggles();
                }
            });
            var sfxRt = (RectTransform)sfxBtn.transform;
            sfxRt.anchorMin = sfxRt.anchorMax = new Vector2(1f, 0.5f);
            sfxRt.pivot = new Vector2(1f, 0.5f);
            sfxRt.anchoredPosition = new Vector2(-22f, 0f);
            sfxRt.sizeDelta = new Vector2(118f, 62f);

            var musBtn = Phase1UIHelper.CreateButton(topBar.transform, "MusicBtn", "音乐 开", _font, 24, new Color(0.10f, 0.34f, 0.56f, 0.92f), out _musicToggleBg, out _musicToggleTxt, () =>
            {
                if (_match?.audioManager != null)
                {
                    _match.audioManager.SetMusicMuted(!_match.audioManager.MusicMuted);
                    RefreshAudioToggles();
                }
            });
            var musRt = (RectTransform)musBtn.transform;
            musRt.anchorMin = musRt.anchorMax = new Vector2(1f, 0.5f);
            musRt.pivot = new Vector2(1f, 0.5f);
            musRt.anchoredPosition = new Vector2(-150f, 0f);
            musRt.sizeDelta = new Vector2(118f, 62f);

            // === 2. TROPHY PROGRESS BAR + RIGHT NEXT UNLOCK REWARD ===
            var trophyBarGo = new GameObject("TrophyRoadEntry", typeof(RectTransform), typeof(Image), typeof(Button));
            trophyBarGo.transform.SetParent(transform, false);
            var tbrt = trophyBarGo.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0.05f, 1f);
            tbrt.anchorMax = new Vector2(0.95f, 1f);
            tbrt.pivot = new Vector2(0.5f, 1f);
            tbrt.anchoredPosition = new Vector2(0f, -110f);
            tbrt.sizeDelta = new Vector2(0f, 108f);
            var tbBg = trophyBarGo.GetComponent<Image>();
            tbBg.color = new Color(0.06f, 0.12f, 0.24f, 0.90f);
            trophyBarGo.AddComponent<Outline>().effectColor = Phase1UIHelper.ColGold;
            var tbBtn = trophyBarGo.GetComponent<Button>();
            tbBtn.targetGraphic = tbBg;
            tbBtn.OnGameClick(OpenTrophyRoad);

            var trophyLbl = Phase1UIHelper.CreateText(trophyBarGo.transform, "Lbl", "🏆 球星之路", _font, 26, Phase1UIHelper.ColGold, TextAnchor.MiddleLeft, true);
            trophyLbl.rectTransform.anchorMin = new Vector2(0.03f, 0.54f);
            trophyLbl.rectTransform.anchorMax = new Vector2(0.75f, 0.94f);
            trophyLbl.rectTransform.offsetMin = trophyLbl.rectTransform.offsetMax = Vector2.zero;

            var track = Phase1UIHelper.CreatePanel(trophyBarGo.transform, "Track", new Color(0.14f, 0.20f, 0.34f, 1f));
            track.rectTransform.anchorMin = new Vector2(0.03f, 0.12f);
            track.rectTransform.anchorMax = new Vector2(0.78f, 0.48f);
            track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;

            _trophyFillImg = Phase1UIHelper.CreatePanel(track.transform, "Fill", Phase1UIHelper.ColGold);
            _trophyFillImg.rectTransform.anchorMin = Vector2.zero;
            _trophyFillImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            _trophyFillImg.rectTransform.offsetMin = _trophyFillImg.rectTransform.offsetMax = Vector2.zero;

            _trophyProgressTxt = Phase1UIHelper.CreateText(track.transform, "ProgressTxt", "0 / 40", _font, 24, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_trophyProgressTxt.rectTransform);

            // Right Next Unlock Reward Slot
            _nextRewardBg = Phase1UIHelper.CreatePanel(trophyBarGo.transform, "NextReward", Phase1UIHelper.ColBlue);
            var nrrt = _nextRewardBg.rectTransform;
            nrrt.anchorMin = nrrt.anchorMax = new Vector2(1f, 0.5f);
            nrrt.pivot = new Vector2(1f, 0.5f);
            nrrt.anchoredPosition = new Vector2(-14f, 0f);
            nrrt.sizeDelta = new Vector2(144f, 88f);

            var nrIconHolder = new GameObject("IconHolder", typeof(RectTransform));
            nrIconHolder.transform.SetParent(_nextRewardBg.transform, false);
            var nirt = nrIconHolder.GetComponent<RectTransform>();
            nirt.anchorMin = new Vector2(0.04f, 0.28f);
            nirt.anchorMax = new Vector2(0.96f, 0.96f);
            nirt.offsetMin = nirt.offsetMax = Vector2.zero;
            _nextRewardIconHolder = nrIconHolder.transform;

            _nextRewardQtyTxt = Phase1UIHelper.CreateText(_nextRewardBg.transform, "Qty", "苏琪", _font, 20, Color.white, TextAnchor.MiddleCenter, true);
            _nextRewardQtyTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.02f);
            _nextRewardQtyTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.32f);
            _nextRewardQtyTxt.rectTransform.offsetMin = _nextRewardQtyTxt.rectTransform.offsetMax = Vector2.zero;

            // === 3. CURRENT RANK CARD & WIN STREAK PILL ===
            var rankCardGo = new GameObject("CurrentRankCard", typeof(RectTransform), typeof(Image), typeof(Button));
            rankCardGo.transform.SetParent(transform, false);
            var rcrt = rankCardGo.GetComponent<RectTransform>();
            rcrt.anchorMin = new Vector2(0.16f, 1f);
            rcrt.anchorMax = new Vector2(0.84f, 1f);
            rcrt.pivot = new Vector2(0.5f, 1f);
            rcrt.anchoredPosition = new Vector2(0f, -228f);
            rcrt.sizeDelta = new Vector2(0f, 76f);
            var rcBg = rankCardGo.GetComponent<Image>();
            rcBg.color = new Color(0.07f, 0.14f, 0.26f, 0.84f);
            var rcBtn = rankCardGo.GetComponent<Button>();
            rcBtn.targetGraphic = rcBg;
            rcBtn.OnGameClick(OpenTrophyRoad);

            var badgeSlot = new GameObject("Badge", typeof(RectTransform));
            badgeSlot.transform.SetParent(rankCardGo.transform, false);
            var bsrt = badgeSlot.GetComponent<RectTransform>();
            bsrt.anchorMin = bsrt.anchorMax = new Vector2(0f, 0.5f);
            bsrt.anchoredPosition = new Vector2(48f, 0f);
            bsrt.sizeDelta = new Vector2(72f, 72f);
            _rankBadgeSlot = badgeSlot.transform;

            _rankNameTxt = Phase1UIHelper.CreateText(rankCardGo.transform, "RankName", "新秀（未定级） · 校园体育馆", _font, 28, Color.white, TextAnchor.MiddleCenter, true);
            _rankNameTxt.rectTransform.anchorMin = new Vector2(0.12f, 0f);
            _rankNameTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            _rankNameTxt.rectTransform.offsetMin = _rankNameTxt.rectTransform.offsetMax = Vector2.zero;

            var streakBg = Phase1UIHelper.CreatePanel(transform, "StreakPill", new Color(0.86f, 0.34f, 0.10f, 0.94f));
            var stRt = streakBg.rectTransform;
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -314f);
            stRt.sizeDelta = new Vector2(280f, 52f);
            _streakTxt = Phase1UIHelper.CreateText(streakBg.transform, "Txt", "🔥 3连胜 (+1杯)", _font, 25, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_streakTxt.rectTransform);
            _streakPill = streakBg.gameObject;
            _streakPill.SetActive(false);

            // === 4. SYMMETRICAL SIDE ENTRIES: LEFT CHARACTER / RIGHT SHOP (3D HERO CENTERED) ===
            var charBtn = Phase1UIHelper.CreateButton(transform, "SideCharacterBtn", "角色", _font, 32, new Color(0.14f, 0.52f, 0.92f, 0.94f), out _, out _, () => OpenCharacterPage());
            var cbrt = (RectTransform)charBtn.transform;
            cbrt.anchorMin = cbrt.anchorMax = new Vector2(0f, 0.58f);
            cbrt.pivot = new Vector2(0f, 0.5f);
            cbrt.anchoredPosition = new Vector2(24f, 0f);
            cbrt.sizeDelta = new Vector2(148f, 132f);

            var redDot = Phase1UIHelper.CreatePanel(charBtn.transform, "RedDot", Phase1UIHelper.ColRed);
            var rdrt = redDot.rectTransform;
            rdrt.anchorMin = rdrt.anchorMax = new Vector2(1f, 1f);
            rdrt.anchoredPosition = new Vector2(-10f, -10f);
            rdrt.sizeDelta = new Vector2(42f, 42f);
            _charRedDotTxt = Phase1UIHelper.CreateText(redDot.transform, "N", "1", _font, 24, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_charRedDotTxt.rectTransform);
            _charRedDotObj = redDot.gameObject;
            _charRedDotObj.SetActive(false);

            var shopBtn = Phase1UIHelper.CreateButton(transform, "SideShopBtn", "商城", _font, 32, new Color(0.60f, 0.28f, 0.88f, 0.94f), out _, out _, OpenShop);
            var sbrt = (RectTransform)shopBtn.transform;
            sbrt.anchorMin = sbrt.anchorMax = new Vector2(1f, 0.58f);
            sbrt.pivot = new Vector2(1f, 0.5f);
            sbrt.anchoredPosition = new Vector2(-24f, 0f);
            sbrt.sizeDelta = new Vector2(148f, 132f);

            var shopBadge = Phase1UIHelper.CreatePanel(shopBtn.transform, "LegendBadge", Phase1UIHelper.ColGold);
            var shbrt = shopBadge.rectTransform;
            shbrt.anchorMin = new Vector2(0.08f, 0.84f);
            shbrt.anchorMax = new Vector2(0.92f, 1.12f);
            shbrt.offsetMin = shbrt.offsetMax = Vector2.zero;
            var shbTxt = Phase1UIHelper.CreateText(shopBadge.transform, "T", "传说盒", _font, 20, new Color(0.18f, 0.08f, 0f, 1f), TextAnchor.MiddleCenter);
            Phase1UIHelper.StretchFull(shbTxt.rectTransform);

            // === 5. HERO NAMEPLATE UNDER 3D STAGE ===
            var plateGo = new GameObject("HeroNameplate", typeof(RectTransform), typeof(Image), typeof(Button));
            plateGo.transform.SetParent(transform, false);
            var plrt = plateGo.GetComponent<RectTransform>();
            plrt.anchorMin = plrt.anchorMax = new Vector2(0.5f, 0f);
            plrt.pivot = new Vector2(0.5f, 0f);
            plrt.anchoredPosition = new Vector2(0f, 384f);
            plrt.sizeDelta = new Vector2(560f, 64f);
            var plBg = plateGo.GetComponent<Image>();
            plBg.color = new Color(0.06f, 0.11f, 0.22f, 0.86f);
            var plBtn = plateGo.GetComponent<Button>();
            plBtn.targetGraphic = plBg;
            plBtn.OnGameClick(() => OpenCharacterPage(SaveManager.Data.equippedCharacterId));

            _heroNameplateTxt = Phase1UIHelper.CreateText(plateGo.transform, "Txt", "卢卡斯 Lv.1 · 战力 400", _font, 28, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_heroNameplateTxt.rectTransform);

            var upBadge = Phase1UIHelper.CreatePanel(plateGo.transform, "UpgradableTag", Phase1UIHelper.ColGreen);
            var ubrt = upBadge.rectTransform;
            ubrt.anchorMin = ubrt.anchorMax = new Vector2(1f, 0.5f);
            ubrt.pivot = new Vector2(0f, 0.5f);
            ubrt.anchoredPosition = new Vector2(10f, 0f);
            ubrt.sizeDelta = new Vector2(116f, 48f);
            var ubTxt = Phase1UIHelper.CreateText(upBadge.transform, "T", "可升级", _font, 23, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(ubTxt.rectTransform);
            _heroUpgradableBadge = upBadge.gameObject;
            _heroUpgradableBadge.SetActive(false);

            // === 6. BOTTOM DOCK: PLAY CTA + 4-SLOT TIMED CHESTS (NO BOTTOM TAB BAR) ===
            var playGo = new GameObject("PlayMatchBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            playGo.transform.SetParent(transform, false);
            var pbrt = playGo.GetComponent<RectTransform>();
            pbrt.anchorMin = new Vector2(0.08f, 0f);
            pbrt.anchorMax = new Vector2(0.92f, 0f);
            pbrt.pivot = new Vector2(0.5f, 0f);
            pbrt.anchoredPosition = new Vector2(0f, 232f);
            pbrt.sizeDelta = new Vector2(0f, 134f);
            var playBg = playGo.GetComponent<Image>();
            playBg.color = Phase1UIHelper.ColGreen;
            var playOl = playGo.AddComponent<Outline>();
            playOl.effectColor = new Color(0.04f, 0.28f, 0.12f, 1f);
            playOl.effectDistance = new Vector2(4f, -4f);

            _playMainTxt = Phase1UIHelper.CreateText(playGo.transform, "Main", "开始比赛", _font, 46, Color.white, TextAnchor.MiddleCenter, true);
            _playMainTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.42f);
            _playMainTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            _playMainTxt.rectTransform.offsetMin = _playMainTxt.rectTransform.offsetMax = Vector2.zero;

            _playSubTxt = Phase1UIHelper.CreateText(playGo.transform, "Sub", "胜 +6杯 · 80金币 · 免费入场", _font, 26, new Color(0.92f, 1f, 0.90f, 1f), TextAnchor.MiddleCenter, true);
            _playSubTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.08f);
            _playSubTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.44f);
            _playSubTxt.rectTransform.offsetMin = _playSubTxt.rectTransform.offsetMax = Vector2.zero;

            _playBtn = playGo.GetComponent<Button>();
            _playBtn.targetGraphic = playBg;
            _playBtn.OnGameClick(HandlePlayClicked);

            // 4-Slot Timed Chests Row
            var chestRow = new GameObject("ChestSlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            chestRow.transform.SetParent(transform, false);
            var csrt = chestRow.GetComponent<RectTransform>();
            csrt.anchorMin = new Vector2(0.04f, 0f);
            csrt.anchorMax = new Vector2(0.96f, 0f);
            csrt.pivot = new Vector2(0.5f, 0f);
            csrt.anchoredPosition = new Vector2(0f, 28f);
            csrt.sizeDelta = new Vector2(0f, 184f);
            var chlg = chestRow.GetComponent<HorizontalLayoutGroup>();
            chlg.spacing = 14f;
            chlg.childControlWidth = true;
            chlg.childControlHeight = true;
            chlg.childForceExpandWidth = true;
            chlg.childForceExpandHeight = true;

            for (int i = 0; i < 4; i++)
            {
                int slotIdx = i;
                var slotGo = new GameObject("ChestSlot_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                slotGo.transform.SetParent(chestRow.transform, false);
                _slotBgs[i] = slotGo.GetComponent<Image>();
                _slotBgs[i].color = new Color(0.08f, 0.12f, 0.20f, 0.72f);
                _slotOutlines[i] = slotGo.AddComponent<Outline>();
                _slotOutlines[i].effectDistance = new Vector2(3f, -3f);

                _slotBtns[i] = slotGo.GetComponent<Button>();
                _slotBtns[i].targetGraphic = _slotBgs[i];
                _slotBtns[i].OnGameClick(() => HandleChestSlotClicked(slotIdx));

                _slotTopTxts[i] = Phase1UIHelper.CreateText(slotGo.transform, "Top", "", _font, 22, Color.white, TextAnchor.MiddleCenter, true);
                _slotTopTxts[i].rectTransform.anchorMin = new Vector2(0.04f, 0.74f);
                _slotTopTxts[i].rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
                _slotTopTxts[i].rectTransform.offsetMin = _slotTopTxts[i].rectTransform.offsetMax = Vector2.zero;

                var iconHolder = new GameObject("IconHolder", typeof(RectTransform));
                iconHolder.transform.SetParent(slotGo.transform, false);
                var ihrt = iconHolder.GetComponent<RectTransform>();
                ihrt.anchorMin = new Vector2(0.15f, 0.26f);
                ihrt.anchorMax = new Vector2(0.85f, 0.76f);
                ihrt.offsetMin = ihrt.offsetMax = Vector2.zero;
                _slotIconHolders[i] = iconHolder.transform;

                _slotBotTxts[i] = Phase1UIHelper.CreateText(slotGo.transform, "Bot", "空槽", _font, 23, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter, true);
                _slotBotTxts[i].rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
                _slotBotTxts[i].rectTransform.anchorMax = new Vector2(0.96f, 0.28f);
                _slotBotTxts[i].rectTransform.offsetMin = _slotBotTxts[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Toast banner
            var toastBg = Phase1UIHelper.CreatePanel(transform, "HomeToast", new Color(0.05f, 0.08f, 0.14f, 0.94f));
            var trt = toastBg.rectTransform;
            trt.anchorMin = new Vector2(0.10f, 0.44f);
            trt.anchorMax = new Vector2(0.90f, 0.51f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            toastBg.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColGold;
            _toastTxt = Phase1UIHelper.CreateText(toastBg.transform, "Txt", "", _font, 28, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_toastTxt.rectTransform);
            _toastObj = toastBg.gameObject;
            _toastObj.SetActive(false);
        }

        private void BuildCurrencyPill(Transform parent, string name, float xPos, Color accent, Sprite iconSprite, string fallbackGlyph, out Text valueText)
        {
            var pill = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            pill.transform.SetParent(parent, false);
            var rt = pill.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 0f);
            rt.sizeDelta = new Vector2(246f, 64f);
            var bg = pill.GetComponent<Image>();
            bg.color = new Color(0.07f, 0.12f, 0.22f, 0.90f);
            var btn = pill.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.OnGameClick(OpenShop);

            if (iconSprite != null)
            {
                var icoGo = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                icoGo.transform.SetParent(pill.transform, false);
                var img = icoGo.GetComponent<Image>();
                img.sprite = iconSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var irt = img.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(28f, 0f);
                irt.sizeDelta = new Vector2(42f, 42f);
            }
            else
            {
                var g = Phase1UIHelper.CreateText(pill.transform, "Ico", fallbackGlyph, _font, 26, accent, TextAnchor.MiddleCenter, true);
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                g.rectTransform.anchoredPosition = new Vector2(28f, 0f);
                g.rectTransform.sizeDelta = new Vector2(42f, 42f);
            }

            valueText = Phase1UIHelper.CreateText(pill.transform, "Val", "0", _font, 28, accent, TextAnchor.MiddleCenter, true);
            valueText.rectTransform.anchorMin = new Vector2(0.22f, 0f);
            valueText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            valueText.rectTransform.offsetMin = valueText.rectTransform.offsetMax = Vector2.zero;

            var plusBg = Phase1UIHelper.CreatePanel(pill.transform, "Plus", Phase1UIHelper.ColGreen);
            var prt = plusBg.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
            prt.pivot = new Vector2(1f, 0.5f);
            prt.anchoredPosition = new Vector2(-8f, 0f);
            prt.sizeDelta = new Vector2(44f, 44f);
            var plusTxt = Phase1UIHelper.CreateText(plusBg.transform, "P", "+", _font, 32, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(plusTxt.rectTransform);
        }
    }
}
