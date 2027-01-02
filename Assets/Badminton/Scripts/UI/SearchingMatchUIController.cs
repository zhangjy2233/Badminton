using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// 1.5s Pure-2D Pseudo-PVP Matchmaking Screen (no 3D character rendering, no exposed AI toggle):
    /// - 0.0s .. 0.8s (MATCH_CANCEL_CUTOFF_SEC): Searching animation, opponent name/stats spin, Cancel button active (zero fee deducted yet).
    /// - 0.8s: Lock opponent -> disable Cancel -> invoke onLocked (deduct entry fee &amp; persist inProgressMatch) -> reveal 4-stat comparison arrows.
    /// - 0.8s .. 1.5s (MATCH_LOCK_DURATION_SEC = 0.7s): Hold locked VS view -> invoke onLaunchMatch -> enter BattleScene.
    /// </summary>
    public class SearchingMatchUIController : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private Font _font;
        private OriginalBattleUIRegistry _reg;
        private GameObject _canvasRoot;
        private RawImage _bgScroller;

        private Text _arenaBannerTxt;
        private Text _trophyIncentiveTxt;
        private GameObject _freeFallbackBadge;

        private Text _p1NameTxt;
        private Text _p1TrophyTxt;
        private Text _p2NameTxt;
        private Text _p2TrophyTxt;

        private readonly Text[] _p1StatTxts = new Text[4];
        private readonly Text[] _p2StatTxts = new Text[4];
        private readonly Text[] _p1ArrowTxts = new Text[4];
        private readonly Text[] _p2ArrowTxts = new Text[4];

        private Text _rewardPreviewTxt;
        private Text _statusTxt;
        private Button _cancelBtn;
        private Image _cancelBtnImg;

        private Coroutine _flowCo;
        private Action _onCancelled;

        private static readonly string[] StatLabels = { "移速", "体力", "攻击", "控球" };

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
            if (!IsOpen || _bgScroller == null) return;
            Rect uv = _bgScroller.uvRect;
            uv.x = (uv.x + Time.unscaledDeltaTime * 0.05f) % 1f;
            uv.y = (uv.y + Time.unscaledDeltaTime * 0.03f) % 1f;
            _bgScroller.uvRect = uv;
        }

        public void BeginSearch(RankMatchSetup setup, Action onLocked, Action onLaunchMatch, Action onCancelled)
        {
            if (_flowCo != null) StopCoroutine(_flowCo);
            _onCancelled = onCancelled;
            IsOpen = true;
            _canvasRoot.SetActive(true);
            _flowCo = StartCoroutine(MatchmakingRoutine(setup, onLocked, onLaunchMatch));
        }

        public void ForceClose()
        {
            if (_flowCo != null) { StopCoroutine(_flowCo); _flowCo = null; }
            IsOpen = false;
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
        }

        private void HandleCancelClicked()
        {
            if (!IsOpen) return;
            ForceClose();
            _onCancelled?.Invoke();
        }

        private IEnumerator MatchmakingRoutine(RankMatchSetup setup, Action onLocked, Action onLaunchMatch)
        {
            var d = SaveManager.Data;
            var cfg = RankConfigDatabase.Data;
            float cutoffSec = Mathf.Max(0.2f, cfg.matchCancelCutoffSec);
            float lockHoldSec = Mathf.Max(0.2f, cfg.matchLockDurationSec);

            // Top banner
            var rank = setup.rank;
            string rangeStr = rank.rankId == "R21" ? "110,000+ 杯" : $"{Phase1UIHelper.FormatNumber(rank.minTrophies)}-{Phase1UIHelper.FormatNumber(rank.nextTrophies)} 杯";
            _arenaBannerTxt.text = $"{rank.arenaName}  ·  {rank.displayName} ({rangeStr})";

            int nextStreakBonus = RankConfigDatabase.ComputeWinStreakBonus(rank.trophyMultiplier * cfg.baseWinTrophy, d.winStreak + 1);
            string streakHint = nextStreakBonus > 0 ? $"（含连胜 +{nextStreakBonus} 杯）" : " · 3连胜起额外加杯";
            _trophyIncentiveTxt.text = $"本场胜出 +{setup.playerExpectedWinTrophy} 杯{streakHint}  ·  {rank.pointsToWin} 分制";
            _freeFallbackBadge.SetActive(setup.isFreeFallback);

            // Left (Player) fixed 2D nameplate & stats
            var myChar = RankProgressionService.GetEquippedCharacterConfig();
            _p1NameTxt.text = myChar != null ? $"我 · {myChar.chineseName}" : "我方";
            _p1TrophyTxt.text = $"{Phase1UIHelper.FormatNumber(d.trophies)} 杯";
            RankProgressionService.GetEquippedDisplayStats(out int myM, out int myS, out int myA, out int myC, out _);
            int[] myVals = { myM, myS, myA, myC };
            for (int i = 0; i < 4; i++)
            {
                _p1StatTxts[i].text = myVals[i].ToString();
                _p1ArrowTxts[i].text = "";
                _p2ArrowTxts[i].text = "";
            }

            _rewardPreviewTxt.text = $"胜场奖励：{Phase1UIHelper.FormatNumber(setup.playerWinCoinsPreview)} 金币  +  随机段位礼盒（有空槽必掉）";
            _statusTxt.text = "匹配对手中…";
            _cancelBtn.gameObject.SetActive(true);
            _cancelBtn.interactable = true;
            _cancelBtnImg.color = new Color(0.24f, 0.30f, 0.42f, 0.95f);

            // Phase 1: 0 .. 0.8s spinning search
            string[] names = RankConfigDatabase.GetAllBotNames();
            float elapsed = 0f;
            float spinTick = 0f;
            while (elapsed < cutoffSec)
            {
                if (spinTick <= 0f)
                {
                    _p2NameTxt.text = names[UnityEngine.Random.Range(0, names.Length)];
                    _p2TrophyTxt.text = $"{Phase1UIHelper.FormatNumber(Mathf.Max(0, d.trophies + UnityEngine.Random.Range(-30, 31)))} 杯";
                    for (int i = 0; i < 4; i++)
                        _p2StatTxts[i].text = (UnityEngine.Random.Range(Mathf.Max(0, rank.botStatLvMin), rank.botStatLvMax + 1) * 100).ToString();
                    spinTick = 0.08f;
                }
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                spinTick -= dt;
                yield return null;
            }

            // Phase 2: 0.8s Lock moment -> disable Cancel, deduct fee & persist inProgressMatch
            _cancelBtn.interactable = false;
            _cancelBtnImg.color = Phase1UIHelper.ColDisabled;
            onLocked?.Invoke();

            _p2NameTxt.text = setup.opponentName;
            _p2TrophyTxt.text = $"{Phase1UIHelper.FormatNumber(setup.opponentTrophies)} 杯";
            RankProgressionService.GetProfileDisplayStats(setup.botStats, out int opM, out int opS, out int opA, out int opC, out _);
            int[] opVals = { opM, opS, opA, opC };
            for (int i = 0; i < 4; i++)
            {
                _p2StatTxts[i].text = opVals[i].ToString();
                if (myVals[i] > opVals[i])
                {
                    _p1ArrowTxts[i].text = "▲";
                    _p1ArrowTxts[i].color = Phase1UIHelper.ColGreen;
                    _p2ArrowTxts[i].text = "";
                }
                else if (opVals[i] > myVals[i])
                {
                    _p1ArrowTxts[i].text = "";
                    _p2ArrowTxts[i].text = "▲";
                    _p2ArrowTxts[i].color = Phase1UIHelper.ColGreen;
                }
                else
                {
                    _p1ArrowTxts[i].text = "";
                    _p2ArrowTxts[i].text = "";
                }
            }
            _statusTxt.text = "对手已锁定 · 准备进入赛场…";

            // Hold 0.7s -> total 1.5s
            float hold = 0f;
            while (hold < lockHoldSec)
            {
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            ForceClose();
            onLaunchMatch?.Invoke();
        }

        private void BuildUI()
        {
            _canvasRoot = Phase1UIHelper.CreateOverlayCanvas("SearchingMatchCanvas", 55, out _);

            var bg = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "FallbackBG", Phase1UIHelper.ColNavyDark);
            Phase1UIHelper.StretchFull(bg.rectTransform);
            _bgScroller = Phase1UIHelper.TryMountOriginalUniversalBG(_canvasRoot.transform, _reg?.searchingMatchPrefab, "BG Basic");

            // Cancel button top-left
            _cancelBtn = Phase1UIHelper.CreateButton(_canvasRoot.transform, "CancelBtn", "← 取消", _font, 30, new Color(0.24f, 0.30f, 0.42f, 0.95f), out _cancelBtnImg, out _, HandleCancelClicked);
            var crt = (RectTransform)_cancelBtn.transform;
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(0f, 1f);
            crt.pivot = new Vector2(0f, 1f);
            crt.anchoredPosition = new Vector2(30f, -34f);
            crt.sizeDelta = new Vector2(180f, 76f);

            // Top Arena Banner
            var banner = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "TopBanner", new Color(0.08f, 0.16f, 0.30f, 0.95f));
            var brt = banner.rectTransform;
            brt.anchorMin = new Vector2(0.05f, 1f);
            brt.anchorMax = new Vector2(0.95f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -138f);
            brt.sizeDelta = new Vector2(0f, 168f);
            banner.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColCyan;

            _arenaBannerTxt = Phase1UIHelper.CreateText(banner.transform, "ArenaTitle", "校园体育馆 · 新秀", _font, 38, Color.white, TextAnchor.MiddleCenter, true);
            var abrt = _arenaBannerTxt.rectTransform;
            abrt.anchorMin = new Vector2(0.04f, 0.48f);
            abrt.anchorMax = new Vector2(0.96f, 0.94f);
            abrt.offsetMin = Vector2.zero;
            abrt.offsetMax = Vector2.zero;

            _trophyIncentiveTxt = Phase1UIHelper.CreateText(banner.transform, "Incentive", "本场胜出 +6 杯", _font, 28, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter);
            var tirt = _trophyIncentiveTxt.rectTransform;
            tirt.anchorMin = new Vector2(0.04f, 0.08f);
            tirt.anchorMax = new Vector2(0.96f, 0.48f);
            tirt.offsetMin = Vector2.zero;
            tirt.offsetMax = Vector2.zero;

            var fbBg = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "FreeFallbackBadge", new Color(0.18f, 0.48f, 0.32f, 0.94f));
            var fbrt = fbBg.rectTransform;
            fbrt.anchorMin = new Vector2(0.18f, 1f);
            fbrt.anchorMax = new Vector2(0.82f, 1f);
            fbrt.pivot = new Vector2(0.5f, 1f);
            fbrt.anchoredPosition = new Vector2(0f, -322f);
            fbrt.sizeDelta = new Vector2(0f, 54f);
            var fbTxt = Phase1UIHelper.CreateText(fbBg.transform, "Lbl", "免门票保底场 · 胜场金币 50%", _font, 26, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(fbTxt.rectTransform);
            _freeFallbackBadge = fbBg.gameObject;
            _freeFallbackBadge.SetActive(false);

            // Center 2D Blue/Red VS Nameplates
            var vsRow = new GameObject("VSRow", typeof(RectTransform));
            vsRow.transform.SetParent(_canvasRoot.transform, false);
            var vsrt = vsRow.GetComponent<RectTransform>();
            vsrt.anchorMin = new Vector2(0.05f, 0.5f);
            vsrt.anchorMax = new Vector2(0.95f, 0.5f);
            vsrt.anchoredPosition = new Vector2(0f, 250f);
            vsrt.sizeDelta = new Vector2(0f, 210f);

            var p1Card = Phase1UIHelper.CreatePanel(vsRow.transform, "P1Card", new Color(0.10f, 0.38f, 0.78f, 0.96f));
            var p1rt = p1Card.rectTransform;
            p1rt.anchorMin = new Vector2(0f, 0f);
            p1rt.anchorMax = new Vector2(0.43f, 1f);
            p1rt.offsetMin = Vector2.zero;
            p1rt.offsetMax = Vector2.zero;
            _p1NameTxt = Phase1UIHelper.CreateText(p1Card.transform, "Name", "我方", _font, 36, Color.white, TextAnchor.MiddleCenter, true);
            _p1NameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.45f);
            _p1NameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _p1NameTxt.rectTransform.offsetMin = _p1NameTxt.rectTransform.offsetMax = Vector2.zero;
            _p1TrophyTxt = Phase1UIHelper.CreateText(p1Card.transform, "Trophy", "0 杯", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _p1TrophyTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _p1TrophyTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.45f);
            _p1TrophyTxt.rectTransform.offsetMin = _p1TrophyTxt.rectTransform.offsetMax = Vector2.zero;

            var vsBadge = Phase1UIHelper.CreateText(vsRow.transform, "VS", "VS", _font, 68, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            vsBadge.rectTransform.anchorMin = new Vector2(0.43f, 0f);
            vsBadge.rectTransform.anchorMax = new Vector2(0.57f, 1f);
            vsBadge.rectTransform.offsetMin = vsBadge.rectTransform.offsetMax = Vector2.zero;

            var p2Card = Phase1UIHelper.CreatePanel(vsRow.transform, "P2Card", new Color(0.76f, 0.18f, 0.22f, 0.96f));
            var p2rt = p2Card.rectTransform;
            p2rt.anchorMin = new Vector2(0.57f, 0f);
            p2rt.anchorMax = new Vector2(1f, 1f);
            p2rt.offsetMin = Vector2.zero;
            p2rt.offsetMax = Vector2.zero;
            _p2NameTxt = Phase1UIHelper.CreateText(p2Card.transform, "Name", "匹配中…", _font, 36, Color.white, TextAnchor.MiddleCenter, true);
            _p2NameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.45f);
            _p2NameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _p2NameTxt.rectTransform.offsetMin = _p2NameTxt.rectTransform.offsetMax = Vector2.zero;
            _p2TrophyTxt = Phase1UIHelper.CreateText(p2Card.transform, "Trophy", "--- 杯", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            _p2TrophyTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
            _p2TrophyTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.45f);
            _p2TrophyTxt.rectTransform.offsetMin = _p2TrophyTxt.rectTransform.offsetMax = Vector2.zero;

            // 4-Stat Comparison Box
            var statsPanel = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "StatsPanel", Phase1UIHelper.ColNavyPanel);
            var sprt = statsPanel.rectTransform;
            sprt.anchorMin = new Vector2(0.07f, 0.5f);
            sprt.anchorMax = new Vector2(0.93f, 0.5f);
            sprt.anchoredPosition = new Vector2(0f, -80f);
            sprt.sizeDelta = new Vector2(0f, 380f);

            var vlg = statsPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 22, 22);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            for (int i = 0; i < 4; i++)
            {
                var row = Phase1UIHelper.CreatePanel(statsPanel.transform, "StatRow_" + i, new Color(0.14f, 0.22f, 0.36f, 0.92f));
                _p1StatTxts[i] = Phase1UIHelper.CreateText(row.transform, "P1Val", "100", _font, 38, Color.white, TextAnchor.MiddleRight, true);
                _p1StatTxts[i].rectTransform.anchorMin = new Vector2(0.04f, 0f);
                _p1StatTxts[i].rectTransform.anchorMax = new Vector2(0.30f, 1f);
                _p1StatTxts[i].rectTransform.offsetMin = _p1StatTxts[i].rectTransform.offsetMax = Vector2.zero;

                _p1ArrowTxts[i] = Phase1UIHelper.CreateText(row.transform, "P1Arr", "", _font, 30, Phase1UIHelper.ColGreen, TextAnchor.MiddleCenter, true);
                _p1ArrowTxts[i].rectTransform.anchorMin = new Vector2(0.30f, 0f);
                _p1ArrowTxts[i].rectTransform.anchorMax = new Vector2(0.38f, 1f);
                _p1ArrowTxts[i].rectTransform.offsetMin = _p1ArrowTxts[i].rectTransform.offsetMax = Vector2.zero;

                var midLbl = Phase1UIHelper.CreateText(row.transform, "Label", StatLabels[i], _font, 32, Phase1UIHelper.ColCyan, TextAnchor.MiddleCenter, true);
                midLbl.rectTransform.anchorMin = new Vector2(0.38f, 0f);
                midLbl.rectTransform.anchorMax = new Vector2(0.62f, 1f);
                midLbl.rectTransform.offsetMin = midLbl.rectTransform.offsetMax = Vector2.zero;

                _p2ArrowTxts[i] = Phase1UIHelper.CreateText(row.transform, "P2Arr", "", _font, 30, Phase1UIHelper.ColGreen, TextAnchor.MiddleCenter, true);
                _p2ArrowTxts[i].rectTransform.anchorMin = new Vector2(0.62f, 0f);
                _p2ArrowTxts[i].rectTransform.anchorMax = new Vector2(0.70f, 1f);
                _p2ArrowTxts[i].rectTransform.offsetMin = _p2ArrowTxts[i].rectTransform.offsetMax = Vector2.zero;

                _p2StatTxts[i] = Phase1UIHelper.CreateText(row.transform, "P2Val", "100", _font, 38, Color.white, TextAnchor.MiddleLeft, true);
                _p2StatTxts[i].rectTransform.anchorMin = new Vector2(0.70f, 0f);
                _p2StatTxts[i].rectTransform.anchorMax = new Vector2(0.96f, 1f);
                _p2StatTxts[i].rectTransform.offsetMin = _p2StatTxts[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Bottom Reward & Status
            _rewardPreviewTxt = Phase1UIHelper.CreateText(_canvasRoot.transform, "RewardPreview", "", _font, 28, Phase1UIHelper.ColGold, TextAnchor.MiddleCenter, true);
            var rprt = _rewardPreviewTxt.rectTransform;
            rprt.anchorMin = new Vector2(0.06f, 0f);
            rprt.anchorMax = new Vector2(0.94f, 0f);
            rprt.pivot = new Vector2(0.5f, 0f);
            rprt.anchoredPosition = new Vector2(0f, 190f);
            rprt.sizeDelta = new Vector2(0f, 64f);

            _statusTxt = Phase1UIHelper.CreateText(_canvasRoot.transform, "Status", "匹配对手中…", _font, 36, Color.white, TextAnchor.MiddleCenter, true);
            var stRt = _statusTxt.rectTransform;
            stRt.anchorMin = new Vector2(0.06f, 0f);
            stRt.anchorMax = new Vector2(0.94f, 0f);
            stRt.pivot = new Vector2(0.5f, 0f);
            stRt.anchoredPosition = new Vector2(0f, 96f);
            stRt.sizeDelta = new Vector2(0f, 72f);
        }
    }
}
