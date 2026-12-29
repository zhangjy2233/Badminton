using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Badminton.Battle;

public static class GadgetChecks
{
    static void Check(bool value,string message)
    {
        if(!value) throw new Exception("Gadget check failed: "+message);
    }
    [MenuItem("Badminton/Test gadgets")]
    public static void Run()
    {
        var state=UnityEngine.Random.state;
        try{RunCore();}
        finally{UnityEngine.Random.state=state;}
    }
    static void RunCore()
    {
        var db=GadgetDatabase.Instance;
        var sample=new PlayerSaveData{coins=7,skillPoints=329*4};
        for(int i=0;i<4;i++) {
            for(int level=0;level<25;level++)
                Check(SaveManager.SpendSkillPoints(sample,i) && sample.GetStatLevel(i)==level+1,"attribute "+i+" level "+level);
            Check(!SaveManager.SpendSkillPoints(sample,i),"level cap");
        }
        Check(sample.coins==7 && sample.skillPoints==0 && sample.ftueUpgradeDone,"skill point currency");
        Check(SaveManager.SkillBox(false,.149f)==4 && SaveManager.SkillBox(true,.15f)==5,"skill boxes");
        Check(!SaveManager.SpendSkillPoints(new PlayerSaveData {coins=100000},0),"no coin substitution");
        var a=GadgetAssets.Load();
        GadgetRules.Load(a);
        Check(GadgetRules.EffectCount==49 && GadgetRules.TriggerCount==16,"rule graph");
        Check(a && a.upgrade && a.activate && a.disabled && a.screen && a.popup && a.battlePopup,"assets");
        Check(GadgetCatalog.All.Count==34 && db.items.Sum(x=>x.curves.Length)==79,"catalog");
        Check(db.items.Sum(x=>x.curves.Count(c=>!c.unbound))==77,"linked values");
        Check(db.items.Count(x=>GadgetRules.Get(x.id).inGameShowTriggerCount==1)==7,"live counters");
        foreach(var item in db.items)
            foreach(var c in item.curves.Where(c=>!c.unbound))
                for(int lv=item.start;lv<=13;lv++)
                    Check(!string.IsNullOrEmpty(GadgetScreen.StatValue(GadgetCatalog.Get(item.id),c.key,lv)),"value "+item.id);
        var d=new PlayerSaveData {currentStage=1,coins=10000000};
        GadgetProgress.Initialize(d,false);
        Check(!GadgetProgress.Open(d) && GadgetProgress.Reward(d)=="","area gate");
        d.currentStage=11;
        Check(GadgetProgress.Open(d) && GadgetProgress.Reward(d).Length>0,"win bag");
        d.gadgetCards.Clear();
        int upgrades=0;
        foreach(var def in GadgetCatalog.All)
        {
            Check(a.Card(def.id,false) && a.Card(def.id,true) && Resources.Load<Texture2D>("GadgetIcons/"+def.id),def.id);
            Check(a.Card(def.id,false).GetComponent<UnityEngine.UI.Button>()!=null,"card button "+def.id);
            var c=new GadgetCard{id=def.id,level=def.minLevel};
            d.gadgetCards.Add(c);
            Check(!GadgetProgress.Upgrade(d,def.id),"empty cards");
            while(c.level<13)
            {
                var cost=db.Next(def,c.level);
                int prev=c.level;
                c.cards=cost.cards;
                d.coins=cost.coins-1;
                Check(!GadgetProgress.Upgrade(d,def.id)&&c.cards==cost.cards,"insufficient funds");
                d.coins++;
                Check(GadgetProgress.Upgrade(d,def.id)&&c.cards==0&&d.coins==0&&c.level==prev+1,"upgrade "+def.id);
                Check(!GadgetCatalog.FormatDescription(def,c.level).Contains("{"),"format "+def.id);
                upgrades++;
            }
            Check(!GadgetProgress.Upgrade(d,def.id),"max level");
        }
        var saved=JsonUtility.FromJson<PlayerSaveData>(JsonUtility.ToJson(d));
        GadgetProgress.Initialize(saved,true);
        Check(saved.gadgetCards.Count==34,"save");
        foreach(var k in new[]{"shoes_messenger","strings_rookie","drink_coffee"})
            Check(GadgetProgress.Equip(saved,k),"equip "+k);
        GadgetProgress.Find(saved,"shoes_messenger").level=12;
        GadgetProgress.Find(saved,"strings_rookie").level=1;
        GadgetProgress.Find(saved,"drink_coffee").level=5;
        var sys=new GadgetRuntimeSystem();
        const PlayerType one=PlayerType.PlayerOne,two=PlayerType.PlayerTwo;
        sys.SetLoadout(one,saved.ToGadgetLoadout());
        sys.OnMatchStart(null,null);
        var mods=sys.GetModifiers(one);
        Check(mods.agilityLevelDelta==12 && mods.powerLevelDelta==5,"independent levels "+mods.agilityLevelDelta+" "+mods.powerLevelDelta);
        sys.Tick(12.1f,null,null,true);
        Check(sys.GetModifiers(one).agilityLevelDelta==8,"coffee duration");
        sys.SetLoadout(one,new GadgetLoadout {drinkId="drink_uncle",level=5});
        sys.OnMatchStart(null,null);
        for(int i=0;i<24;i++)
        {
            sys.OnNewPointStart(null,null);
            mods=sys.GetModifiers(one);
            Check(new[]{mods.agilityLevelDelta,mods.powerLevelDelta,mods.enduranceLevelDelta,mods.techniqueLevelDelta}.Count(x=>Mathf.Abs(x)>0)==1,"brew");
            sys.OnPointEnded(one,null,null,3);
            Check(sys.GetModifiers(one).powerLevelDelta==0,"brew reset");
        }
        sys.SetLoadout(one,new GadgetLoadout{stringsId="strings_wise",level=5});
        sys.OnMatchStart(null,null);
        sys.OnPointEnded(one,null,null,3);
        Check(sys.GetModifiers(one).powerLevelDelta==0,"wise long");
        sys.OnPointEnded(one,null,null,1.8f);
        Check(sys.GetModifiers(one).powerLevelDelta>0,"wise short");
        sys.SetLoadout(two,new GadgetLoadout{drinkId="drink_poison",level=8});
        sys.OnMatchStart(null,null);
        Check(sys.GetModifiers(one).disabledGadgetSlotName=="Strings","poison");
        for(int i=0;i<3;i++)sys.OnPointEnded(two,null,null,4);
        Check(string.IsNullOrEmpty(sys.GetModifiers(one).disabledGadgetSlotName),"poison expiry");
        Check(GadgetProgress.Equip(saved,"strings_rookie") && saved.ToGadgetLoadout().stringsId=="","unequip");
        var legacy=new PlayerSaveData {equippedStringsId="strings_wise",gadgetLevel=7};
        GadgetProgress.Initialize(legacy,true);
        Check(GadgetProgress.Open(legacy) && legacy.ToGadgetLoadout().stringsLevel==7,"legacy");
        Debug.Log("[Gadgets] PASS upgrades="+upgrades+" icons=34 cards=68 slots=3 save, migration, timed, random, points and poison");
    }
}
