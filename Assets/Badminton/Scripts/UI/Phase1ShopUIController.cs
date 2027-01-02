using System;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Phase 1 Streamlined Shop (pure gem sink, hides all IAP/VIP/NoAds):
    /// - Shelf 1: High-tier instant-open chests (Legendary 300 gems exclusive + Epic 120 gems, do not use 4 slots)
    /// - Shelf 2: Daily 3-slot character shard offers (refreshed daily yyyyMMdd, no Mythical, filters maxed chars)
    /// </summary>
    public class Phase1ShopUIController : MonoBehaviour
    {
        public event Action OnClosed;
        public event Action<ChestOpenResult> OnChestPurchased;

        public bool IsOpen { get; private set; }

        private Font _font;
        private OriginalBattleUIRegistry _reg;
        private GameObject _canvasRoot;
        private RawImage _bgScroller;

        private Text _coinsTxt;
        private Text _gemsTxt;
        private Text _toastTxt;
        private float _toastTimer;

        private Text _dailyHeaderTxt;
        private Transform _dailyRow;
        private Button _buyLegendBtn;
        private Image _buyLegendBg;
        private Button _buyEpicBtn;
        private Image _buyEpicBg;

        public void Initialize(Font font)
        {
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();
            BuildUI();
            _canvasRoot.SetActive(false);
            SaveManager.OnSaveChanged += RefreshIfOpen;
        }

        private void OnDestroy()
        {
            SaveManager.OnSaveChanged -= RefreshIfOpen;
            if (_canvasRoot != null) Destroy(_canvasRoot);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (_bgScroller != null)
            {
                Rect uv = _bgScroller.uvRect;
                uv.x = (uv.x + Time.unscaledDeltaTime * 0.03f) % 1f;
                uv.y = (uv.y + Time.unscaledDeltaTime * 0.02f) % 1f;
                _bgScroller.uvRect = uv;
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastTxt != null) _toastTxt.text = "";
            }
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Open()
        {
            if (_canvasRoot == null) return;
            RankProgressionService.EnsureDailyShopRefreshed();
            IsOpen = true;
            _canvasRoot.SetActive(true);
            RefreshUI();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
            OnClosed?.Invoke();
        }

        private void RefreshIfOpen()
        {
            if (IsOpen) RefreshUI();
        }

        private void ShowToast(string msg)
        {
            if (_toastTxt != null) _toastTxt.text = msg;
            _toastTimer = 2.4f;
        }

        private void RefreshUI()
        {
            RankProgressionService.EnsureDailyShopRefreshed();
            var d = SaveManager.Data;
            _coinsTxt.text = $"金币 {Phase1UIHelper.FormatNumber(d.coins)}";
            _gemsTxt.text = $"钻石 {Phase1UIHelper.FormatNumber(d.gems)}";

            _buyLegendBg.color = d.gems >= 300 ? Phase1UIHelper.ColGold : Phase1UIHelper.ColDisabled;
            _buyEpicBg.color = d.gems >= 120 ? Phase1UIHelper.ColPurple : Phase1UIHelper.ColDisabled;

            _dailyHeaderTxt.text = $"每日角色碎片精选（{d.dailyShopDateKey} · 00:00 刷新 · 每格限购 1 次）";

            for (int i = _dailyRow.childCount - 1; i >= 0; i--)
                Destroy(_dailyRow.GetChild(i).gameObject);

            var offers = d.dailyShardOffers;
            if (offers == null || offers.Count == 0)
            {
                var empty = Phase1UIHelper.CreateText(_dailyRow, "Empty", "所有可刷新角色均已满级！", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter);
                Phase1UIHelper.AddLayoutSize(empty.gameObject, flexW: 1f);
                return;
            }

            for (int i = 0; i < offers.Count; i++)
                CreateDailyOfferCard(i, offers[i], d.gems);
        }

        private void CreateDailyOfferCard(int idx, DailyShardOffer offer, int playerGems)
        {
            var c = RankConfigDatabase.GetCharacter(offer.charId);
            Color rCol = c != null ? CharacterSkinCatalog.GetRarityColor(c.RarityEnum) : Phase1UIHelper.ColBlue;

            var card = Phase1UIHelper.CreatePanel(_dailyRow, "Offer_" + idx, offer.purchased ? new Color(0.12f, 0.14f, 0.20f, 0.92f) : Phase1UIHelper.ColCardSurface);
            card.gameObject.AddComponent<Outline>().effectColor = offer.purchased ? Phase1UIHelper.ColDisabled : rCol;

            var tag = Phase1UIHelper.CreateText(card.transform, "Rarity", c?.rarityLabel ?? "普通", _font, 24, rCol, TextAnchor.MiddleCenter, true);
            tag.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            tag.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            tag.rectTransform.offsetMin = tag.rectTransform.offsetMax = Vector2.zero;

            var pFrame = Phase1UIHelper.CreatePanel(card.transform, "PFrame", rCol);
            pFrame.rectTransform.anchorMin = new Vector2(0.16f, 0.48f);
            pFrame.rectTransform.anchorMax = new Vector2(0.84f, 0.83f);
            pFrame.rectTransform.offsetMin = pFrame.rectTransform.offsetMax = Vector2.zero;
            var pImgGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pImgGo.transform.SetParent(pFrame.transform, false);
            var pImg = pImgGo.GetComponent<Image>();
            pImg.sprite = _reg?.GetCharacterIconById(offer.charId);
            pImg.preserveAspect = true;
            if (offer.purchased) pImg.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
            Phase1UIHelper.StretchFull(pImg.rectTransform);
            pImg.rectTransform.offsetMin = new Vector2(5f, 5f);
            pImg.rectTransform.offsetMax = new Vector2(-5f, -5f);

            var nm = Phase1UIHelper.CreateText(card.transform, "Name", $"{c?.chineseName} ×{offer.qty}", _font, 28, Color.white, TextAnchor.MiddleCenter, true);
            nm.rectTransform.anchorMin = new Vector2(0.04f, 0.34f);
            nm.rectTransform.anchorMax = new Vector2(0.96f, 0.47f);
            nm.rectTransform.offsetMin = nm.rectTransform.offsetMax = Vector2.zero;

            var prog = SaveManager.GetCharacterProgress(offer.charId);
            string ownNote = (prog != null && prog.unlocked) ? $"已有 Lv.{prog.level} · {prog.shards}片" : $"未解锁 · {prog?.shards ?? 0}/{c?.unlockShards ?? 0}片";
            var ownTxt = Phase1UIHelper.CreateText(card.transform, "Own", ownNote, _font, 22, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter);
            ownTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.23f);
            ownTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.34f);
            ownTxt.rectTransform.offsetMin = ownTxt.rectTransform.offsetMax = Vector2.zero;

            string btnLbl = offer.purchased ? "已售罄" : $"{offer.gemCost} 钻石";
            Color btnCol = offer.purchased ? Phase1UIHelper.ColDisabled : (playerGems >= offer.gemCost ? Phase1UIHelper.ColGreen : Phase1UIHelper.ColOrange);
            int captureIdx = idx;
            var btn = Phase1UIHelper.CreateButton(card.transform, "BuyBtn", btnLbl, _font, 28, btnCol, out _, out _, () =>
            {
                if (offer.purchased) return;
                if (SaveManager.Data.gems < offer.gemCost)
                {
                    ShowToast($"钻石不足（需 {offer.gemCost} 钻），冲刺球星之路可获取大量钻石！");
                    return;
                }
                if (RankProgressionService.TryBuyDailyShardOffer(captureIdx))
                {
                    ShowToast($"购买成功！获得 {c?.chineseName} 碎片 ×{offer.qty}");
                    RefreshUI();
                }
            });
            btn.interactable = !offer.purchased;
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = new Vector2(0.08f, 0.04f);
            brt.anchorMax = new Vector2(0.92f, 0.21f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
        }

        private void HandleBuyChest(string chestId, int gemCost)
        {
            if (SaveManager.Data.gems < gemCost)
            {
                ShowToast($"钻石不足（需 {gemCost} 钻），冲刺球星之路可免费获取钻石！");
                return;
            }
            if (RankProgressionService.TryBuyShopChest(chestId, out var res))
            {
                RefreshUI();
                OnChestPurchased?.Invoke(res);
            }
        }

        private void BuildUI()
        {
            _canvasRoot = Phase1UIHelper.CreateOverlayCanvas("Phase1ShopCanvas", 42, out _);
            var fallback = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "FallbackBG", Phase1UIHelper.ColNavyDark);
            Phase1UIHelper.StretchFull(fallback.rectTransform);
            _bgScroller = Phase1UIHelper.TryMountOriginalUniversalBG(_canvasRoot.transform, _reg?.trophyRoadPrefab, "BG Store");

            // Top Header
            var header = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "Header", new Color(0.05f, 0.10f, 0.20f, 0.96f));
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(0f, 148f);

            var backBtn = Phase1UIHelper.CreateButton(header.transform, "BackBtn", "← 返回", _font, 32, Phase1UIHelper.ColBlue, out _, out _, Close);
            var brt = (RectTransform)backBtn.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(28f, 0f);
            brt.sizeDelta = new Vector2(176f, 80f);

            var title = Phase1UIHelper.CreateText(header.transform, "Title", "商城", _font, 48, Color.white, TextAnchor.MiddleLeft, true);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            title.rectTransform.offsetMin = new Vector2(226f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;

            _coinsTxt = Phase1UIHelper.CreateText(header.transform, "Coins", "金币 0", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleRight, true);
            _coinsTxt.rectTransform.anchorMin = new Vector2(0.45f, 0.5f);
            _coinsTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            _coinsTxt.rectTransform.offsetMin = _coinsTxt.rectTransform.offsetMax = Vector2.zero;

            _gemsTxt = Phase1UIHelper.CreateText(header.transform, "Gems", "钻石 0", _font, 30, Phase1UIHelper.ColCyan, TextAnchor.MiddleRight, true);
            _gemsTxt.rectTransform.anchorMin = new Vector2(0.45f, 0.05f);
            _gemsTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.5f);
            _gemsTxt.rectTransform.offsetMin = _gemsTxt.rectTransform.offsetMax = Vector2.zero;

            // Shelf 1 Header: High-tier Chests
            var s1Title = Phase1UIHelper.CreateText(_canvasRoot.transform, "Shelf1Title", "高阶礼盒（购买即开 · 不占主页 4 槽）", _font, 34, Phase1UIHelper.ColGold, TextAnchor.MiddleLeft, true);
            s1Title.rectTransform.anchorMin = new Vector2(0.05f, 0.85f);
            s1Title.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
            s1Title.rectTransform.offsetMin = s1Title.rectTransform.offsetMax = Vector2.zero;

            var chestRow = new GameObject("ChestRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            chestRow.transform.SetParent(_canvasRoot.transform, false);
            var crrt = chestRow.GetComponent<RectTransform>();
            crrt.anchorMin = new Vector2(0.05f, 0.51f);
            crrt.anchorMax = new Vector2(0.95f, 0.84f);
            crrt.offsetMin = crrt.offsetMax = Vector2.zero;
            var chlg = chestRow.GetComponent<HorizontalLayoutGroup>();
            chlg.spacing = 24f;
            chlg.childControlWidth = true;
            chlg.childControlHeight = true;
            chlg.childForceExpandWidth = true;
            chlg.childForceExpandHeight = true;

            BuildShopChestCard(chestRow.transform, "chest_legend", "传说礼盒", "商城独占 · 必含传说/神话",
                "金币 800~1,200\n碎片 18~25 片（压轴金光）", 300, Phase1UIHelper.ColGold, out _buyLegendBtn, out _buyLegendBg);
            BuildShopChestCard(chestRow.transform, "chest_epic", "史诗礼盒", "高性价比 · 必含史诗",
                "金币 350~550\n碎片 10~15 片（压轴紫光）", 120, Phase1UIHelper.ColPurple, out _buyEpicBtn, out _buyEpicBg);

            // Shelf 2 Header: Daily Shards
            _dailyHeaderTxt = Phase1UIHelper.CreateText(_canvasRoot.transform, "Shelf2Title", "每日角色碎片精选", _font, 32, Phase1UIHelper.ColCyan, TextAnchor.MiddleLeft, true);
            _dailyHeaderTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.43f);
            _dailyHeaderTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.49f);
            _dailyHeaderTxt.rectTransform.offsetMin = _dailyHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            var dailyGo = new GameObject("DailyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dailyGo.transform.SetParent(_canvasRoot.transform, false);
            var drrt = dailyGo.GetComponent<RectTransform>();
            drrt.anchorMin = new Vector2(0.05f, 0.11f);
            drrt.anchorMax = new Vector2(0.95f, 0.42f);
            drrt.offsetMin = drrt.offsetMax = Vector2.zero;
            var dhlg = dailyGo.GetComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 20f;
            dhlg.childControlWidth = true;
            dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true;
            dhlg.childForceExpandHeight = true;
            _dailyRow = dailyGo.transform;

            _toastTxt = Phase1UIHelper.CreateText(_canvasRoot.transform, "Toast", "", _font, 28, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _toastTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.03f);
            _toastTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.09f);
            _toastTxt.rectTransform.offsetMin = _toastTxt.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildShopChestCard(
            Transform parent, string chestId, string title, string badge, string desc, int gemCost, Color accent,
            out Button buyBtn, out Image buyBg)
        {
            var card = Phase1UIHelper.CreatePanel(parent, "Shop_" + chestId, Phase1UIHelper.ColCardSurface);
            card.gameObject.AddComponent<Outline>().effectColor = accent;

            var badgeTxt = Phase1UIHelper.CreateText(card.transform, "Badge", badge, _font, 23, accent, TextAnchor.MiddleCenter, true);
            badgeTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            badgeTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            badgeTxt.rectTransform.offsetMin = badgeTxt.rectTransform.offsetMax = Vector2.zero;

            var bagSlot = new GameObject("BagSlot", typeof(RectTransform));
            bagSlot.transform.SetParent(card.transform, false);
            var bsrt = bagSlot.GetComponent<RectTransform>();
            bsrt.anchorMin = new Vector2(0.5f, 0.56f);
            bsrt.anchorMax = new Vector2(0.5f, 0.84f);
            bsrt.sizeDelta = new Vector2(160f, 0f);
            var bagPrefab = _reg?.GetBagRendererPrefab(chestId);
            if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, bagSlot.transform, 0.44f);

            var titleTxt = Phase1UIHelper.CreateText(card.transform, "Title", title, _font, 36, Color.white, TextAnchor.MiddleCenter, true);
            titleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.43f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.54f);
            titleTxt.rectTransform.offsetMin = titleTxt.rectTransform.offsetMax = Vector2.zero;

            var descTxt = Phase1UIHelper.CreateText(card.transform, "Desc", desc, _font, 24, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter);
            descTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.23f);
            descTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.43f);
            descTxt.rectTransform.offsetMin = descTxt.rectTransform.offsetMax = Vector2.zero;

            buyBtn = Phase1UIHelper.CreateButton(card.transform, "BuyBtn", $"{gemCost} 钻石 · 立即开启", _font, 30, accent, out buyBg, out _, () => HandleBuyChest(chestId, gemCost));
            var brt = (RectTransform)buyBtn.transform;
            brt.anchorMin = new Vector2(0.08f, 0.05f);
            brt.anchorMax = new Vector2(0.92f, 0.20f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
        }
    }
}
