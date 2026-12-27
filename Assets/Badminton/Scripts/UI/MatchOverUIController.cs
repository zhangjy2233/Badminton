using System;
using Badminton.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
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

        private Text _rematchBtnText;
        private Button _homeButton;

        private void Awake()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveAllListeners();
                rematchButton.onClick.AddListener(() => OnRematchClicked?.Invoke());
                _rematchBtnText = rematchButton.GetComponentInChildren<Text>();
            }
            EnsureHomeButton();
        }

        private void EnsureHomeButton()
        {
            if (_homeButton != null || rematchButton == null || rematchButton.transform.parent == null) return;

            // Place a clean secondary "返回主页升级" button right below/beside the primary button
            GameObject clone = Instantiate(rematchButton.gameObject, rematchButton.transform.parent);
            clone.name = "BackHomeUpgradeBtn";
            _homeButton = clone.GetComponent<Button>();
            _homeButton.onClick.RemoveAllListeners();
            _homeButton.onClick.AddListener(() => OnHomeClicked?.Invoke());

            Image img = clone.GetComponent<Image>();
            if (img != null) img.color = new Color(0.20f, 0.34f, 0.56f, 1f);

            Text txt = clone.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = "返回主页 / 升级属性";
                txt.color = Color.white;
            }

            RectTransform rRt = rematchButton.GetComponent<RectTransform>();
            RectTransform hRt = clone.GetComponent<RectTransform>();
            if (rRt != null && hRt != null)
            {
                hRt.anchorMin = rRt.anchorMin;
                hRt.anchorMax = rRt.anchorMax;
                hRt.pivot = rRt.pivot;
                hRt.sizeDelta = rRt.sizeDelta;
                hRt.anchoredPosition = rRt.anchoredPosition + new Vector2(0f, -(rRt.sizeDelta.y + 18f));
            }
        }

        public void Show(MatchSummaryStats stats)
        {
            ShowWithRewards(stats, default, default);
        }

        public void ShowWithRewards(MatchSummaryStats stats, MatchRewardResult reward, StageConfig stage)
        {
            gameObject.SetActive(true);
            EnsureHomeButton();
            bool won = stats.winner == PlayerType.PlayerOne;

            if (titleText != null)
            {
                if (stage.stageNumber > 0)
                {
                    titleText.text = won
                        ? (stage.isBossStage ? $"BOSS 击破! 第 {stage.stageNumber} 关通关" : $"第 {stage.stageNumber} 关 通关!")
                        : $"第 {stage.stageNumber} 关 惜败";
                }
                else
                {
                    titleText.text = won ? "VICTORY!" : "DEFEAT";
                }
                titleText.color = won ? new Color(1f, 0.84f, 0.18f) : new Color(1f, 0.38f, 0.32f);
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = $"{stats.playerOneScore}  -  {stats.playerTwoScore}";
            }

            if (statsSummaryText != null)
            {
                string rewardLine = "";
                if (reward.totalCoinsEarned > 0)
                {
                    string parts = $"基础 +{reward.baseCoins}";
                    if (reward.streakBonusCoins > 0) parts += $"  连胜 +{reward.streakBonusCoins}";
                    if (reward.goldenShuttleCoins > 0) parts += $"  黄金球 +{reward.goldenShuttleCoins}";
                    rewardLine = $"\n获得金币: +{reward.totalCoinsEarned}（{parts}）\n当前总金币: {SaveManager.Data.coins}";
                }

                if (reward.unlockedSkinIndex >= 0 && reward.unlockedSkinIndex < CharacterSkinCatalog.LocalSkins.Length)
                {
                    var sk = CharacterSkinCatalog.LocalSkins[reward.unlockedSkinIndex];
                    rewardLine += $"\n★ 恭喜解锁新角色: {sk.chineseName} ({sk.displayName})!";
                }
                else if (!won)
                {
                    rewardLine += "\n提示: 返回主页升级敏捷/力量可轻松反杀!";
                }

                statsSummaryText.verticalOverflow = VerticalWrapMode.Overflow;
                statsSummaryText.text =
                    $"回合: {stats.totalRallies}   最长多拍: {stats.longestRally}   扣杀: {stats.playerSmashes}   完美: {stats.playerPerfects}" +
                    rewardLine;
            }

            if (_rematchBtnText != null)
            {
                bool shouldGuideToHomeUpgrade = !SaveManager.Data.ftueUpgradeDone && SaveManager.Data.totalMatchesPlayed <= 1;
                if (shouldGuideToHomeUpgrade)
                {
                    _rematchBtnText.text = "回主页升级变强 →";
                }
                else
                {
                    _rematchBtnText.text = won
                        ? $"挑战下一关（第 {SaveManager.Data.currentStage} 关）"
                        : $"再战第 {SaveManager.Data.currentStage} 关";
                }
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

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
