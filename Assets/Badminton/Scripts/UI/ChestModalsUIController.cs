using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Houses three Phase 1 chest modals sharing original Bag renderers &amp; SFX_Bag_* audio:
    /// 1. Chest Info Modal (PreviewOnly / SlotWaitingBusy / SlotCounting with Epic-only gem instant open)
    /// 2. Full Chest Slots Warning Modal (Cadre_No_Bag_Slots_Left_Screen behavior)
    /// 3. Bag_Reveal Card-by-Card Flip Reveal (coins + 1~3 shard stacks + progress bars + "立即升级")
    /// </summary>
    public class ChestModalsUIController : MonoBehaviour
    {
        public event Action<string> OnNavigateToCharacterUpgrade; // charId
        public event Action OnNavigateToShop;

        private MatchController _match;
        private Font _font;
        private OriginalBattleUIRegistry _reg;

        // === 1. Info Box ===
        private GameObject _infoCanvas;
        private Transform _infoBagSlot;
        private Text _infoTitleTxt;
        private Text _infoRangeTxt;
        private Text _infoTimerTxt;
        private GameObject _infoEpicPreviewRow;
        private Button _infoGemBtn;
        private Image _infoGemBtnImg;
        private Text _infoGemBtnTxt;
        private Text _infoHintTxt;
        private int _inspectingSlotIndex = -1;
        private bool _inspectingCounting;

        // === 2. Full Slots Warning ===
        private GameObject _fullCanvas;
        private Action _onContinueDespiteFull;

        // === 3. Bag Reveal ===
        private GameObject _revealCanvas;
        private Transform _revealBgHolder;
        private RawImage _revealBgScroller;
        private Transform _revealBagSlot;
        private Text _revealTitleTxt;
        private Text _revealHintTxt;
        private Button _revealAllBtn;
        private Transform _revealCardsRow;
        private GameObject _revealBottomBar;
        private Button _revealUpgradeBtn;
        private Text _revealUpgradeBtnTxt;
        private Button _revealAcceptBtn;

        private ChestOpenResult _currentReveal;
        private Action _onRevealFinished;
        private readonly List<RevealCardView> _cardViews = new List<RevealCardView>();
        private int _revealedCount;

        private class RevealCardView
        {
            public bool revealed;
            public bool isCoinCard;
            public ItemRarity rarity;
            public GameObject coverObj;
            public GameObject faceObj;
            public Button btn;
        }

        public bool IsAnyModalOpen =>
            (_infoCanvas != null && _infoCanvas.activeSelf) ||
            (_fullCanvas != null && _fullCanvas.activeSelf) ||
            (_revealCanvas != null && _revealCanvas.activeSelf);

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();
            BuildInfoModal();
            BuildFullSlotsModal();
            BuildRevealModal();
        }

        private void OnDestroy()
        {
            if (_infoCanvas != null) Destroy(_infoCanvas);
            if (_fullCanvas != null) Destroy(_fullCanvas);
            if (_revealCanvas != null) Destroy(_revealCanvas);
        }

        private void Update()
        {
            if (_revealBgScroller != null && _revealCanvas != null && _revealCanvas.activeSelf)
            {
                Rect uv = _revealBgScroller.uvRect;
                uv.x = (uv.x + Time.unscaledDeltaTime * 0.04f) % 1f;
                uv.y = (uv.y + Time.unscaledDeltaTime * 0.03f) % 1f;
                _revealBgScroller.uvRect = uv;
            }

            if (_infoCanvas != null && _infoCanvas.activeSelf && _inspectingCounting && _inspectingSlotIndex >= 0)
            {
                RankProgressionService.RefreshChestTimers();
                var slots = SaveManager.Data.chestSlots;
                if (_inspectingSlotIndex < slots.Count)
                {
                    var s = slots[_inspectingSlotIndex];
                    if (s.StateEnum == ChestSlotState.Ready)
                    {
                        CloseInfoModal();
                        if (RankProgressionService.TryOpenSlotChest(_inspectingSlotIndex, false, out var res))
                            ShowBagReveal(res, null);
                    }
                    else if (s.StateEnum == ChestSlotState.Counting)
                    {
                        long rem = RankProgressionService.GetSlotRemainingSeconds(s);
                        _infoTimerTxt.text = $"剩余倒计时：{Phase1UIHelper.FormatCountdown(rem)}";
                        int gemCost = RankProgressionService.GetSlotInstantOpenGemCost(s);
                        if (gemCost > 0)
                            _infoGemBtnTxt.text = $"{gemCost} 钻石 · 立即开启";
                    }
                }
            }
        }

        // ==================== 1. Info Modal ====================

        public void ShowChestPreviewOnly(string chestId)
        {
            _inspectingSlotIndex = -1;
            _inspectingCounting = false;
            PopulateInfoModal(chestId, "晋级免费直开 · 不占主页 4 槽", showGemBtn: false, gemCost: 0,
                hint: "跨过对应段位杯线后在晋级弹窗直接点击「立即开启」即可翻牌领奖。");
            _infoCanvas.SetActive(true);
        }

        public void ShowSlotChestInfo(int slotIndex)
        {
            RankProgressionService.RefreshChestTimers();
            var slots = SaveManager.Data.chestSlots;
            if (slotIndex < 0 || slotIndex >= slots.Count) return;
            var slot = slots[slotIndex];
            if (slot == null || slot.StateEnum == ChestSlotState.Empty) return;

            _inspectingSlotIndex = slotIndex;
            _inspectingCounting = slot.StateEnum == ChestSlotState.Counting;
            var cfg = RankConfigDatabase.GetChest(slot.chestId);

            if (slot.StateEnum == ChestSlotState.Waiting)
            {
                string dur = Phase1UIHelper.FormatDurationShort(cfg != null ? cfg.slotDurationMinutes : 5);
                PopulateInfoModal(slot.chestId, $"待解锁（需计时 {dur}）", showGemBtn: false, gemCost: 0,
                    hint: "当前已有其他礼盒正在倒计时，同一时间最多允许 1 个礼盒倒计时。");
            }
            else if (slot.StateEnum == ChestSlotState.Counting)
            {
                long rem = RankProgressionService.GetSlotRemainingSeconds(slot);
                int gemCost = RankProgressionService.GetSlotInstantOpenGemCost(slot);
                // Strictly: Common & Rare chests NEVER show gem instant open button!
                bool allowGem = gemCost > 0;
                string hint = allowGem
                    ? $"当前拥有钻石：{Phase1UIHelper.FormatNumber(SaveManager.Data.gems)}（按 ceil(剩余分钟/3) 计算，最低 1 钻）"
                    : "普通与稀有礼盒不支持钻石秒开，倒计时结束后可免费开启。";
                PopulateInfoModal(slot.chestId, $"剩余倒计时：{Phase1UIHelper.FormatCountdown(rem)}", allowGem, gemCost, hint);
            }
            _infoCanvas.SetActive(true);
        }

        public void CloseInfoModal()
        {
            _inspectingSlotIndex = -1;
            _inspectingCounting = false;
            if (_infoCanvas != null) _infoCanvas.SetActive(false);
        }

        private void PopulateInfoModal(string chestId, string timerText, bool showGemBtn, int gemCost, string hint)
        {
            var cfg = RankConfigDatabase.GetChest(chestId);
            if (cfg == null) return;

            for (int i = _infoBagSlot.childCount - 1; i >= 0; i--)
                Destroy(_infoBagSlot.GetChild(i).gameObject);
            var bagPrefab = _reg?.GetBagRendererPrefab(chestId);
            if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _infoBagSlot, 0.56f);

            _infoTitleTxt.text = cfg.displayName;
            _infoTitleTxt.color = Phase1UIHelper.GetChestColor(chestId);

            string guarantee = chestId == "chest_rare" ? "必含 1 堆稀有碎片（≥3片）"
                : (chestId == "chest_epic" ? "必含 1 堆史诗碎片（≥4片，紫光压轴）"
                    : (chestId == "chest_legend" ? "必含 1 堆传说/神话碎片（≥6片，金光压轴）" : "随机产出普通 / 稀有角色碎片"));

            _infoRangeTxt.text = $"金币产出：{cfg.coinsMin} ~ {cfg.coinsMax}\n角色碎片：{cfg.shardsMin} ~ {cfg.shardsMax} 片\n保底机制：{guarantee}";
            _infoTimerTxt.text = timerText;
            _infoHintTxt.text = hint;

            // Epic chest displays 3 featured Epic characters: Naya / Germain / Splinter
            _infoEpicPreviewRow.SetActive(chestId == "chest_epic");

            _infoGemBtn.gameObject.SetActive(showGemBtn);
            if (showGemBtn)
            {
                _infoGemBtnTxt.text = $"{gemCost} 钻石 · 立即开启";
                bool canAfford = SaveManager.Data.gems >= gemCost;
                _infoGemBtnImg.color = canAfford ? Phase1UIHelper.ColGreen : Phase1UIHelper.ColOrange;
            }
        }

        private void HandleGemInstantOpenClicked()
        {
            if (_inspectingSlotIndex < 0) return;
            var slot = SaveManager.Data.chestSlots[_inspectingSlotIndex];
            int cost = RankProgressionService.GetSlotInstantOpenGemCost(slot);
            if (cost < 0) return;
            if (SaveManager.Data.gems < cost)
            {
                _infoHintTxt.text = $"钻石不足（需 {cost} 钻，当前 {SaveManager.Data.gems} 钻）！可通过球星之路获取钻石。";
                _infoHintTxt.color = Phase1UIHelper.ColGold;
                return;
            }
            int idx = _inspectingSlotIndex;
            CloseInfoModal();
            if (RankProgressionService.TryOpenSlotChest(idx, useGems: true, out var res))
                ShowBagReveal(res, null);
        }

        private void BuildInfoModal()
        {
            _infoCanvas = Phase1UIHelper.CreateOverlayCanvas("ChestInfoModalCanvas", 70, out _);
            var dim = Phase1UIHelper.CreatePanel(_infoCanvas.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
            Phase1UIHelper.StretchFull(dim.rectTransform);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseInfoModal);

            var card = Phase1UIHelper.CreatePanel(dim.transform, "Card", Phase1UIHelper.ColNavyPanel);
            var crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(860f, 920f);
            card.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColCyan;

            var closeBtn = Phase1UIHelper.CreateButton(card.transform, "CloseBtn", "✕", _font, 36, Phase1UIHelper.ColRed, out _, out _, CloseInfoModal);
            var clrt = (RectTransform)closeBtn.transform;
            clrt.anchorMin = clrt.anchorMax = new Vector2(1f, 1f);
            clrt.pivot = new Vector2(1f, 1f);
            clrt.anchoredPosition = new Vector2(-22f, -22f);
            clrt.sizeDelta = new Vector2(76f, 76f);

            var bagSlot = new GameObject("BagSlot", typeof(RectTransform));
            bagSlot.transform.SetParent(card.transform, false);
            var bsrt = bagSlot.GetComponent<RectTransform>();
            bsrt.anchorMin = bsrt.anchorMax = new Vector2(0.5f, 1f);
            bsrt.anchoredPosition = new Vector2(0f, -150f);
            bsrt.sizeDelta = new Vector2(200f, 200f);
            _infoBagSlot = bagSlot.transform;

            _infoTitleTxt = Phase1UIHelper.CreateText(card.transform, "Title", "史诗礼盒", _font, 46, Phase1UIHelper.ColPurple, TextAnchor.MiddleCenter, true);
            _infoTitleTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.68f);
            _infoTitleTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.76f);
            _infoTitleTxt.rectTransform.offsetMin = _infoTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _infoTimerTxt = Phase1UIHelper.CreateText(card.transform, "Timer", "", _font, 32, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _infoTimerTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.60f);
            _infoTimerTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.68f);
            _infoTimerTxt.rectTransform.offsetMin = _infoTimerTxt.rectTransform.offsetMax = Vector2.zero;

            _infoRangeTxt = Phase1UIHelper.CreateText(card.transform, "Range", "", _font, 30, Color.white, TextAnchor.MiddleCenter);
            _infoRangeTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.41f);
            _infoRangeTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.60f);
            _infoRangeTxt.rectTransform.offsetMin = _infoRangeTxt.rectTransform.offsetMax = Vector2.zero;

            // Featured 3 Epic characters preview row (Naya / Germain / Splinter)
            var epicRow = Phase1UIHelper.CreatePanel(card.transform, "EpicFeaturedRow", new Color(0.16f, 0.12f, 0.28f, 0.92f));
            var errt = epicRow.rectTransform;
            errt.anchorMin = new Vector2(0.08f, 0.24f);
            errt.anchorMax = new Vector2(0.92f, 0.40f);
            errt.offsetMin = errt.offsetMax = Vector2.zero;
            _infoEpicPreviewRow = epicRow.gameObject;

            var epTitle = Phase1UIHelper.CreateText(epicRow.transform, "Lbl", "可掉落史诗角色：", _font, 24, Phase1UIHelper.ColMuted, TextAnchor.MiddleLeft);
            epTitle.rectTransform.anchorMin = new Vector2(0.03f, 0f);
            epTitle.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            epTitle.rectTransform.offsetMin = epTitle.rectTransform.offsetMax = Vector2.zero;

            string[] epicIds = { "character_naya", "character_germain", "character_splinter" };
            string[] epicNames = { "娜雅", "热尔曼", "斯普林特" };
            for (int i = 0; i < 3; i++)
            {
                float xMin = 0.37f + i * 0.20f;
                var cell = new GameObject("Epic_" + i, typeof(RectTransform));
                cell.transform.SetParent(epicRow.transform, false);
                var cellRt = cell.GetComponent<RectTransform>();
                cellRt.anchorMin = new Vector2(xMin, 0.08f);
                cellRt.anchorMax = new Vector2(xMin + 0.18f, 0.92f);
                cellRt.offsetMin = cellRt.offsetMax = Vector2.zero;

                var icoBg = Phase1UIHelper.CreatePanel(cell.transform, "IcoBg", Phase1UIHelper.ColPurple);
                icoBg.rectTransform.anchorMin = new Vector2(0.5f, 0.34f);
                icoBg.rectTransform.anchorMax = new Vector2(0.5f, 0.96f);
                icoBg.rectTransform.sizeDelta = new Vector2(82f, 0f);
                var icoGo = new GameObject("Ico", typeof(RectTransform), typeof(Image));
                icoGo.transform.SetParent(icoBg.transform, false);
                var img = icoGo.GetComponent<Image>();
                img.sprite = _reg?.GetCharacterIconById(epicIds[i]);
                img.preserveAspect = true;
                Phase1UIHelper.StretchFull(img.rectTransform);
                img.rectTransform.offsetMin = new Vector2(4f, 4f);
                img.rectTransform.offsetMax = new Vector2(-4f, -4f);

                var nm = Phase1UIHelper.CreateText(cell.transform, "Name", epicNames[i], _font, 22, Color.white, TextAnchor.MiddleCenter);
                nm.rectTransform.anchorMin = new Vector2(0f, 0f);
                nm.rectTransform.anchorMax = new Vector2(1f, 0.32f);
                nm.rectTransform.offsetMin = nm.rectTransform.offsetMax = Vector2.zero;
            }

            _infoHintTxt = Phase1UIHelper.CreateText(card.transform, "Hint", "", _font, 25, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter);
            _infoHintTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.14f);
            _infoHintTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.23f);
            _infoHintTxt.rectTransform.offsetMin = _infoHintTxt.rectTransform.offsetMax = Vector2.zero;

            _infoGemBtn = Phase1UIHelper.CreateButton(card.transform, "GemOpenBtn", "40 钻石 · 立即开启", _font, 32, Phase1UIHelper.ColGreen, out _infoGemBtnImg, out _infoGemBtnTxt, HandleGemInstantOpenClicked);
            var gbrt = (RectTransform)_infoGemBtn.transform;
            gbrt.anchorMin = gbrt.anchorMax = new Vector2(0.5f, 0f);
            gbrt.pivot = new Vector2(0.5f, 0f);
            gbrt.anchoredPosition = new Vector2(0f, 34f);
            gbrt.sizeDelta = new Vector2(480f, 88f);

            _infoCanvas.SetActive(false);
        }

        // ==================== 2. Full Chest Slots Warning ====================

        public void ShowFullSlotsWarning(Action onContinueMatch)
        {
            _onContinueDespiteFull = onContinueMatch;
            if (_fullCanvas != null) _fullCanvas.SetActive(true);
        }

        private void BuildFullSlotsModal()
        {
            _fullCanvas = Phase1UIHelper.CreateOverlayCanvas("FullSlotsWarningCanvas", 72, out _);
            var dim = Phase1UIHelper.CreatePanel(_fullCanvas.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
            Phase1UIHelper.StretchFull(dim.rectTransform);

            var card = Phase1UIHelper.CreatePanel(dim.transform, "Card", Phase1UIHelper.ColNavyPanel);
            var crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(820f, 520f);
            card.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColOrange;

            var title = Phase1UIHelper.CreateText(card.transform, "Title", "礼盒槽已满", _font, 44, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0.72f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.90f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            var body = Phase1UIHelper.CreateText(card.transform, "Body",
                "主页底部 4 个礼盒槽已全部占满。\n继续比赛胜利仍可正常获得奖杯与金币，但本局不会掉落新礼盒。",
                _font, 30, Color.white, TextAnchor.MiddleCenter);
            body.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            body.rectTransform.anchorMax = new Vector2(0.92f, 0.70f);
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;

            var openBoxBtn = Phase1UIHelper.CreateButton(card.transform, "GoOpenBtn", "先去开箱", _font, 32, Phase1UIHelper.ColBlue, out _, out _, () =>
            {
                _fullCanvas.SetActive(false);
            });
            var obrt = (RectTransform)openBoxBtn.transform;
            obrt.anchorMin = new Vector2(0.08f, 0.08f);
            obrt.anchorMax = new Vector2(0.47f, 0.26f);
            obrt.offsetMin = obrt.offsetMax = Vector2.zero;

            var contBtn = Phase1UIHelper.CreateButton(card.transform, "ContinueBtn", "继续开赛", _font, 32, Phase1UIHelper.ColGreen, out _, out _, () =>
            {
                _fullCanvas.SetActive(false);
                var cb = _onContinueDespiteFull;
                _onContinueDespiteFull = null;
                cb?.Invoke();
            });
            var cbrt = (RectTransform)contBtn.transform;
            cbrt.anchorMin = new Vector2(0.53f, 0.08f);
            cbrt.anchorMax = new Vector2(0.92f, 0.26f);
            cbrt.offsetMin = cbrt.offsetMax = Vector2.zero;

            _fullCanvas.SetActive(false);
        }

        // ==================== 3. Bag_Reveal Card-by-Card Flip ====================

        public void ShowBagReveal(ChestOpenResult result, Action onFinished)
        {
            if (result == null) { onFinished?.Invoke(); return; }
            _currentReveal = result;
            _onRevealFinished = onFinished;
            _revealedCount = 0;
            _cardViews.Clear();

            // Refresh background variant by chest tier
            for (int i = _revealBgHolder.childCount - 1; i >= 0; i--)
                Destroy(_revealBgHolder.GetChild(i).gameObject);
            string bgVariant = result.chestId == "chest_legend" ? "BG Legendary"
                : (result.chestId == "chest_epic" ? "BG Epic"
                    : (result.chestId == "chest_rare" ? "BG Rare" : "BG Basic"));
            _revealBgScroller = Phase1UIHelper.TryMountOriginalUniversalBG(_revealBgHolder, _reg?.bagRevealPrefab, bgVariant);

            for (int i = _revealBagSlot.childCount - 1; i >= 0; i--)
                Destroy(_revealBagSlot.GetChild(i).gameObject);
            var bagPrefab = _reg?.GetBagRendererPrefab(result.chestId);
            if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _revealBagSlot, 0.56f);

            _revealTitleTxt.text = $"开启 {result.displayName}";
            _revealTitleTxt.color = Phase1UIHelper.GetChestColor(result.chestId);
            _revealHintTxt.text = "点击卡片逐张翻牌，或点击右上角「全部翻开」";
            _revealAllBtn.gameObject.SetActive(true);
            _revealBottomBar.SetActive(false);

            for (int i = _revealCardsRow.childCount - 1; i >= 0; i--)
                Destroy(_revealCardsRow.GetChild(i).gameObject);

            // Card 0: Coins stack
            CreateCoinRevealCard(result.baseCoins);
            // Cards 1..N: Character shard stacks (already sorted ascending so climax rarity is last)
            for (int i = 0; i < result.shardStacks.Count; i++)
                CreateShardRevealCard(result.shardStacks[i]);

            _revealCanvas.SetActive(true);
            _match?.audioManager?.Play(GameSound.Bag_Appear);
        }

        private void CreateCoinRevealCard(int coins)
        {
            var view = CreateBaseRevealCard(true, ItemRarity.Common, Phase1UIHelper.ColGold, out Transform face);

            if (_reg?.coinIconSprite != null)
            {
                var icoGo = new GameObject("CoinIco", typeof(RectTransform), typeof(Image));
                icoGo.transform.SetParent(face, false);
                var img = icoGo.GetComponent<Image>();
                img.sprite = _reg.coinIconSprite;
                img.preserveAspect = true;
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.2f, 0.42f);
                rt.anchorMax = new Vector2(0.8f, 0.86f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }

            var valTxt = Phase1UIHelper.CreateText(face, "Val", $"+{Phase1UIHelper.FormatNumber(coins)}", _font, 36, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            valTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.22f);
            valTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.42f);
            valTxt.rectTransform.offsetMin = valTxt.rectTransform.offsetMax = Vector2.zero;

            var subTxt = Phase1UIHelper.CreateText(face, "Sub", "金币", _font, 26, Color.white, TextAnchor.MiddleCenter);
            subTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.06f);
            subTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.22f);
            subTxt.rectTransform.offsetMin = subTxt.rectTransform.offsetMax = Vector2.zero;

            _cardViews.Add(view);
        }

        private void CreateShardRevealCard(ChestShardRevealItem item)
        {
            Color rCol = CharacterSkinCatalog.GetRarityColor(item.rarity);
            var view = CreateBaseRevealCard(false, item.rarity, rCol, out Transform face);

            // Portrait
            var pFrame = Phase1UIHelper.CreatePanel(face, "PortraitFrame", rCol);
            pFrame.rectTransform.anchorMin = new Vector2(0.16f, 0.46f);
            pFrame.rectTransform.anchorMax = new Vector2(0.84f, 0.90f);
            pFrame.rectTransform.offsetMin = pFrame.rectTransform.offsetMax = Vector2.zero;

            var pImgGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pImgGo.transform.SetParent(pFrame.transform, false);
            var pImg = pImgGo.GetComponent<Image>();
            pImg.sprite = _reg?.GetCharacterIconById(item.charId);
            pImg.preserveAspect = true;
            Phase1UIHelper.StretchFull(pImg.rectTransform);
            pImg.rectTransform.offsetMin = new Vector2(5f, 5f);
            pImg.rectTransform.offsetMax = new Vector2(-5f, -5f);

            var nmTxt = Phase1UIHelper.CreateText(face, "Name", $"{item.chineseName} ×{item.totalRolledShards}", _font, 26, Color.white, TextAnchor.MiddleCenter, true);
            nmTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.30f);
            nmTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.45f);
            nmTxt.rectTransform.offsetMin = nmTxt.rectTransform.offsetMax = Vector2.zero;

            // Progress bar & overflow hint
            var barBg = Phase1UIHelper.CreatePanel(face, "BarBg", new Color(0.06f, 0.10f, 0.18f, 0.95f));
            barBg.rectTransform.anchorMin = new Vector2(0.08f, 0.19f);
            barBg.rectTransform.anchorMax = new Vector2(0.92f, 0.28f);
            barBg.rectTransform.offsetMin = barBg.rectTransform.offsetMax = Vector2.zero;

            float fillRatio = item.isMaxed ? 1f : (item.nextThreshold > 0 ? Mathf.Clamp01((float)item.shardsAfter / item.nextThreshold) : 1f);
            var barFill = Phase1UIHelper.CreatePanel(barBg.transform, "Fill", item.becameActionable ? Phase1UIHelper.ColGreen : rCol);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(fillRatio, 1f);
            barFill.rectTransform.offsetMin = barFill.rectTransform.offsetMax = Vector2.zero;

            string progLabel;
            if (item.overflowCoins > 0)
                progLabel = $"满级折算 +{item.overflowCoins}币";
            else if (item.becameActionable)
                progLabel = item.wasUnlockedBefore ? $"{item.shardsAfter}/{item.nextThreshold} 可升级!" : $"{item.shardsAfter}/{item.nextThreshold} 可解锁!";
            else if (item.isMaxed)
                progLabel = "已满级";
            else
                progLabel = $"{item.shardsBefore}→{item.shardsAfter}/{item.nextThreshold}";

            var progTxt = Phase1UIHelper.CreateText(face, "ProgTxt", progLabel, _font, 21,
                item.becameActionable ? Phase1UIHelper.ColGreen : (item.overflowCoins > 0 ? Phase1UIHelper.ColGold : Phase1UIHelper.ColCyan),
                TextAnchor.MiddleCenter, true);
            progTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
            progTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.18f);
            progTxt.rectTransform.offsetMin = progTxt.rectTransform.offsetMax = Vector2.zero;

            _cardViews.Add(view);
        }

        private RevealCardView CreateBaseRevealCard(bool isCoin, ItemRarity rarity, Color borderCol, out Transform faceRoot)
        {
            var cardGo = new GameObject("RevealCard", typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(_revealCardsRow, false);
            var cardBg = cardGo.GetComponent<Image>();
            cardBg.color = Phase1UIHelper.ColCardSurface;
            var ol = cardGo.AddComponent<Outline>();
            ol.effectColor = borderCol;
            ol.effectDistance = new Vector2(4f, -4f);

            var faceGo = new GameObject("Face", typeof(RectTransform));
            faceGo.transform.SetParent(cardGo.transform, false);
            Phase1UIHelper.StretchFull(faceGo.GetComponent<RectTransform>());
            faceGo.SetActive(false);
            faceRoot = faceGo.transform;

            var coverImg = Phase1UIHelper.CreatePanel(cardGo.transform, "Cover", new Color(0.14f, 0.24f, 0.44f, 1f));
            Phase1UIHelper.StretchFull(coverImg.rectTransform);
            var qTxt = Phase1UIHelper.CreateText(coverImg.transform, "Q", "点击翻开", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(qTxt.rectTransform);

            var view = new RevealCardView
            {
                revealed = false,
                isCoinCard = isCoin,
                rarity = rarity,
                coverObj = coverImg.gameObject,
                faceObj = faceGo,
                btn = cardGo.GetComponent<Button>()
            };
            view.btn.targetGraphic = cardBg;
            view.btn.onClick.AddListener(() => RevealSingleCard(view));
            return view;
        }

        private void RevealSingleCard(RevealCardView view)
        {
            if (view == null || view.revealed) return;
            view.revealed = true;
            view.coverObj.SetActive(false);
            view.faceObj.SetActive(true);
            _revealedCount++;

            // Play authentic original Bag_ItemLvl1..5 SFX by rarity!
            GameSound sfx = view.isCoinCard ? GameSound.Bag_ItemLvl1
                : (view.rarity == ItemRarity.Mythical ? GameSound.Bag_ItemLvl5
                    : (view.rarity == ItemRarity.Legendary ? GameSound.Bag_ItemLvl4
                        : (view.rarity == ItemRarity.Epic ? GameSound.Bag_ItemLvl3
                            : (view.rarity == ItemRarity.Rare ? GameSound.Bag_ItemLvl2 : GameSound.Bag_ItemLvl1))));
            _match?.audioManager?.Play(sfx);

            if (_revealedCount >= _cardViews.Count)
                OnAllCardsRevealed();
        }

        private void RevealAllCards()
        {
            for (int i = 0; i < _cardViews.Count; i++)
                if (!_cardViews[i].revealed)
                    RevealSingleCard(_cardViews[i]);
        }

        private void OnAllCardsRevealed()
        {
            _revealAllBtn.gameObject.SetActive(false);
            _revealHintTxt.text = _currentReveal.overflowCoinsTotal > 0
                ? $"全部奖励已自动入账（含满级碎片折算 +{_currentReveal.overflowCoinsTotal} 金币）"
                : "全部奖励已自动入账！";
            _revealBottomBar.SetActive(true);

            bool hasActionable = !string.IsNullOrEmpty(_currentReveal.actionableCharId);
            _revealUpgradeBtn.gameObject.SetActive(hasActionable);
            if (hasActionable)
            {
                var c = RankConfigDatabase.GetCharacter(_currentReveal.actionableCharId);
                var p = SaveManager.GetCharacterProgress(_currentReveal.actionableCharId);
                string verb = (p != null && p.unlocked) ? "立即升级" : "立即解锁";
                _revealUpgradeBtnTxt.text = $"{verb} {c?.chineseName}";
            }
        }

        private void FinishReveal(bool jumpToCharacter)
        {
            string targetChar = _currentReveal?.actionableCharId;
            var cb = _onRevealFinished;
            _onRevealFinished = null;
            _currentReveal = null;
            _revealCanvas.SetActive(false);
            _match?.audioManager?.Play(GameSound.Bag_Disappear);

            if (jumpToCharacter && !string.IsNullOrEmpty(targetChar))
                OnNavigateToCharacterUpgrade?.Invoke(targetChar);
            else
                cb?.Invoke();
        }

        private void BuildRevealModal()
        {
            _revealCanvas = Phase1UIHelper.CreateOverlayCanvas("BagRevealCanvas", 80, out _);
            var fallback = Phase1UIHelper.CreatePanel(_revealCanvas.transform, "FallbackBG", Phase1UIHelper.ColNavyDark);
            Phase1UIHelper.StretchFull(fallback.rectTransform);

            var bgHolder = new GameObject("BgHolder", typeof(RectTransform));
            bgHolder.transform.SetParent(_revealCanvas.transform, false);
            Phase1UIHelper.StretchFull(bgHolder.GetComponent<RectTransform>());
            _revealBgHolder = bgHolder.transform;

            _revealAllBtn = Phase1UIHelper.CreateButton(_revealCanvas.transform, "RevealAllBtn", "全部翻开", _font, 28, Phase1UIHelper.ColBlue, out _, out _, RevealAllCards);
            var rart = (RectTransform)_revealAllBtn.transform;
            rart.anchorMin = rart.anchorMax = new Vector2(1f, 1f);
            rart.pivot = new Vector2(1f, 1f);
            rart.anchoredPosition = new Vector2(-32f, -38f);
            rart.sizeDelta = new Vector2(210f, 76f);

            var bagSlot = new GameObject("BagSlot", typeof(RectTransform));
            bagSlot.transform.SetParent(_revealCanvas.transform, false);
            var bsrt = bagSlot.GetComponent<RectTransform>();
            bsrt.anchorMin = bsrt.anchorMax = new Vector2(0.5f, 1f);
            bsrt.anchoredPosition = new Vector2(0f, -240f);
            bsrt.sizeDelta = new Vector2(240f, 240f);
            _revealBagSlot = bagSlot.transform;

            _revealTitleTxt = Phase1UIHelper.CreateText(_revealCanvas.transform, "Title", "开启礼盒", _font, 50, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _revealTitleTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.72f);
            _revealTitleTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.80f);
            _revealTitleTxt.rectTransform.offsetMin = _revealTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _revealHintTxt = Phase1UIHelper.CreateText(_revealCanvas.transform, "Hint", "", _font, 28, Color.white, TextAnchor.MiddleCenter, true);
            _revealHintTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.65f);
            _revealHintTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.71f);
            _revealHintTxt.rectTransform.offsetMin = _revealHintTxt.rectTransform.offsetMax = Vector2.zero;

            // Cards horizontal container
            var cardsGo = new GameObject("CardsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            cardsGo.transform.SetParent(_revealCanvas.transform, false);
            var crt = cardsGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.04f, 0.27f);
            crt.anchorMax = new Vector2(0.96f, 0.61f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            var hlg = cardsGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.padding = new RectOffset(10, 10, 10, 10);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            _revealCardsRow = cardsGo.transform;

            // Bottom buttons
            var botGo = new GameObject("BottomBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            botGo.transform.SetParent(_revealCanvas.transform, false);
            var brt = botGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.08f, 0.08f);
            brt.anchorMax = new Vector2(0.92f, 0.17f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var bhlg = botGo.GetComponent<HorizontalLayoutGroup>();
            bhlg.spacing = 24f;
            bhlg.childControlWidth = true;
            bhlg.childControlHeight = true;
            bhlg.childForceExpandWidth = true;
            bhlg.childForceExpandHeight = true;
            _revealBottomBar = botGo;

            _revealUpgradeBtn = Phase1UIHelper.CreateButton(botGo.transform, "UpgradeBtn", "立即升级", _font, 34, Phase1UIHelper.ColGreen, out _, out _revealUpgradeBtnTxt, () => FinishReveal(true));
            _revealAcceptBtn = Phase1UIHelper.CreateButton(botGo.transform, "AcceptBtn", "收下", _font, 34, Phase1UIHelper.ColBlue, out _, out _, () => FinishReveal(false));

            _revealCanvas.SetActive(false);
        }
    }
}
