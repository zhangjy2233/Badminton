using System.Collections;
using Badminton.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    public class BattleHUDController : MonoBehaviour
    {
        [Header("Scoreboard")]
        public Text playerOneScoreText;
        public Text playerTwoScoreText;
        public Text rallyCountText;
        public GameObject matchPointBadge;

        [Header("Energy Bars")]
        public Image playerOneEnergyFill;
        public Image playerTwoEnergyFill;

        [Header("Serve Prompt")]
        public GameObject servePromptRoot;
        public Text servePromptText;

        [Header("Feedback & Center Banner")]
        public Text feedbackText;
        public CanvasGroup bannerGroup;
        public Text bannerText;

        private Coroutine _feedbackCo;
        private Coroutine _bannerCo;

        private static readonly Color EnergyNormal = new Color(0.24f, 0.88f, 0.44f);
        private static readonly Color EnergyLow = new Color(0.95f, 0.28f, 0.24f);

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        public void SetScore(int p1, int p2, bool isMatchPoint)
        {
            if (playerOneScoreText != null)
            {
                playerOneScoreText.text = p1.ToString();
                SimpleTween.PunchScale(this, playerOneScoreText.transform, Vector3.one * 0.25f, 0.25f);
            }
            if (playerTwoScoreText != null)
            {
                playerTwoScoreText.text = p2.ToString();
                SimpleTween.PunchScale(this, playerTwoScoreText.transform, Vector3.one * 0.25f, 0.25f);
            }
            if (matchPointBadge != null)
                matchPointBadge.SetActive(isMatchPoint);
        }

        public void SetRallyCount(int rally)
        {
            if (rallyCountText != null)
                rallyCountText.text = rally > 0 ? $"RALLY x{rally}" : "";
        }

        public void SetPlayerOneEnergy(float normalized) => UpdateEnergyBar(playerOneEnergyFill, normalized);
        public void SetPlayerTwoEnergy(float normalized) => UpdateEnergyBar(playerTwoEnergyFill, normalized);

        private static void UpdateEnergyBar(Image fill, float normalized)
        {
            if (fill == null) return;
            fill.fillAmount = Mathf.Clamp01(normalized);
            fill.color = normalized <= 0.15f ? EnergyLow : EnergyNormal;
        }

        public void SetServePrompt(bool isPlayerServing, float secondsLeft)
        {
            if (servePromptRoot != null) servePromptRoot.SetActive(true);
            if (servePromptText != null)
            {
                servePromptText.text = isPlayerServing
                    ? $"向上滑动发球 ({Mathf.CeilToInt(secondsLeft)}s)"
                    : "对手发球中...";
            }
        }

        public void HideServePrompt()
        {
            if (servePromptRoot != null) servePromptRoot.SetActive(false);
        }

        public void ShowFeedback(FeedbackMessage msg)
        {
            if (feedbackText == null || msg == FeedbackMessage.None) return;

            string label;
            Color col;
            switch (msg)
            {
                case FeedbackMessage.Super:
                    label = "SUPER SMASH!";
                    col = new Color(1f, 0.42f, 0.08f);
                    break;
                case FeedbackMessage.Perfect:
                    label = "PERFECT!";
                    col = new Color(1f, 0.85f, 0.15f);
                    break;
                case FeedbackMessage.Good:
                    label = "GOOD";
                    col = new Color(0.32f, 0.92f, 0.48f);
                    break;
                case FeedbackMessage.TooEarly:
                    label = "TOO EARLY";
                    col = new Color(0.95f, 0.55f, 0.2f);
                    break;
                case FeedbackMessage.TooLate:
                    label = "LATE";
                    col = new Color(0.95f, 0.45f, 0.25f);
                    break;
                case FeedbackMessage.Out:
                    label = "OUT!";
                    col = new Color(1f, 0.25f, 0.25f);
                    break;
                case FeedbackMessage.In:
                    label = "IN!";
                    col = new Color(0.25f, 0.95f, 0.45f);
                    break;
                default:
                    label = msg.ToString().ToUpperInvariant();
                    col = Color.white;
                    break;
            }

            if (_feedbackCo != null) StopCoroutine(_feedbackCo);
            _feedbackCo = StartCoroutine(FeedbackRoutine(label, col));
        }

        private IEnumerator FeedbackRoutine(string label, Color col)
        {
            feedbackText.gameObject.SetActive(true);
            feedbackText.text = label;
            feedbackText.color = col;
            feedbackText.transform.localScale = Vector3.one * 0.6f;
            SimpleTween.ScaleTo(this, feedbackText.transform, Vector3.one * 1.15f, 0.16f, EaseType.OutBack);
            yield return new WaitForSeconds(0.75f);
            feedbackText.gameObject.SetActive(false);
        }

        public void ShowBanner(string text, Color color, float duration)
        {
            if (bannerGroup == null || bannerText == null) return;
            if (_bannerCo != null) StopCoroutine(_bannerCo);
            _bannerCo = StartCoroutine(BannerRoutine(text, color, duration));
        }

        private IEnumerator BannerRoutine(string text, Color color, float duration)
        {
            bannerGroup.gameObject.SetActive(true);
            bannerText.text = text;
            bannerText.color = color;
            bannerGroup.alpha = 0f;
            bannerGroup.transform.localScale = Vector3.one * 0.75f;

            SimpleTween.FadeCanvasGroup(this, bannerGroup, 1f, 0.18f);
            SimpleTween.ScaleTo(this, bannerGroup.transform, Vector3.one, 0.22f, EaseType.OutBack);

            yield return new WaitForSeconds(Mathf.Max(0.3f, duration));

            SimpleTween.FadeCanvasGroup(this, bannerGroup, 0f, 0.2f);
            yield return new WaitForSeconds(0.22f);
            bannerGroup.gameObject.SetActive(false);
        }
    }
}
