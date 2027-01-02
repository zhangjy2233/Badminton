using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Phase 1 Trophy Road (球星之路):
    /// - Pure 21 formal rank milestone cards (M01 40 -> M21 110,000) + 7 major-tier light dividers.
    /// - No scene unlock banners (Option A: 8 YM arenas switch silently by major tier).
    /// - No manual claim buttons: reached milestones (peakTrophies >= requiredTrophy) show green checkmark.
    /// - Info button (i) previews chest details / character preview / currency tooltip.
    /// - Pinned bottom anchor card displays current rank &amp; wins needed to next rank.
    /// </summary>
    public class TrophyRoadUIController : MonoBehaviour
    {
        public event Action OnClosed;
        public event Action<string> OnOpenChestPreview; // chestId (pure preview mode, no timer/gem button)

        public bool IsOpen { get; private set; }

        private Font _font;
        private OriginalBattleUIRegistry _reg;
        private GameObject _canvasRoot;
        private RawImage _bgScroller;
        private ScrollRect _scrollRect;
        private RectTransform _contentRt;

        // Bottom anchor card
        private Transform _anchorIconSlot;
        private Text _anchorTitleTxt;
        private Text _anchorSubTxt;
        private Text _headerTrophyTxt;

        // Lightweight preview overlay for Character / Coins / Gems nodes
        private GameObject _previewOverlay;
        private Text _previewTitle;
        private Text _previewBody;
        private Image _previewPortrait;
        private GameObject _previewPortraitFrame;

        private readonly List<RectTransform> _milestoneCardRts = new List<RectTransform>();
        private readonly List<int> _milestoneTrophies = new List<int>();

        public void Initialize(Font font)
        {
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();
            BuildUI();
            _canvasRoot.SetActive(false);
        }

        private void OnDestroy()
        {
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
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_previewOverlay != null && _previewOverlay.activeSelf)
                    _previewOverlay.SetActive(false);
                else
                    Close();
            }
        }

        public void Open()
        {
            if (_canvasRoot == null) return;
            IsOpen = true;
            _canvasRoot.SetActive(true);
            if (_previewOverlay != null) _previewOverlay.SetActive(false);
            RebuildList();
            ScrollToCurrentTrophies();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_previewOverlay != null) _previewOverlay.SetActive(false);
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
            OnClosed?.Invoke();
        }

        private void BuildUI()
        {
            _canvasRoot = Phase1UIHelper.CreateOverlayCanvas("TrophyRoadCanvas", 40, out _);

            // Background: clone authentic Universal BG from Cadre_Trophy_Road_new if available
            var baseBg = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "FallbackBG", Phase1UIHelper.ColNavyDark);
            Phase1UIHelper.StretchFull(baseBg.rectTransform);
            _bgScroller = Phase1UIHelper.TryMountOriginalUniversalBG(_canvasRoot.transform, _reg?.trophyRoadPrefab, "BG Basic");

            // Top Header (140px)
            var header = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "Header", new Color(0.05f, 0.10f, 0.20f, 0.96f));
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, 148f);

            var title = Phase1UIHelper.CreateText(header.transform, "Title", "球星之路", _font, 52, Color.white, TextAnchor.MiddleLeft, true);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(0.55f, 1f);
            trt.offsetMin = new Vector2(40f, 0f);
            trt.offsetMax = Vector2.zero;

            _headerTrophyTxt = Phase1UIHelper.CreateText(header.transform, "Trophies", "0 杯", _font, 36, Phase1UIHelper.ColGold, TextAnchor.MiddleRight, true);
            var ttrt = _headerTrophyTxt.rectTransform;
            ttrt.anchorMin = new Vector2(0.45f, 0f);
            ttrt.anchorMax = new Vector2(1f, 1f);
            ttrt.offsetMin = Vector2.zero;
            ttrt.offsetMax = new Vector2(-132f, 0f);

            var closeBtn = Phase1UIHelper.CreateButton(header.transform, "CloseBtn", "✕", _font, 40, Phase1UIHelper.ColRed, out _, out _, Close);
            var crt = (RectTransform)closeBtn.transform;
            crt.anchorMin = new Vector2(1f, 0.5f);
            crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = new Vector2(-28f, 0f);
            crt.sizeDelta = new Vector2(88f, 88f);

            // ScrollView body between Header (148px) and Bottom Anchor Card (210px)
            var scrollGo = new GameObject("ScrollBody", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(_canvasRoot.transform, false);
            var srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(0f, 210f);
            srt.offsetMax = new Vector2(0f, -148f);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

            _scrollRect = scrollGo.GetComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Elastic;
            _scrollRect.scrollSensitivity = 36f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _contentRt = contentGo.GetComponent<RectTransform>();
            _contentRt.anchorMin = new Vector2(0f, 1f);
            _contentRt.anchorMax = new Vector2(1f, 1f);
            _contentRt.pivot = new Vector2(0.5f, 1f);
            _contentRt.anchoredPosition = Vector2.zero;
            _contentRt.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 24, 36);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect.viewport = srt;
            _scrollRect.content = _contentRt;

            // Pinned Bottom Current Rank Anchor Card (210px)
            var bottom = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "BottomAnchorCard", new Color(0.06f, 0.12f, 0.24f, 0.98f));
            var brt = bottom.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(0f, 210f);

            var topBorder = Phase1UIHelper.CreatePanel(bottom.transform, "TopBorder", Phase1UIHelper.ColGold);
            var tbrt = topBorder.rectTransform;
            tbrt.anchorMin = new Vector2(0f, 1f);
            tbrt.anchorMax = new Vector2(1f, 1f);
            tbrt.pivot = new Vector2(0.5f, 1f);
            tbrt.sizeDelta = new Vector2(0f, 5f);

            var slotGo = new GameObject("LeagueIconSlot", typeof(RectTransform));
            slotGo.transform.SetParent(bottom.transform, false);
            var isrt = slotGo.GetComponent<RectTransform>();
            isrt.anchorMin = new Vector2(0f, 0.5f);
            isrt.anchorMax = new Vector2(0f, 0.5f);
            isrt.pivot = new Vector2(0.5f, 0.5f);
            isrt.anchoredPosition = new Vector2(104f, 0f);
            isrt.sizeDelta = new Vector2(128f, 128f);
            _anchorIconSlot = slotGo.transform;

            _anchorTitleTxt = Phase1UIHelper.CreateText(bottom.transform, "AnchorTitle", "当前段位：新秀（未定级）", _font, 36, Color.white, TextAnchor.MiddleLeft, true);
            var atrt = _anchorTitleTxt.rectTransform;
            atrt.anchorMin = new Vector2(0f, 0.5f);
            atrt.anchorMax = new Vector2(1f, 1f);
            atrt.offsetMin = new Vector2(190f, 6f);
            atrt.offsetMax = new Vector2(-36f, -14f);

            _anchorSubTxt = Phase1UIHelper.CreateText(bottom.transform, "AnchorSub", "距离下一段位还差 40 杯（约 7 胜）", _font, 28, Phase1UIHelper.ColCyan, TextAnchor.MiddleLeft);
            var asrt = _anchorSubTxt.rectTransform;
            asrt.anchorMin = new Vector2(0f, 0f);
            asrt.anchorMax = new Vector2(1f, 0.5f);
            asrt.offsetMin = new Vector2(190f, 18f);
            asrt.offsetMax = new Vector2(-36f, 0f);

            BuildPreviewOverlay();
        }

        private void BuildPreviewOverlay()
        {
            var dim = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "PreviewOverlay", new Color(0f, 0f, 0f, 0.68f));
            Phase1UIHelper.StretchFull(dim.rectTransform);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => _previewOverlay.SetActive(false));
            _previewOverlay = dim.gameObject;

            var card = Phase1UIHelper.CreatePanel(dim.transform, "Card", Phase1UIHelper.ColNavyPanel);
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(780f, 520f);
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = Phase1UIHelper.ColCyan;
            ol.effectDistance = new Vector2(3f, -3f);

            _previewPortraitFrame = Phase1UIHelper.CreatePanel(card.transform, "PortraitFrame", new Color(0.15f, 0.24f, 0.40f, 1f)).gameObject;
            var pfrt = _previewPortraitFrame.GetComponent<RectTransform>();
            pfrt.anchorMin = new Vector2(0.5f, 1f);
            pfrt.anchorMax = new Vector2(0.5f, 1f);
            pfrt.pivot = new Vector2(0.5f, 1f);
            pfrt.anchoredPosition = new Vector2(0f, -36f);
            pfrt.sizeDelta = new Vector2(148f, 148f);

            var pImgGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pImgGo.transform.SetParent(_previewPortraitFrame.transform, false);
            _previewPortrait = pImgGo.GetComponent<Image>();
            _previewPortrait.preserveAspect = true;
            Phase1UIHelper.StretchFull(_previewPortrait.rectTransform);
            _previewPortrait.rectTransform.offsetMin = new Vector2(10f, 10f);
            _previewPortrait.rectTransform.offsetMax = new Vector2(-10f, -10f);

            _previewTitle = Phase1UIHelper.CreateText(card.transform, "PreviewTitle", "", _font, 36, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            var ptrt = _previewTitle.rectTransform;
            ptrt.anchorMin = new Vector2(0.06f, 0.5f);
            ptrt.anchorMax = new Vector2(0.94f, 0.64f);
            ptrt.offsetMin = Vector2.zero;
            ptrt.offsetMax = Vector2.zero;

            _previewBody = Phase1UIHelper.CreateText(card.transform, "PreviewBody", "", _font, 28, Color.white, TextAnchor.UpperCenter);
            var pbrt = _previewBody.rectTransform;
            pbrt.anchorMin = new Vector2(0.08f, 0.18f);
            pbrt.anchorMax = new Vector2(0.92f, 0.49f);
            pbrt.offsetMin = Vector2.zero;
            pbrt.offsetMax = Vector2.zero;

            var okBtn = Phase1UIHelper.CreateButton(card.transform, "OkBtn", "知道了", _font, 30, Phase1UIHelper.ColBlue, out _, out _, () => _previewOverlay.SetActive(false));
            var ort = (RectTransform)okBtn.transform;
            ort.anchorMin = new Vector2(0.5f, 0f);
            ort.anchorMax = new Vector2(0.5f, 0f);
            ort.pivot = new Vector2(0.5f, 0f);
            ort.anchoredPosition = new Vector2(0f, 26f);
            ort.sizeDelta = new Vector2(260f, 72f);

            _previewOverlay.SetActive(false);
        }

        private void RebuildList()
        {
            for (int i = _contentRt.childCount - 1; i >= 0; i--)
                Destroy(_contentRt.GetChild(i).gameObject);
            _milestoneCardRts.Clear();
            _milestoneTrophies.Clear();

            var d = SaveManager.Data;
            var curRank = RankConfigDatabase.GetRankForTrophies(d.trophies);
            int majorFloor = RankConfigDatabase.GetMajorTierFloor(d.peakTrophies);

            _headerTrophyTxt.text = $"{Phase1UIHelper.FormatNumber(d.trophies)} 杯（最高 {Phase1UIHelper.FormatNumber(d.peakTrophies)}）";

            // Refresh bottom anchor card
            for (int i = _anchorIconSlot.childCount - 1; i >= 0; i--)
                Destroy(_anchorIconSlot.GetChild(i).gameObject);
            var badgePrefab = _reg?.GetLeagueIconPrefab(curRank != null ? curRank.majorTierIndex : 0);
            if (badgePrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(badgePrefab, _anchorIconSlot, 0.52f);

            _anchorTitleTxt.text = $"当前段位：{curRank?.displayName ?? "新秀"}  ·  大段锁底 {Phase1UIHelper.FormatNumber(majorFloor)} 杯";
            var nextM = RankConfigDatabase.GetNextMilestone(d.peakTrophies, out _);
            if (nextM == null)
            {
                _anchorSubTxt.text = "已达成全部 21 个球星之路段位里程碑（MAX）！";
            }
            else
            {
                int diff = Mathf.Max(0, nextM.requiredTrophy - d.trophies);
                int winBase = Mathf.Max(1, curRank != null ? curRank.winTrophyBase : 6);
                int approxWins = Mathf.CeilToInt((float)diff / winBase);
                _anchorSubTxt.text = $"距「{nextM.rankDisplayName}」还差 {Phase1UIHelper.FormatNumber(diff)} 杯（约 {approxWins} 胜）";
            }

            var milestones = RankConfigDatabase.Data.milestones;
            if (milestones == null) return;

            // Render in ascending order (M01 -> M21) with 7 major-tier light dividers
            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                var rank = RankConfigDatabase.GetRankById(m.rankId);

                if (m.isMajorTierStart && rank != null)
                    CreateMajorDivider(rank, m.topPercentText);

                var cardRt = CreateMilestoneCard(m, rank, d.peakTrophies >= m.requiredTrophy, curRank != null && curRank.rankId == m.rankId);
                _milestoneCardRts.Add(cardRt);
                _milestoneTrophies.Add(m.requiredTrophy);
            }
        }

        private void CreateMajorDivider(RankTierConfig rank, string topPercentText)
        {
            var bar = Phase1UIHelper.CreatePanel(_contentRt, "Divider_" + rank.majorTierName, new Color(0.16f, 0.28f, 0.48f, 0.92f));
            Phase1UIHelper.AddLayoutSize(bar.gameObject, prefH: 76f);

            var iconSlot = new GameObject("Badge", typeof(RectTransform));
            iconSlot.transform.SetParent(bar.transform, false);
            var irt = iconSlot.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.anchoredPosition = new Vector2(46f, 0f);
            irt.sizeDelta = new Vector2(60f, 60f);
            var badgePrefab = _reg?.GetLeagueIconPrefab(rank.majorTierIndex);
            if (badgePrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(badgePrefab, iconSlot.transform, 0.27f);

            string rightNote = string.IsNullOrEmpty(topPercentText) ? "" : $"  ·  {topPercentText}";
            var txt = Phase1UIHelper.CreateText(bar.transform, "Lbl",
                $"{rank.majorTierName}（永久锁底 {Phase1UIHelper.FormatNumber(rank.minTrophies)} 杯）{rightNote}",
                _font, 28, Phase1UIHelper.ColGold, TextAnchor.MiddleLeft, true);
            var trt = txt.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(92f, 0f);
            trt.offsetMax = new Vector2(-24f, 0f);
        }

        private RectTransform CreateMilestoneCard(TrophyMilestoneConfig m, RankTierConfig rank, bool reached, bool isCurrent)
        {
            Color cardBg = m.isEndReward
                ? new Color(0.32f, 0.16f, 0.06f, 0.96f)
                : (reached ? new Color(0.10f, 0.25f, 0.22f, 0.96f) : Phase1UIHelper.ColCardSurface);
            var card = Phase1UIHelper.CreatePanel(_contentRt, "Card_" + m.milestoneId, cardBg);
            Phase1UIHelper.AddLayoutSize(card.gameObject, prefH: m.isEndReward ? 168f : 140f);

            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = isCurrent ? Phase1UIHelper.ColGold : (reached ? Phase1UIHelper.ColGreen : new Color(0.22f, 0.34f, 0.54f, 0.9f));
            ol.effectDistance = isCurrent ? new Vector2(4f, -4f) : new Vector2(2f, -2f);

            // Fixed left column: Info (i) button
            var infoBtn = Phase1UIHelper.CreateButton(card.transform, "InfoBtn", "i", _font, 26, new Color(0.18f, 0.42f, 0.72f, 0.95f), out _, out _, () => HandlePreviewClicked(m));
            var ibrt = (RectTransform)infoBtn.transform;
            ibrt.anchorMin = new Vector2(0f, 0.5f);
            ibrt.anchorMax = new Vector2(0f, 0.5f);
            ibrt.anchoredPosition = new Vector2(42f, 0f);
            ibrt.sizeDelta = new Vector2(48f, 48f);

            // Fixed column 2: Trophy count
            var trophyTxt = Phase1UIHelper.CreateText(card.transform, "TrophyVal",
                $"{Phase1UIHelper.FormatNumber(m.requiredTrophy)}杯", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleRight, true);
            var ttrt = trophyTxt.rectTransform;
            ttrt.anchorMin = new Vector2(0f, 0f);
            ttrt.anchorMax = new Vector2(0f, 1f);
            ttrt.pivot = new Vector2(0f, 0.5f);
            ttrt.anchoredPosition = new Vector2(76f, 0f);
            ttrt.sizeDelta = new Vector2(158f, 0f);

            // Fixed column 3: Reward Icon (clickable for preview)
            var iconBtnGo = new GameObject("RewardIcon", typeof(RectTransform), typeof(Image), typeof(Button));
            iconBtnGo.transform.SetParent(card.transform, false);
            var iconRt = iconBtnGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(298f, 0f);
            iconRt.sizeDelta = new Vector2(100f, 100f);
            var iconBg = iconBtnGo.GetComponent<Image>();
            iconBg.color = GetRewardIconFrameColor(m);
            var iconBtn = iconBtnGo.GetComponent<Button>();
            iconBtn.targetGraphic = iconBg;
            iconBtn.OnGameClick(() => HandlePreviewClicked(m));
            PopulateRewardIcon(iconBtnGo.transform, m);

            // Column 4: Rank title + Reward label
            var titleTxt = Phase1UIHelper.CreateText(card.transform, "RankTitle",
                $"{m.rankDisplayName}{(isCurrent ? "  [当前]" : "")}", _font, 32, Color.white, TextAnchor.MiddleLeft, true);
            var rtrt = titleTxt.rectTransform;
            rtrt.anchorMin = new Vector2(0f, 0.5f);
            rtrt.anchorMax = new Vector2(1f, 1f);
            rtrt.offsetMin = new Vector2(368f, 4f);
            rtrt.offsetMax = new Vector2(-128f, -12f);

            string rewardDesc = m.rewardType == "Coins" ? $"金币 ×{Phase1UIHelper.FormatNumber(m.rewardQty)}"
                : (m.rewardType == "Gems" ? $"钻石 ×{Phase1UIHelper.FormatNumber(m.rewardQty)}"
                    : (m.rewardType == "Chest" ? "史诗礼盒（晋级直开 · 不占4槽）" : m.rewardDisplayName));
            var subTxt = Phase1UIHelper.CreateText(card.transform, "RewardDesc", rewardDesc, _font, 26, Phase1UIHelper.ColCyan, TextAnchor.MiddleLeft);
            var srt = subTxt.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.5f);
            srt.offsetMin = new Vector2(368f, 12f);
            srt.offsetMax = new Vector2(-128f, 0f);

            // Fixed right column: Status badge (✓ reached / Lock unreached — NO claim button!)
            var statusBg = Phase1UIHelper.CreatePanel(card.transform, "Status", reached ? Phase1UIHelper.ColGreen : new Color(0.20f, 0.26f, 0.38f, 0.95f));
            var stRt = statusBg.rectTransform;
            stRt.anchorMin = new Vector2(1f, 0.5f);
            stRt.anchorMax = new Vector2(1f, 0.5f);
            stRt.pivot = new Vector2(1f, 0.5f);
            stRt.anchoredPosition = new Vector2(-24f, 0f);
            stRt.sizeDelta = new Vector2(84f, 84f);

            var statusTxt = Phase1UIHelper.CreateText(statusBg.transform, "Icon", reached ? "✓" : "锁", _font, reached ? 44 : 30, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(statusTxt.rectTransform);

            return card.rectTransform;
        }

        private Color GetRewardIconFrameColor(TrophyMilestoneConfig m)
        {
            if (m.rewardType == "UnlockCharacter")
            {
                var c = RankConfigDatabase.GetCharacter(m.rewardId);
                return c != null ? CharacterSkinCatalog.GetRarityColor(c.RarityEnum) : Phase1UIHelper.ColBlue;
            }
            if (m.rewardType == "Chest") return Phase1UIHelper.ColPurple;
            if (m.rewardType == "Gems") return new Color(0.18f, 0.62f, 0.95f, 1f);
            return new Color(0.85f, 0.64f, 0.12f, 1f);
        }

        private void PopulateRewardIcon(Transform parent, TrophyMilestoneConfig m)
        {
            if (m.rewardType == "Chest")
            {
                var bagPrefab = _reg?.GetBagRendererPrefab(m.rewardId);
                if (bagPrefab != null)
                {
                    Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, parent, 0.32f);
                    return;
                }
            }

            Sprite sp = null;
            if (m.rewardType == "UnlockCharacter") sp = _reg?.GetCharacterIconById(m.rewardId);
            else if (m.rewardType == "Coins") sp = _reg?.coinIconSprite;
            else if (m.rewardType == "Gems") sp = _reg?.gemIconSprite;

            if (sp != null)
            {
                var imgGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(parent, false);
                var img = imgGo.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
                Phase1UIHelper.StretchFull(img.rectTransform);
                img.rectTransform.offsetMin = new Vector2(6f, 6f);
                img.rectTransform.offsetMax = new Vector2(-6f, -6f);
            }
            else
            {
                string lbl = m.rewardType == "Gems" ? "钻" : (m.rewardType == "Coins" ? "币" : "礼盒");
                var t = Phase1UIHelper.CreateText(parent, "Fallback", lbl, _font, 28, Color.white, TextAnchor.MiddleCenter, true);
                Phase1UIHelper.StretchFull(t.rectTransform);
            }
        }

        private void HandlePreviewClicked(TrophyMilestoneConfig m)
        {
            if (m.rewardType == "Chest")
            {
                OnOpenChestPreview?.Invoke(m.rewardId);
                return;
            }

            _previewOverlay.SetActive(true);
            if (m.rewardType == "UnlockCharacter")
            {
                var c = RankConfigDatabase.GetCharacter(m.rewardId);
                if (c != null)
                {
                    _previewPortraitFrame.SetActive(true);
                    _previewPortrait.sprite = _reg?.GetCharacterIconById(c.id);
                    _previewTitle.text = $"{c.chineseName}（{c.rarityLabel} · {c.archetype}）";
                    RankProgressionService.GetCharacterDisplayStats(c, 1, out int mv, out int st, out int atk, out int ctl, out int pw);
                    int dupShards = RankConfigDatabase.GetDuplicateUnlockShards(c.RarityEnum);
                    _previewBody.text = $"1 级战力：{pw}\n移速 {mv} ｜ 体力 {st} ｜ 攻击 {atk} ｜ 控球 {ctl}\n\n达成 {Phase1UIHelper.FormatNumber(m.requiredTrophy)} 杯自动解锁入账\n（若已拥有，将自动折算为 {dupShards} 枚角色碎片）";
                }
            }
            else if (m.rewardType == "Gems")
            {
                _previewPortraitFrame.SetActive(_reg?.gemIconSprite != null);
                _previewPortrait.sprite = _reg?.gemIconSprite;
                _previewTitle.text = $"钻石 ×{Phase1UIHelper.FormatNumber(m.rewardQty)}";
                _previewBody.text = $"达成 {Phase1UIHelper.FormatNumber(m.requiredTrophy)} 杯自动入账。\n可用于商城直购传说/史诗礼盒、每日角色碎片精选或秒开史诗礼盒。";
            }
            else
            {
                _previewPortraitFrame.SetActive(_reg?.coinIconSprite != null);
                _previewPortrait.sprite = _reg?.coinIconSprite;
                _previewTitle.text = $"金币 ×{Phase1UIHelper.FormatNumber(m.rewardQty)}";
                _previewBody.text = $"达成 {Phase1UIHelper.FormatNumber(m.requiredTrophy)} 杯自动入账。\n可用于升级角色四维战力与支付高段位参赛门票。";
            }
        }

        private void ScrollToCurrentTrophies()
        {
            Canvas.ForceUpdateCanvases();
            if (_milestoneTrophies.Count == 0 || _scrollRect == null) return;
            int cur = SaveManager.Data.trophies;
            int targetIdx = 0;
            for (int i = 0; i < _milestoneTrophies.Count; i++)
            {
                if (_milestoneTrophies[i] >= cur) { targetIdx = i; break; }
                targetIdx = i;
            }
            float normalizedFromTop = 1f - Mathf.Clamp01((float)targetIdx / Mathf.Max(1, _milestoneTrophies.Count - 1));
            _scrollRect.verticalNormalizedPosition = normalizedFromTop;
        }
    }
}
