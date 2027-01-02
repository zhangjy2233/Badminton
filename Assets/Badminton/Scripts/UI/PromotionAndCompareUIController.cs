using System;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Houses two post-match / progression modals:
    /// 1. Independent Rank Promotion Modal (Cadre_Claim_League_Reward):
    ///    - Coins / Gems -> already granted, button "开心收下"
    ///    - Epic Chest (M03/M07/M15) -> button "立即开启" seamlessly launches Bag_Reveal
    ///    - UnlockCharacter -> unlocked or duplicate shard conversion, optional "立即出战" + "开心收下"
    /// 2. Compare Stats Modal (Cadre_CompareStats):
    ///    - Side-by-side 4-stat large numbers + Total Power + Match rally stats (Smashes/Perfects/Dropshots/Longest Rally)
    /// </summary>
    public class PromotionAndCompareUIController : MonoBehaviour
    {
        private MatchController _match;
        private Font _font;
        private OriginalBattleUIRegistry _reg;

        // === 1. Promotion Modal ===
        private GameObject _promoCanvas;
        private Transform _promoBadgeSlot;
        private Text _promoRankTxt;
        private Text _promoPercentTxt;
        private Transform _promoRewardIconSlot;
        private Text _promoRewardTitleTxt;
        private Text _promoRewardSubTxt;
        private Button _promoPrimaryBtn;
        private Image _promoPrimaryBg;
        private Text _promoPrimaryTxt;
        private Button _promoEquipBtn;

        private PendingPromotionEntry _currentPromo;
        private Action _onPromoDone;
        private Action<string, Action> _onOpenChestMilestone; // (milestoneId, onAfterReveal)

        // === 2. Compare Stats Modal ===
        private GameObject _compareCanvas;
        private Text _cmpP1Name;
        private Text _cmpP2Name;
        private readonly Text[] _cmpP1Stats = new Text[4];
        private readonly Text[] _cmpP2Stats = new Text[4];
        private Text _cmpP1Power;
        private Text _cmpP2Power;
        private Text _cmpMatchStats;

        private static readonly string[] StatNames = { "移速", "体力", "攻击", "控球" };

        public bool IsPromotionOpen => _promoCanvas != null && _promoCanvas.activeSelf;

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();
            BuildPromotionModal();
            BuildCompareStatsModal();
        }

        private void OnDestroy()
        {
            if (_promoCanvas != null) Destroy(_promoCanvas);
            if (_compareCanvas != null) Destroy(_compareCanvas);
        }

        // ==================== 1. Promotion Modal ====================

        public void ShowPromotion(PendingPromotionEntry promo, Action<string, Action> onOpenChestMilestone, Action onDone)
        {
            if (promo == null) { onDone?.Invoke(); return; }
            _currentPromo = promo;
            _onOpenChestMilestone = onOpenChestMilestone;
            _onPromoDone = onDone;

            var rank = RankConfigDatabase.GetRankById(promo.toRankId);
            var ms = RankConfigDatabase.GetMilestoneById(promo.milestoneId);

            // Badge
            for (int i = _promoBadgeSlot.childCount - 1; i >= 0; i--)
                Destroy(_promoBadgeSlot.GetChild(i).gameObject);
            var badgePrefab = _reg?.GetLeagueIconPrefab(rank != null ? rank.majorTierIndex : 1);
            if (badgePrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(badgePrefab, _promoBadgeSlot, 0.72f);

            _promoRankTxt.text = $"晋级 {rank?.displayName ?? promo.toRankId}！";
            _promoPercentTxt.text = ms != null && !string.IsNullOrEmpty(ms.topPercentText)
                ? ms.topPercentText
                : "段位晋升成功！";

            // Reward icon & copy
            for (int i = _promoRewardIconSlot.childCount - 1; i >= 0; i--)
                Destroy(_promoRewardIconSlot.GetChild(i).gameObject);

            _promoEquipBtn.gameObject.SetActive(false);

            if (promo.rewardType == "Chest")
            {
                var bagPrefab = _reg?.GetBagRendererPrefab(promo.rewardId);
                if (bagPrefab != null) Phase1UIHelper.SpawnUIPrefabIcon(bagPrefab, _promoRewardIconSlot, 0.56f);
                _promoRewardTitleTxt.text = $"{Phase1UIHelper.GetChestShortName(promo.rewardId)} ×{promo.rewardQty}";
                _promoRewardTitleTxt.color = Phase1UIHelper.ColPurple;
                _promoRewardSubTxt.text = "免费直开 · 不占主页 4 槽";
                _promoPrimaryTxt.text = "立即开启";
                _promoPrimaryBg.color = Phase1UIHelper.ColPurple;
            }
            else if (promo.rewardType == "UnlockCharacter")
            {
                var c = RankConfigDatabase.GetCharacter(promo.rewardId);
                var sp = _reg?.GetCharacterIconById(promo.rewardId);
                SpawnSpriteIcon(_promoRewardIconSlot, sp, c != null ? CharacterSkinCatalog.GetRarityColor(c.RarityEnum) : Phase1UIHelper.ColBlue);

                if (promo.convertedDuplicateCharacter)
                {
                    _promoRewardTitleTxt.text = $"{c?.chineseName ?? promo.rewardId} 碎片 ×{promo.convertedShards}";
                    _promoRewardTitleTxt.color = Phase1UIHelper.ColGold;
                    _promoRewardSubTxt.text = $"已拥有该角色 · 自动折算为 {c?.chineseName} 碎片 ×{promo.convertedShards}";
                }
                else
                {
                    _promoRewardTitleTxt.text = $"解锁新角色 · {c?.chineseName ?? promo.rewardId}";
                    _promoRewardTitleTxt.color = c != null ? CharacterSkinCatalog.GetRarityColor(c.RarityEnum) : Phase1UIHelper.ColGold;
                    _promoRewardSubTxt.text = $"{c?.rarityLabel} · {c?.archetype}（已自动入账）";
                    _promoEquipBtn.gameObject.SetActive(true);
                }
                _promoPrimaryTxt.text = "开心收下";
                _promoPrimaryBg.color = Phase1UIHelper.ColGreen;
            }
            else if (promo.rewardType == "Gems")
            {
                SpawnSpriteIcon(_promoRewardIconSlot, _reg?.gemIconSprite, Phase1UIHelper.ColCyan);
                _promoRewardTitleTxt.text = $"+{Phase1UIHelper.FormatNumber(promo.rewardQty)} 钻石";
                _promoRewardTitleTxt.color = Phase1UIHelper.ColCyan;
                _promoRewardSubTxt.text = "已自动入账";
                _promoPrimaryTxt.text = "开心收下";
                _promoPrimaryBg.color = Phase1UIHelper.ColGreen;
            }
            else
            {
                SpawnSpriteIcon(_promoRewardIconSlot, _reg?.coinIconSprite, Phase1UIHelper.ColGold);
                _promoRewardTitleTxt.text = $"+{Phase1UIHelper.FormatNumber(promo.rewardQty)} 金币";
                _promoRewardTitleTxt.color = Phase1UIHelper.ColGold;
                _promoRewardSubTxt.text = "已自动入账";
                _promoPrimaryTxt.text = "开心收下";
                _promoPrimaryBg.color = Phase1UIHelper.ColGreen;
            }

            _promoCanvas.SetActive(true);
            _match?.audioManager?.Play(GameSound.Trophies_Collect);
        }

        private void HandlePromoPrimaryClicked()
        {
            if (_currentPromo == null) return;
            var promo = _currentPromo;
            var cb = _onPromoDone;
            var openChestCb = _onOpenChestMilestone;
            _currentPromo = null;
            _onPromoDone = null;
            _promoCanvas.SetActive(false);

            RankProgressionService.ConsumePromotionPopup(promo.milestoneId);

            if (promo.rewardType == "Chest" && openChestCb != null)
            {
                openChestCb.Invoke(promo.milestoneId, cb);
                return;
            }

            if (promo.rewardType == "Gems") _match?.audioManager?.Play(GameSound.Gems_Collect);
            else if (promo.rewardType == "Coins") _match?.audioManager?.Play(GameSound.Coins_Collect);
            else _match?.audioManager?.Play(GameSound.Badge_Collect);

            cb?.Invoke();
        }

        private void HandlePromoEquipClicked()
        {
            if (_currentPromo == null || _currentPromo.rewardType != "UnlockCharacter") return;
            if (RankProgressionService.TryEquipCharacter(_currentPromo.rewardId))
                _match?.ApplySavedPlayerProfile();
            HandlePromoPrimaryClicked();
        }

        private void SpawnSpriteIcon(Transform parent, Sprite sp, Color frameCol)
        {
            var frame = Phase1UIHelper.CreatePanel(parent, "Frame", frameCol);
            Phase1UIHelper.StretchFull(frame.rectTransform);
            if (sp != null)
            {
                var go = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(frame.transform, false);
                var img = go.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                Phase1UIHelper.StretchFull(img.rectTransform);
                img.rectTransform.offsetMin = new Vector2(8f, 8f);
                img.rectTransform.offsetMax = new Vector2(-8f, -8f);
            }
        }

        private void BuildPromotionModal()
        {
            _promoCanvas = Phase1UIHelper.CreateOverlayCanvas("PromotionModalCanvas", 75, out _);
            var dim = Phase1UIHelper.CreatePanel(_promoCanvas.transform, "Dim", new Color(0f, 0f, 0f, 0.78f));
            Phase1UIHelper.StretchFull(dim.rectTransform);

            var card = Phase1UIHelper.CreatePanel(dim.transform, "Card", Phase1UIHelper.ColNavyPanel);
            var crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(860f, 1020f);
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = Phase1UIHelper.ColGold;
            ol.effectDistance = new Vector2(4f, -4f);

            var topBanner = Phase1UIHelper.CreateText(card.transform, "TopBanner", "★ 晋级新段位 ★", _font, 40, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            topBanner.rectTransform.anchorMin = new Vector2(0.06f, 0.88f);
            topBanner.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
            topBanner.rectTransform.offsetMin = topBanner.rectTransform.offsetMax = Vector2.zero;

            var badgeSlot = new GameObject("BadgeSlot", typeof(RectTransform));
            badgeSlot.transform.SetParent(card.transform, false);
            var bsrt = badgeSlot.GetComponent<RectTransform>();
            bsrt.anchorMin = bsrt.anchorMax = new Vector2(0.5f, 0.75f);
            bsrt.sizeDelta = new Vector2(220f, 220f);
            _promoBadgeSlot = badgeSlot.transform;

            _promoRankTxt = Phase1UIHelper.CreateText(card.transform, "RankTitle", "晋级 社区高手 1！", _font, 48, Color.white, TextAnchor.MiddleCenter, true);
            _promoRankTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.57f);
            _promoRankTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.65f);
            _promoRankTxt.rectTransform.offsetMin = _promoRankTxt.rectTransform.offsetMax = Vector2.zero;

            _promoPercentTxt = Phase1UIHelper.CreateText(card.transform, "Percent", "排名前 90% 的玩家", _font, 28, Phase1UIHelper.ColCyan, TextAnchor.MiddleCenter);
            _promoPercentTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.51f);
            _promoPercentTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.57f);
            _promoPercentTxt.rectTransform.offsetMin = _promoPercentTxt.rectTransform.offsetMax = Vector2.zero;

            // Reward box
            var rewBox = Phase1UIHelper.CreatePanel(card.transform, "RewardBox", Phase1UIHelper.ColCardSurface);
            rewBox.rectTransform.anchorMin = new Vector2(0.08f, 0.21f);
            rewBox.rectTransform.anchorMax = new Vector2(0.92f, 0.49f);
            rewBox.rectTransform.offsetMin = rewBox.rectTransform.offsetMax = Vector2.zero;

            var rewIconSlot = new GameObject("RewardIcon", typeof(RectTransform));
            rewIconSlot.transform.SetParent(rewBox.transform, false);
            var rirt = rewIconSlot.GetComponent<RectTransform>();
            rirt.anchorMin = rirt.anchorMax = new Vector2(0.5f, 0.68f);
            rirt.sizeDelta = new Vector2(148f, 148f);
            _promoRewardIconSlot = rewIconSlot.transform;

            _promoRewardTitleTxt = Phase1UIHelper.CreateText(rewBox.transform, "RewTitle", "", _font, 36, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _promoRewardTitleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.22f);
            _promoRewardTitleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.40f);
            _promoRewardTitleTxt.rectTransform.offsetMin = _promoRewardTitleTxt.rectTransform.offsetMax = Vector2.zero;

            _promoRewardSubTxt = Phase1UIHelper.CreateText(rewBox.transform, "RewSub", "", _font, 25, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter);
            _promoRewardSubTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            _promoRewardSubTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.22f);
            _promoRewardSubTxt.rectTransform.offsetMin = _promoRewardSubTxt.rectTransform.offsetMax = Vector2.zero;

            // Buttons row
            var btnRow = new GameObject("BtnRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(card.transform, false);
            var brt = btnRow.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.10f, 0.06f);
            brt.anchorMax = new Vector2(0.90f, 0.16f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _promoEquipBtn = Phase1UIHelper.CreateButton(btnRow.transform, "EquipNowBtn", "立即出战", _font, 32, Phase1UIHelper.ColBlue, out _, out _, HandlePromoEquipClicked);
            _promoPrimaryBtn = Phase1UIHelper.CreateButton(btnRow.transform, "PrimaryBtn", "开心收下", _font, 36, Phase1UIHelper.ColGreen, out _promoPrimaryBg, out _promoPrimaryTxt, HandlePromoPrimaryClicked);

            _promoCanvas.SetActive(false);
        }

        // ==================== 2. Compare Stats Modal ====================

        public void ShowCompareStats(RankMatchSetup setup, MatchSummaryStats summary)
        {
            var myChar = RankProgressionService.GetEquippedCharacterConfig();
            _cmpP1Name.text = myChar != null ? $"我 · {myChar.chineseName}" : "我方";
            _cmpP2Name.text = !string.IsNullOrEmpty(setup.opponentName) ? setup.opponentName : "对手";

            RankProgressionService.GetEquippedDisplayStats(out int myM, out int myS, out int myA, out int myC, out int myP);
            RankProgressionService.GetProfileDisplayStats(setup.botStats, out int opM, out int opS, out int opA, out int opC, out int opP);

            int[] myV = { myM, myS, myA, myC };
            int[] opV = { opM, opS, opA, opC };
            for (int i = 0; i < 4; i++)
            {
                _cmpP1Stats[i].text = myV[i] > opV[i] ? $"▲ {myV[i]}" : myV[i].ToString();
                _cmpP1Stats[i].color = myV[i] > opV[i] ? Phase1UIHelper.ColGreen : Color.white;
                _cmpP2Stats[i].text = opV[i] > myV[i] ? $"{opV[i]} ▲" : opV[i].ToString();
                _cmpP2Stats[i].color = opV[i] > myV[i] ? Phase1UIHelper.ColGreen : Color.white;
            }
            _cmpP1Power.text = $"总战力 {myP}";
            _cmpP2Power.text = $"总战力 {opP}";
            _cmpMatchStats.text = $"本局数据：杀球 {summary.playerSmashes} 次  ·  完美击球 {summary.playerPerfects} 次  ·  吊球 {summary.playerDropshots} 次  ·  最长回合 {summary.longestRally} 拍";

            _compareCanvas.SetActive(true);
        }

        private void BuildCompareStatsModal()
        {
            _compareCanvas = Phase1UIHelper.CreateOverlayCanvas("CompareStatsModalCanvas", 74, out _);
            var dim = Phase1UIHelper.CreatePanel(_compareCanvas.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
            Phase1UIHelper.StretchFull(dim.rectTransform);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(() => _compareCanvas.SetActive(false));

            var card = Phase1UIHelper.CreatePanel(dim.transform, "Card", Phase1UIHelper.ColNavyPanel);
            var crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(880f, 820f);
            card.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColCyan;

            var title = Phase1UIHelper.CreateText(card.transform, "Title", "比较统计数据", _font, 44, Color.white, TextAnchor.MiddleCenter, true);
            title.rectTransform.anchorMin = new Vector2(0.1f, 0.87f);
            title.rectTransform.anchorMax = new Vector2(0.9f, 0.96f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            var closeBtn = Phase1UIHelper.CreateButton(card.transform, "CloseBtn", "✕", _font, 34, Phase1UIHelper.ColRed, out _, out _, () => _compareCanvas.SetActive(false));
            var clrt = (RectTransform)closeBtn.transform;
            clrt.anchorMin = clrt.anchorMax = new Vector2(1f, 1f);
            clrt.pivot = new Vector2(1f, 1f);
            clrt.anchoredPosition = new Vector2(-20f, -20f);
            clrt.sizeDelta = new Vector2(72f, 72f);

            // Names header
            _cmpP1Name = Phase1UIHelper.CreateText(card.transform, "P1Name", "我方", _font, 32, Phase1UIHelper.ColCyan, TextAnchor.MiddleCenter, true);
            _cmpP1Name.rectTransform.anchorMin = new Vector2(0.05f, 0.76f);
            _cmpP1Name.rectTransform.anchorMax = new Vector2(0.45f, 0.85f);
            _cmpP1Name.rectTransform.offsetMin = _cmpP1Name.rectTransform.offsetMax = Vector2.zero;

            _cmpP2Name = Phase1UIHelper.CreateText(card.transform, "P2Name", "对手", _font, 32, Phase1UIHelper.ColOrange, TextAnchor.MiddleCenter, true);
            _cmpP2Name.rectTransform.anchorMin = new Vector2(0.55f, 0.76f);
            _cmpP2Name.rectTransform.anchorMax = new Vector2(0.95f, 0.85f);
            _cmpP2Name.rectTransform.offsetMin = _cmpP2Name.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 4; i++)
            {
                float yTop = 0.74f - i * 0.115f;
                var row = Phase1UIHelper.CreatePanel(card.transform, "Row_" + i, Phase1UIHelper.ColCardSurface);
                row.rectTransform.anchorMin = new Vector2(0.06f, yTop - 0.095f);
                row.rectTransform.anchorMax = new Vector2(0.94f, yTop);
                row.rectTransform.offsetMin = row.rectTransform.offsetMax = Vector2.zero;

                _cmpP1Stats[i] = Phase1UIHelper.CreateText(row.transform, "P1", "100", _font, 34, Color.white, TextAnchor.MiddleRight, true);
                _cmpP1Stats[i].rectTransform.anchorMin = new Vector2(0.05f, 0f);
                _cmpP1Stats[i].rectTransform.anchorMax = new Vector2(0.36f, 1f);
                _cmpP1Stats[i].rectTransform.offsetMin = _cmpP1Stats[i].rectTransform.offsetMax = Vector2.zero;

                var mid = Phase1UIHelper.CreateText(row.transform, "Mid", StatNames[i], _font, 30, Phase1UIHelper.ColCyan, TextAnchor.MiddleCenter, true);
                mid.rectTransform.anchorMin = new Vector2(0.36f, 0f);
                mid.rectTransform.anchorMax = new Vector2(0.64f, 1f);
                mid.rectTransform.offsetMin = mid.rectTransform.offsetMax = Vector2.zero;

                _cmpP2Stats[i] = Phase1UIHelper.CreateText(row.transform, "P2", "100", _font, 34, Color.white, TextAnchor.MiddleLeft, true);
                _cmpP2Stats[i].rectTransform.anchorMin = new Vector2(0.64f, 0f);
                _cmpP2Stats[i].rectTransform.anchorMax = new Vector2(0.95f, 1f);
                _cmpP2Stats[i].rectTransform.offsetMin = _cmpP2Stats[i].rectTransform.offsetMax = Vector2.zero;
            }

            _cmpP1Power = Phase1UIHelper.CreateText(card.transform, "P1Power", "总战力 400", _font, 32, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _cmpP1Power.rectTransform.anchorMin = new Vector2(0.06f, 0.19f);
            _cmpP1Power.rectTransform.anchorMax = new Vector2(0.48f, 0.27f);
            _cmpP1Power.rectTransform.offsetMin = _cmpP1Power.rectTransform.offsetMax = Vector2.zero;

            _cmpP2Power = Phase1UIHelper.CreateText(card.transform, "P2Power", "总战力 400", _font, 32, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _cmpP2Power.rectTransform.anchorMin = new Vector2(0.52f, 0.19f);
            _cmpP2Power.rectTransform.anchorMax = new Vector2(0.94f, 0.27f);
            _cmpP2Power.rectTransform.offsetMin = _cmpP2Power.rectTransform.offsetMax = Vector2.zero;

            _cmpMatchStats = Phase1UIHelper.CreateText(card.transform, "MatchStats", "", _font, 24, Phase1UIHelper.ColMuted, TextAnchor.MiddleCenter);
            _cmpMatchStats.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
            _cmpMatchStats.rectTransform.anchorMax = new Vector2(0.94f, 0.17f);
            _cmpMatchStats.rectTransform.offsetMin = _cmpMatchStats.rectTransform.offsetMax = Vector2.zero;

            _compareCanvas.SetActive(false);
        }
    }
}
