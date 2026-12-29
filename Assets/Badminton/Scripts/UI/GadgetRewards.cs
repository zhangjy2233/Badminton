using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    public sealed partial class GadgetScreen
    {
        bool rewardMode;
        bool skipReveal;

        public static void ShowBag(Transform parent, Font labelFont, GadgetProgress.BagResult result)
        {
            var go = new GameObject("Bag_Reveal",typeof(RectTransform));
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.sizeDelta=new Vector2(1080,1920);
            var view=go.AddComponent<GadgetScreen>();
            view.rewardMode=true;
            view.font=labelFont;
            view.art=GadgetAssets.Load();
            view.frame=rect;
            view.StartCoroutine(view.Reveal(result));
        }

        IEnumerator Reveal(GadgetProgress.BagResult result)
        {
            var audio=BattleAudioManager.Current;
            var bg=Box(frame,"Shade",0,0,4800,4800,Navy,true);
            ButtonFor(bg,()=>skipReveal=true,false);
            var glow=Icon(frame,art.Art("Selection glow"),0,485,780);
            glow.color=new Color(.26f,.65f,1f,.55f);
            string[] colors={"green","blue","purple","golden"};
            string[] titles={"普通球包","超级稀有球包","史诗球包","传奇球包"};
            int tier=Mathf.Clamp(result.type,0,3);
            Label(frame,titles[tier],0,752,820,105,70,White);
            var bag=Icon(frame,art.Art("Bag "+colors[tier]+" def"),0,491,372);
            var coinRow=Box(frame,"BagCoins",0,259,396,91,C("072044"));
            Icon(coinRow.transform,art.Art("ItemIcon_Money_Coin"),-112,0,72);
            Label(coinRow.transform,"+"+result.coins,48,0,228,85,51,Gold);
            var hint=Label(frame,"轻触显示全部",0,-790,780,106,38,White);
            yield return new WaitForSecondsRealtime(.1f);
            if(audio) audio.Play(GameSound.Bag_Appear);
            yield return new WaitForSecondsRealtime(.1f);
            if(audio) audio.Play(GameSound.Bag_ItemLvl2);
            int i=0, count=result.cards.Count;
            int columns=Mathf.Min(count,4);
            foreach(var entry in result.cards)
            {
                var def=GadgetCatalog.Get(entry.Key);
                int n=Mathf.Min(columns,count-(i/columns)*columns);
                float x=(i%columns-(n-1)*.5f)*242;
                float y=57-(i/columns)*265;
                int rarity=(int)def.rarity;
                var panel=Box(frame,"Reward_"+entry.Key,x,y,216,244,White,true);
                panel.raycastTarget=false;
                int style=rarity==4 ? 3 : rarity==3 ? 1 : rarity==2 ? 2 : 0;
                panel.sprite=art.Art("Cards BGs_"+style);
                Icon(panel.transform,BattleHUDController.LoadGadgetSprite(entry.Key),0,42,135);
                Label(panel.transform,def.chineseName,0,-38,208,49,27,White);
                Label(panel.transform,"×"+entry.Value,0,-84,190,64,40,Gold);
                float time=0;
                while(time<.5f && !skipReveal)
                {
                    time+=Time.unscaledDeltaTime;
                    float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(time/.5f));
                    panel.transform.localScale=Vector3.one*t;
                    bag.transform.localScale=Vector3.one*(1f+.06f*Mathf.Sin(Mathf.PI*t));
                    yield return null;
                }
                panel.transform.localScale=Vector3.one;
                if(audio && !skipReveal) audio.PlayReveal(rarity);
                i++;
            }
            bag.transform.localScale=Vector3.one;
            if(audio) audio.Play(GameSound.Bag_Disappear);
            hint.gameObject.SetActive(false);
            ActionButton(frame,"CollectBag","收下",0,-795,608,130,Lime,()=>
            {
                Destroy(gameObject);
            });
        }
    }
}
