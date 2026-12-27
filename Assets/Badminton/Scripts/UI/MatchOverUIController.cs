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

        private void Awake()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveAllListeners();
                rematchButton.onClick.AddListener(() => OnRematchClicked?.Invoke());
            }
        }

        public void Show(MatchSummaryStats stats)
        {
            gameObject.SetActive(true);
            bool won = stats.winner == PlayerType.PlayerOne;

            if (titleText != null)
            {
                titleText.text = won ? "VICTORY!" : "DEFEAT";
                titleText.color = won ? new Color(1f, 0.84f, 0.18f) : new Color(1f, 0.35f, 0.3f);
            }
            if (finalScoreText != null)
            {
                finalScoreText.text = $"{stats.playerOneScore}  -  {stats.playerTwoScore}";
            }
            if (statsSummaryText != null)
            {
                statsSummaryText.text =
                    $"回合数: {stats.totalRallies}    最长多拍: {stats.longestRally}\n" +
                    $"扣杀: {stats.playerSmashes}    完美击球: {stats.playerPerfects}    网前吊球: {stats.playerDropshots}";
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
