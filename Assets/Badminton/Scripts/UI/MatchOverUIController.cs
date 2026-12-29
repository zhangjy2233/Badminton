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
        private bool coinsShown,skillsShown;

        private void Awake()
        {
            if (rematchButton != null)
            {
                rematchButton.onClick.RemoveAllListeners();
                rematchButton.OnGameClick(() => OnRematchClicked?.Invoke());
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
            _homeButton.OnGameClick(() => OnHomeClicked?.Invoke());

            Image img = clone.GetComponent<Image>();
            if (img != null) img.color = new Color(0.20f, 0.34f, 0.56f, 1f);

            Text txt = clone.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = "返回主页";
                txt.color = Color.white;
            }

            void Place(RectTransform rect, float y, float w, float h)
            {
                if (!rect) return;
                rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
                rect.anchoredPosition=new Vector2(0,y);
                rect.sizeDelta=new Vector2(w,h);
            }
            void Caption(Text text,int fontSize)
            {
                if(!text)return;
                text.fontStyle=FontStyle.Normal;
                text.fontSize=fontSize;
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=22;
                text.resizeTextMaxSize=fontSize;
                text.alignment=TextAnchor.MiddleCenter;
                text.raycastTarget=false;
                foreach(var effect in text.GetComponents<Shadow>())effect.enabled=false;
            }
            var art=GadgetAssets.Load();
            if(panelRect)
            {
                Place(panelRect,0,884,872);
                var panel=panelRect.GetComponent<Image>();
                if(panel)
                {
                    panel.sprite=art.Art("RB_128px");
                    panel.type=Image.Type.Sliced;
                    panel.color=new Color(.049f,.137f,.284f,.989f);
                }
            }
            if(titleText)Place(titleText.rectTransform,335,820,105);
            if(finalScoreText)Place(finalScoreText.rectTransform,222,800,110);
            if(statsSummaryText)
            {
                Place(statsSummaryText.rectTransform,10,810,278);
                statsSummaryText.lineSpacing=1.14f;
            }
            Caption(titleText,59);
            Caption(finalScoreText,83);
            Caption(statsSummaryText,33);
            Caption(_rematchBtnText,38);
            Caption(txt,36);
            Place(rematchButton.GetComponent<RectTransform>(),-208,660,112);
            Place(clone.GetComponent<RectTransform>(),-340,660,104);
            foreach(var button in new[]{rematchButton,_homeButton})
            {
                var face=button.GetComponent<Image>();
                if(!face)continue;
                face.sprite=art.Art("RB_128px");
                face.type=Image.Type.Sliced;
                face.pixelsPerUnitMultiplier=2.6f;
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
            coinsShown=reward.totalCoinsEarned>0;
            skillsShown=reward.skillPoints>0;
            if(coinsShown || skillsShown) StartCoroutine(RevealRewards(reward));

            if (titleText != null)
            {
                if (stage.stageNumber > 0)
                {
                    titleText.text = won
                        ? (stage.isBossStage ? $"首领击破！第 {stage.stageNumber} 关通关" : $"第 {stage.stageNumber} 关 通关！")
                        : $"第 {stage.stageNumber} 关 惜败";
                }
                else
                {
                    titleText.text = won ? "比赛胜利！" : "惜败对手";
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
                    if (reward.coinBonus>0) parts+=$"  加成 +{reward.coinBonus}";
                    if (reward.bag!=null) parts+=$"  球包 +{reward.bag.coins}";
                    rewardLine = $"\n获得金币 +{reward.totalCoinsEarned}（{parts}）\n金币余额 {SaveManager.Data.coins}";
                    if(reward.skillPoints>0)rewardLine+="     技能点 +"+reward.skillPoints;
                }

                if (reward.unlockedSkinIndex >= 0 && reward.unlockedSkinIndex < CharacterSkinCatalog.LocalSkins.Length)
                {
                    var sk = CharacterSkinCatalog.LocalSkins[reward.unlockedSkinIndex];
                    rewardLine += $"\n解锁新角色 {sk.chineseName}！";
                }
                else if (!won)
                {
                    rewardLine += "\n回到主页可升级敏捷和力量";
                }

                if (reward.bag!=null && reward.bag.cards.Count>0)
                    rewardLine += "\n本场获得 "+reward.bag.cards.Count+" 种道具卡，已加入收藏";
                statsSummaryText.resizeTextForBestFit = true;
                statsSummaryText.resizeTextMinSize = 22;
                statsSummaryText.resizeTextMaxSize = statsSummaryText.fontSize;
                statsSummaryText.verticalOverflow = VerticalWrapMode.Truncate;
                statsSummaryText.text =
                    $"回合 {stats.totalRallies}    最长连打 {stats.longestRally} 拍    扣杀 {stats.playerSmashes}    完美 {stats.playerPerfects}" +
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

        System.Collections.IEnumerator RevealRewards(MatchRewardResult reward)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            var audio=BattleAudioManager.Current;
            if(audio && coinsShown) audio.PlayCurrency(RewardCurrency.Coins,false);
            if(skillsShown)
            {
                yield return new WaitForSecondsRealtime(.22f);
                if(audio) audio.PlayCurrency(RewardCurrency.SkillPoints,false);
            }
            if(reward.bag==null) yield break;
            yield return new WaitForSecondsRealtime(0.6f);
            GadgetScreen.ShowBag(transform,statsSummaryText.font,reward.bag);
        }

        public void Hide()
        {
            if(BattleAudioManager.Current)
            {
                if(coinsShown) BattleAudioManager.Current.PlayCurrency(RewardCurrency.Coins,true);
                if(skillsShown) BattleAudioManager.Current.PlayCurrency(RewardCurrency.SkillPoints,true);
            }
            coinsShown=skillsShown=false;
            var overlay=transform.Find("Bag_Reveal");
            if(overlay) Destroy(overlay.gameObject);
            gameObject.SetActive(false);
        }
    }
}
