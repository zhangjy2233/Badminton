using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Badminton.Battle;

public static class GadgetAssetBuild
{
    [MenuItem("Badminton/Refresh gadget assets")]
    public static void Refresh()
    {
        const string root="Assets/Badminton/";
        const string path=root+"Resources/Gadgets/Views.asset";
        T Read<T>(string relative) where T:UnityEngine.Object
        {
            var o=AssetDatabase.LoadAssetAtPath<T>(root+relative);
            if (!o) throw new Exception("Missing gadget asset "+relative);
            return o;
        }
        GameObject Prefab(string key) => Read<GameObject>("Prefabs/UI/"+key+".prefab");
        var a=AssetDatabase.LoadAssetAtPath<GadgetAssets>(path);
        if (!a) {a=ScriptableObject.CreateInstance<GadgetAssets>();AssetDatabase.CreateAsset(a,path);}
        var db=JsonUtility.FromJson<GadgetDatabase>(Read<TextAsset>("Resources/Gadgets/Database.json").text);
        a.catalog=AssetDatabase.FindAssets("t:GadgetSource",new[]{root+"Data/Catalog"})
            .Select(g=>AssetDatabase.LoadAssetAtPath<GadgetSource>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(x=>x).OrderBy(x=>x.name,StringComparer.Ordinal).ToArray();
        if(a.catalog.Length<203) throw new Exception("Incomplete gadget catalog "+a.catalog.Length);
        a.screen=Prefab("Home/Cadre_Gadgets_Stats");
        a.popup=Prefab("Home/GadgetPopupCanvas");
        a.battlePopup=Prefab("Battle/GadgetPopupCanvas");
        a.statLine=Prefab("Common/Gear effect");
        a.info=Prefab("Home/Cadre_Gear_modal");
        a.bagReveal=Prefab("Home/Bag_Reveal");
        a.itemReveal=Prefab("Home/Single_Item_Reveal");
        a.compareStats=Prefab("Home/Cadre_CompareStats");
        a.emptySlot=Prefab("Common/Card empty slot");
        a.effectText=Prefab("Common/GearEffectDescription");
        a.positiveTag=Prefab("Common/Tag Ingame Bonus");
        a.negativeTag=Prefab("Common/Tag Ingame Malus");
        a.statItems=new[]{"Agility","Endurance","Power","Technique"}.Select(x=>Prefab("Common/StatsStoreItemUI"+x)).ToArray();
        a.rewardCards=new[]{"Coin","Gems","Skillpoint","Skipit"}.Select(x=>Prefab("Common/Card "+x)).ToArray();
        a.gadgetOffers=new[]{"Gadget small shop","Royal gadget pack pop up","Royal gadget pack shop","ShopItem Deal Gadget"}.Select(x=>Prefab("Common/"+x)).ToArray();
        if (!a.Original(a.info,"Button green") || !a.Original(a.positiveTag,"Arrow upgrade ico") ||
            !a.Original(a.negativeTag,"Arrow downgrade ico") || !a.Original(a.emptySlot,"Background") ||
            !a.Original(a.bagReveal,"Logo badm2") || !a.Original(a.itemReveal,"Logo badm2"))
            throw new Exception("Broken original gadget artwork reference");
        a.tags=new[]{"Agility","Endurance","Force","Generic","Techinque"}.Select(x=>Prefab("Common/Tag "+x)).ToArray();
        a.cards=db.items.Select(x=>Prefab("Common/"+x.card)).ToArray();
        a.miniCards=db.items.Select(x=>Prefab("Common/"+x.mini)).ToArray();
        a.art=new[]{"BasicFrame_Round24","RB_128px","Icon_Gear_cordagesAlt_256","Icon_Gear_Shoes_256","Icon_Gear_Drinks_256",
            "ItemIcon_Money_Coin","Cross ico 128","Locker ico","Focus tab up","Gradient blue Tab Vertical","Cards BGs_0","Cards BGs_1","Cards BGs_2","Cards BGs_3",
            "Bag green def","Bag blue def","Bag purple def","Bag golden def","MiniCards BGs_0","MiniCards BGs_1","MiniCards BGs_2","MiniCards BGs_3","Selection glow","Stat power ico",
            "Stat Agil ico","Stat Endu ico","Stat Tech ico","Icon_Timer","Icon_Skill_flat_256","Ico volant Styl",
            "clover_256","Special skill ico","threshold_ico","Percent ico","Arrow upgrade ico"}
            .Select(x=>Read<Sprite>("Art/Sprites/"+x+".asset")).ToArray();
        a.activate=Read<AudioClip>("Audio/SFX/SFX_UI_GadgetActivation.ogg");
        a.upgrade=Read<AudioClip>("Audio/SFX/SFX_UI_GadgetUpgrade.ogg");
        a.disabled=Read<RuntimeAnimatorController>("Art/Animations/GadgetDeactivatedController.controller");
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssetIfDirty(a);
        Debug.Log("[Gadgets] bound "+a.cards.Length+" cards and "+a.miniCards.Length+" mini cards");
    }
}
