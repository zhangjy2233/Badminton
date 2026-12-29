using System;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    // The original GearTabView uses four pages under an equipped rack and a live character preview.
    public sealed partial class GadgetScreen : MonoBehaviour
    {
        static readonly string[] Tabs={"属性","拍线","球鞋","饮料"};
        static readonly string[] StatBgs={"Stat Agi gradient","Stat Endu gradient","Stat Power gradient","Stat Tech gradient"};
        static readonly string[] StatIcons={"Stat Agil ico","Stat Endu ico","Stat power ico","Stat Tech ico"};
        static readonly string[] Stats={"敏捷","耐力","力量","技术"};
        static readonly string[] Symbols={"Stat power ico","Icon_Gear_cordagesAlt_256","Icon_Gear_Shoes_256","Icon_Gear_Drinks_256"};
        static readonly GadgetCategory[] Slots={GadgetCategory.Strings,GadgetCategory.Shoes,GadgetCategory.Drinks};
        static readonly Color Ink=C("17345D"), Ocean=C("1376C7"), Navy=C("0D2952"), Lime=C("25AB63"), Gold=C("FFD95E"), White=Color.white;
        static Color C(string h) { ColorUtility.TryParseHtmlString("#"+h,out Color c);return c; }
        GadgetAssets art;
        Font font;
        MatchController match;
        RectTransform frame, page, modal;
        int current=1;
        PlayerSaveData Data => SaveManager.Data;

        public static void Open(MatchController match,Font font)
        {
            var go=new GameObject("GadgetsScreen",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=490;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1080,1920);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var ui=go.AddComponent<GadgetScreen>();
            ui.match=match;
            ui.font=font;
            ui.art=GadgetAssets.Load();
            ui.Box(go.transform,"Court",0,0,5000,5000,new Color(0.015f,0.06f,0.16f,0.46f),true);
            ui.frame=ui.Node(go.transform,"GearTabView",0,0,1080,1920);
            match.homeUI.gameObject.SetActive(false);
            match.audioManager?.PlayStore();
            match.cameraController?.SetWardrobeShowcaseView(true);
            ui.Draw(GadgetProgress.Open(ui.Data)?1:0);
        }
        static void Remove(RectTransform t) { if(t){t.gameObject.SetActive(false);Destroy(t.gameObject);} }
        void Close()
        {
            if(modal){Remove(modal);modal=null;return;}
            match.cameraController?.SetHomeShowcaseView();
            match.homeUI.Show();
            match.ApplySavedPlayerProfile();
            Destroy(gameObject);
        }
        void Update()
        {
            if(rewardMode) return;
            if(!match || !match.IsInHomeMenu){Destroy(gameObject);return;}
            if(Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        // Coordinates are centres in the 1080 x 1920 portrait layout.
        RectTransform Node(Transform parent,string name,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x,y);
            return t;
        }
        Image Box(Transform p,string n,float x,float y,float w,float h,Color color,bool square=false)
        {
            var img=Node(p,n,x,y,w,h).gameObject.AddComponent<Image>();
            if(!square){img.sprite=art.Art("RB_128px");img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=2.4f;}
            img.color=color;
            return img;
        }
        Image Icon(Transform p,Sprite sprite,float x,float y,float size)
        {
            var img=Box(p,"Image",x,y,size,size,White,true);
            img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
            return img;
        }
        Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color color)
        {
            var txt=Node(p,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            txt.font=font;txt.fontSize=size;txt.color=color;
            txt.resizeTextForBestFit=true;txt.resizeTextMinSize=Mathf.Max(16,size-10);txt.resizeTextMaxSize=size;
            txt.alignment=TextAnchor.MiddleCenter;txt.text=value;txt.raycastTarget=false;
            return txt;
        }
        Button ButtonFor(Image image,Action click,bool playClick=true)
        {
            var b=image.gameObject.AddComponent<Button>();
            b.targetGraphic=image;
            if(playClick)b.OnGameClick(()=>click());
            else b.onClick.AddListener(()=>click());
            return b;
        }
        Button ActionButton(Transform p,string n,string value,float x,float y,float w,float h,Color color,Action action)
        {
            Box(p,n+" Shadow",x,y-7,w,h,Navy);
            var img=Box(p,n,x,y,w,h,color);
            if (art.info && (n=="Equip" || n=="Upgrade" && color==Lime))
            {
                var skin=art.Original(art.info,n=="Equip"?"RB_gradientblue128":"Button green");
                if(skin){img.sprite=skin;img.color=White;}
            }
            Label(img.transform,value,0,1,w-24,h-6,36,White);
            return ButtonFor(img,action,n!="Upgrade");
        }
        void Draw(int tab)
        {
            current=tab;Remove(page);Remove(modal);modal=null;
            page=Node(frame,"Page",0,0,1080,1920);
            Box(page,"Top",0,902,1100,162,Navy,true);
            Label(page,"属性与道具",-323,880,345,84,48,White);
            Icon(page,art.Art("ItemIcon_Money_Coin"),125,882,66);
            Label(page,Data.coins.ToString(),272,882,230,70,42,Gold);
            var close=Box(page,"Close",450,881,88,88,Ocean);
            Icon(close.transform,art.Art("Cross ico 128"),0,0,44);
            ButtonFor(close,Close);
            var stat=Data.ToStatsProfile();
            var power=Box(page,"Panelpower",-379,692,226,180,Navy);
            Label(power.transform,"综合属性",0,37,202,60,31,C("AADCFF"));
            Label(power.transform,(stat.powerLevel+stat.enduranceLevel+stat.agilityLevel+stat.techniqueLevel).ToString(),0,-25,200,90,64,Gold);
            var rack=Box(page,"Gear player rack",0,340,862,230,new Color(.045f,.12f,.26f,.88f));
            for(int i=0;i<3;i++)
            {
                int k=i+1;
                string id=Data.ToGadgetLoadout().GetSlot(Slots[i]);
                float x=(i-1)*270;
                var slot=Box(rack.transform,"Slot"+k,x,0,226,196,C("264F80"));
                var originalSlot=art.Original(art.emptySlot,"RB_128px_Medium_outline");
                if(originalSlot) {
                    var edge=Box(slot.transform,"Border",0,0,226,196,C("5582B5"));
                    edge.sprite=originalSlot;edge.raycastTarget=false;
                }
                var def=GadgetCatalog.Get(id);
                if(def!=null)
                {
                    Icon(slot.transform,BattleHUDController.LoadGadgetSprite(id),0,16,142);
                    Label(slot.transform,"Lv."+GadgetProgress.Find(Data,id).level,0,-65,204,52,31,Gold);
                }
                else
                {
                    Icon(slot.transform,art.Art(Symbols[k]),0,18,110);
                    Label(slot.transform,Tabs[k],0,-63,212,52,31,C("C5E3FF"));
                }
                ButtonFor(slot,()=>{Draw(k);if(def!=null)Details(def);});
            }
            var sheet=Box(page,"DownPanel",0,-368,1030,1116,C("E9F5FF"));
            var original=art.screen.transform.Find("Root/Panels/DownPanel/Root")?.GetComponent<Image>();
            if(original && original.sprite){sheet.sprite=original.sprite;sheet.type=Image.Type.Sliced;}
            for(int i=0;i<4;i++)
            {
                int k=i;
                var btn=Box(page,"Tab"+i,(i-1.5f)*249,119,244,110,i==tab?Ocean:Navy);
                Icon(btn.transform,art.Art(Symbols[i]),-67,0,70);
                Label(btn.transform,Tabs[i],37,0,138,70,38,i==tab?Gold:White);
                ButtonFor(btn,()=>Draw(k));
                if(i==tab) Box(btn.transform,"Focus",0,-49,193,9,Gold);
            }
            if(tab==0){StatsPage();return;}
            var list=GadgetCatalog.GetByCategory(Slots[tab-1]);
            int owned=0;
            foreach(var d in list) if(GadgetProgress.Find(Data,d.id)!=null)owned++;
            Label(page,Tabs[tab]+"收藏  "+owned+" / "+list.Count,-282,9,430,74,36,Ink);
            Label(page,GadgetProgress.Open(Data)?"获胜开球包，收集道具卡":"第 "+GadgetDatabase.Instance.unlock+" 章开启收集",205,9,536,70,30,Ocean);
            for(int i=0;i<list.Count;i++) Card(list[i],(i%4-1.5f)*244,-179-(i/4)*287);
        }

        void StatsPage()
        {
            Label(page,"基础属性",-280,3,405,70,39,Ink);
            Icon(page,art.Original(art.statItems[0],"Skillpoint ico"),163,5,56);
            Label(page,"技能点  "+Data.skillPoints,324,3,274,70,35,Ocean);
            string[] info={"移动速度和飞扑恢复","体力回复与消耗","杀球速度与后场距离","吊球、发球与落点控制"};
            for(int i=0;i<4;i++)
            {
                int k=i,lv=Data.GetStatLevel(i),cost=SaveManager.GetStatUpgradeCost(lv);
                var row=Box(page,"Stat"+i,0,-149-i*207,954,176,White);
                var back=Box(row.transform,"StatIcon",-394,19,112,112,Ocean);
                var gradient=art.Original(art.statItems[i],StatBgs[i]);
                if(gradient){back.sprite=gradient;back.type=Image.Type.Simple;back.color=White;}
                Icon(row.transform,art.Original(art.statItems[i],StatIcons[i]),-394,19,89);
                Label(row.transform,Stats[i]+"   Lv."+lv,-135,38,385,74,41,Ink);
                Label(row.transform,info[i],-135,-21,389,56,29,Ocean);
                Box(row.transform,"Track",-216,-63,438,14,C("D0E3EE"));
                if(lv>0)Box(row.transform,"Fill",-435+219*lv/25f,-63,438*lv/25f,14,Lime);
                var b=ActionButton(row.transform,"UpgradeStat",cost<0?"已满级":(SaveManager.CanUpgradeStat(i)?"升级  ":"需要  ")+cost+" 点",270,1,340,110,SaveManager.CanUpgradeStat(i)?Lime:Ocean,()=>{
                    if(SaveManager.TryUpgradeStat(k)){match.audioManager?.Play(GameSound.StatsUpgrade);match.ApplySavedPlayerProfile();Draw(0);}
                });
                b.interactable=SaveManager.CanUpgradeStat(i);
            }
            Label(page,GadgetProgress.Open(Data)?"获胜可得技能点，每项属性最高 25 级":"第 "+GadgetDatabase.Instance.unlock+" 章开启道具，当前第 "+GadgetProgress.Area(Data)+" 章",0,-888,940,58,30,Ink);
        }

        void Card(GadgetDefinition def,float x,float y)
        {
            var card=GadgetProgress.Find(Data,def.id);
            bool equipped=Data.ToGadgetLoadout().GetSlot(def.category)==def.id;
            var button=Box(page,def.id,x,y,212,252,White);
            int idx=def.rarity==ItemRarity.Legendary?3:def.rarity==ItemRarity.Epic?1:def.rarity==ItemRarity.SuperRare?2:0;
            var original=art.Card(def.id,false);
            string style=new[]{"Grey","Purple","Blue","Gold"}[idx];
            var bg=original.transform.Find("BGs/"+style)?.GetComponent<Image>();
            button.sprite=bg && bg.sprite?bg.sprite:art.Art("Cards BGs_"+idx);
            button.type=Image.Type.Simple;
            var t=button.transform;
            if(equipped){var outline=button.gameObject.AddComponent<Outline>();outline.effectColor=Lime;outline.effectDistance=new Vector2(6,-6);}
            var icon=Icon(t,BattleHUDController.LoadGadgetSprite(def.id),0,27,147);
            if(card==null)icon.color=new Color(.56f,.62f,.72f,.81f);
            string title=def.chineseName.Split('(')[0];
            var label=Label(t,title,0,-52,200,50,28,White);
            label.gameObject.AddComponent<Outline>().effectDistance=new Vector2(2,-2);
            var bar=Box(t,"Progress",0,-95,188,40,Navy);
            if(card!=null)
            {
                var cost=GadgetDatabase.Instance.Next(def,card.level);
                float pct=cost==null?1:Mathf.Clamp01((float)card.cards/cost.cards);
                if(pct>0) Box(bar.transform,"Fill",90*(pct-1),0,180*pct,32,pct>=1?Lime:Ocean);
                Label(bar.transform,cost==null?"已满级":card.cards+" / "+cost.cards,0,0,174,41,25,White);
                var chip=Box(t,"Level",-54,97,93,44,Navy);
                Label(chip.transform,"Lv."+card.level,0,0,92,44,25,White);
                if(equipped||card.isNew)
                {
                    var status=Box(t,"Status",53,97,96,44,equipped?Lime:C("E95149"));
                    Label(status.transform,equipped?"已装备":"新",0,0,95,43,23,White);
                }
            }
            else
            {
                Icon(t,art.Art("Locker ico"),62,80,57);
                Label(bar.transform,"未收集",0,0,174,40,24,C("C2D5EC"));
            }
            ButtonFor(button,()=>Details(def),false);
        }

        string Effect(GadgetDefinition def,int level)
        {
            string text=GadgetCatalog.FormatDescription(def,level);
            return text.Substring(text.IndexOf('：')+1);
        }
        static (string title,string icon,string suffix) StatField(string key)
        {
            switch(key)
            {
                case "agility": return ("敏捷","Stat Agil ico","");
                case "agility_bonus": return ("每层敏捷","Stat Agil ico","");
                case "agility_malus": return ("敏捷减益","Stat Agil ico","");
                case "agility_speed": return ("移动速度","Stat Agil ico"," m/s");
                case "endurance": return ("耐力","Stat Endu ico","");
                case "endurance_malus": return ("耐力减益","Stat Endu ico","");
                case "power": return ("力量","Stat power ico","");
                case "power_bonus": return ("每层力量","Stat power ico","");
                case "power_malus": return ("力量减益","Stat power ico","");
                case "technique": return ("技术","Stat Tech ico","");
                case "technique_malus": return ("技术减益","Stat Tech ico","");
                case "coins_bonus": return ("金币加成","ItemIcon_Money_Coin","%");
                case "all_stats": return ("全部属性","Icon_Skill_flat_256","");
                case "amount_of_points": return ("持续分数","Ico volant Styl"," 分");
                case "duration": return ("持续时间","Icon_Timer"," 秒");
                case "jump_duration": return ("飞扑用时","Icon_Timer"," 秒");
                case "max_cumulative": return ("叠加上限","Special skill ico"," 层");
                case "sabotage_duration": return ("干扰时间","Icon_Timer"," 秒");
                case "sabotage_amount": return ("对手全属性","Icon_Skill_flat_256","");
                case "sabotage_multiplier": return ("干扰增幅","Percent ico","%");
                case "sabotage_cancel": return ("干扰抵抗","Percent ico","%");
                case "energy_reduction": return ("体力减耗","Stat Endu ico","%");
                case "threshold": return ("体力门槛","threshold_ico","%");
                case "malus_proba": return ("削弱概率","clover_256","%");
                case "bonus": return ("随机增益","Icon_Skill_flat_256","");
                case "malus": return ("随机减益","Icon_Skill_flat_256","");
                case "bonus_chances": return ("增益概率","clover_256","%");
                case "malus_chances": return ("减益概率","clover_256","%");
                default: throw new InvalidOperationException("Missing gadget detail "+key);
            }
        }

        public static string StatValue(GadgetDefinition def,string key,int level)
        {
            float value=def.Eval(key,level);
            var field=StatField(key);
            if(field.suffix=="%" && key!="bonus_chances" && key!="malus_chances" && key!="coins_bonus")value*=100;
            return value.ToString("0.##")+field.suffix;
        }

        void Comparison(Transform root,GadgetDefinition def,int level,float top,GadgetDatabase.Curve[] rows,bool hasNext)
        {
            var head=Box(root,"Values",0,top-493,818,70,Navy);
            Label(head.transform,"效果数值",-218,0,298,52,30,White);
            Label(head.transform,"Lv."+level,48,0,218,52,31,White);
            Label(head.transform,hasNext?"Lv."+(level+1):"已满级",282,0,224,52,31,Gold);
            for(int i=0;i<rows.Length;i++)
            {
                var key=rows[i].key;
                var field=StatField(key);
                var line=Box(root,key,0,top-575-80*i,818,76,i%2==0?White:C("E4F0FE"));
                var bg=Box(line.transform,"Type",-350,0,58,58,Ocean);
                Icon(bg.transform,art.Art(field.icon),0,0,46);
                Label(line.transform,field.title,-191,0,238,58,31,Ink);
                string before=StatValue(def,key,level);
                Label(line.transform,before,48,0,208,58,33,Ink);
                string after=hasNext?StatValue(def,key,level+1):"—";
                if(hasNext && before!=after)Icon(line.transform,art.Art("Arrow upgrade ico"),161,0,35);
                Label(line.transform,after,282,0,212,58,34,hasNext && before!=after?C("087B55"):Ink);
            }
        }

        void Details(GadgetDefinition def)
        {
            Remove(modal);
            modal=Node(frame,art.info.name,0,0,1080,1920);
            var shade=Box(modal,"Shade",0,0,5000,5000,new Color(.01f,.04f,.13f,.77f),true);
            ButtonFor(shade,Close);
            var entry=Array.Find(GadgetDatabase.Instance.items,x=>x.id==def.id);
            var rows=Array.FindAll(entry.curves,x=>!x.unbound);
            float top=441+rows.Length*40;
            var panel=Box(modal,"Details",0,0,918,top*2,C("F2FAFF"));
            var t=panel.transform;
            var card=GadgetProgress.Find(Data,def.id);
            int lv=card?.level??def.minLevel;
            var cost=GadgetDatabase.Instance.Next(def,lv);
            string name=def.chineseName.Split('(')[0];
            var header=Box(t,"Title",0,top-86,880,131,Navy);
            Label(header.transform,name,0,0,660,90,51,White);
            var quit=Box(header.transform,"Dismiss",366,0,88,88,Ocean);
            Icon(quit.transform,art.Art("Cross ico 128"),0,0,42);
            ButtonFor(quit,Close);
            int rarity=(int)def.rarity;
            var cardBg=Box(t,"Item",-285,top-304,222,258,White,true);
            cardBg.sprite=art.Art("Cards BGs_"+(rarity==4?3:rarity==3?1:rarity==2?2:0));
            Icon(cardBg.transform,BattleHUDController.LoadGadgetSprite(def.id),0,0,187);
            Label(t,CharacterSkinCatalog.GetRarityLabel(def.rarity)+"   ·   "+def.shortEffectZh,120,top-217,528,78,35,Ocean);
            Label(t,Effect(def,lv),123,top-344,532,179,31,Ink);
            Comparison(t,def,lv,top,rows,cost!=null);
            float priceY=249-top,actionY=120-top;
            if(card==null)
            {
                Label(t,GadgetProgress.Open(Data)?"尚未收集，赢得比赛可从球包获得":"到达第 "+GadgetDatabase.Instance.unlock+" 章后，赢得比赛可获得道具卡",0,priceY,839,94,35,Ink);
                ActionButton(t,"Back","返回",0,actionY,558,116,Ocean,Close);
                return;
            }
            if(card.isNew){card.isNew=false;SaveManager.Save();}
            bool equipped=Data.ToGadgetLoadout().GetSlot(def.category)==def.id;
            Label(t,cost==null?"已达到最高等级":$"卡片  {card.cards} / {cost.cards}        金币  {Data.coins} / {cost.coins}",0,priceY,848,80,34,Ink);
            ActionButton(t,"Equip",equipped?GadgetDatabase.Localize("gadget_unequip","卸下"):"装备",-212,actionY,381,126,Ocean,()=>{
                if(GadgetProgress.Equip(Data,def.id)){SaveManager.Save();match.ApplySavedPlayerProfile();Draw(current);}
            });
            bool ready=cost!=null && card.cards>=cost.cards && Data.coins>=cost.coins;
            string title=cost==null?"已满级":card.cards<cost.cards?"卡片不足":Data.coins<cost.coins?"金币不足":GadgetDatabase.Localize("gadget_upgrade","升级")+"  "+cost.coins;
            var b=ActionButton(t,"Upgrade",title,212,actionY,381,126,ready?Lime:C("8296AD"),()=>{
                if(GadgetProgress.Upgrade(Data,def.id)){SaveManager.Save();match.ApplySavedPlayerProfile();match.audioManager?.PlayGadget(true);Draw(current);Details(def);}
            });
            b.interactable=ready;
        }
    }
}
