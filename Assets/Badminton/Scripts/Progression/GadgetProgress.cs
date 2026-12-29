using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    [Serializable] public sealed class GadgetCard
    {
        public string id;
        public int level, cards;
        public bool isNew;
    }

    [Serializable] public sealed class GadgetDatabase
    {
        [Serializable] public class Curve { public string key; public float[] values; public bool unbound; }
        [Serializable] public class Item
        {
            public string id, title, card, mini, source;
            public int tier, start, index;
            public Curve[] curves;
        }
        [Serializable] public class Cost { public int coins, cards; }
        [Serializable] public class Price { public int tier; public Cost[] steps; }
        [Serializable] public class Drop { public int tier, amount; public float chance; public bool fresh, primary; }
        [Serializable] public class Bag { public int type, coins; public float weight; public Drop[] drops; }
        [Serializable] public class Phrase { public string key, value; }
        [Serializable] public class Language { public Phrase[] entries; }
        [Serializable] public class SkillBox { public int basePoints,extra; public float chance; }
        [Serializable] public class Bucket { public int upper; public int[] tier,weights; }
        [Serializable] public class Limits { public int trophies,minimum,maximum; }
        [Serializable] public class Distribution { public float mean,standardDeviation; }
        [Serializable] public class Area
        {
            public string name;
            public int low,high;
            public float empty;
            public Bucket[] buckets;
            public int[] tier,start,end;
        }
        [Serializable] public class Interval { public int min,max; }
        [Serializable] public class GearBand { public int trophies; public Interval[] intervals; }
        [Serializable] public class Weight { public float[] values; }
        public int equipFrom,equipFull;
        public GearBand[] ranges;
        public Weight[] ownWeights;
        public int[] firstBots,skillCosts;
        public Area[] areas;
        public Limits[] skillLimits;
        public Distribution[] opponentGear;
        public SkillBox[] skillBoxes;
        public int unlock;
        public float[] multipliers, coinMultipliers;
        public Bag[] bags;
        public Item[] items;
        public Price[] prices;
        private static GadgetDatabase cached;
        public static GadgetDatabase Instance => cached ?? (cached = JsonUtility.FromJson<GadgetDatabase>(Resources.Load<TextAsset>("Gadgets/Database").text));
        private static Language chinese;
        public static string Localize(string key, string fallback)
        {
            if (chinese == null) chinese = JsonUtility.FromJson<Language>(Resources.Load<TextAsset>("Gadgets/Chinese").text);
            string value = Array.Find(chinese.entries, x => x.key == key)?.value;
            return string.IsNullOrEmpty(value) || value == "#VALUE!" ? fallback : value;
        }
        public Cost Next(GadgetDefinition def, int level)
        {
            if (def == null || level < def.minLevel || level >= 13) return null;
            return Array.Find(prices, x => x.tier == (int)def.rarity).steps[level - def.minLevel];
        }
    }

    public static class GadgetProgress
    {
        public static int Area(PlayerSaveData d) => (Mathf.Max(1, d.currentStage) - 1) / 5 + 1;
        public static bool Open(PlayerSaveData d) => d.gadgetAccess || Area(d) >= GadgetDatabase.Instance.unlock;
        public static GadgetCard Find(PlayerSaveData d, string id) => d.gadgetCards?.Find(x => x.id == id);
        public static void Initialize(PlayerSaveData d, bool existing)
        {
            if (d.gadgetCards == null) d.gadgetCards = new List<GadgetCard>();
            if (d.saveVersion < 2)
            {
                if (existing)
                {
                    foreach (string id in new[]{d.equippedStringsId,d.equippedShoesId,d.equippedDrinkId})
                    {
                        var def = GadgetCatalog.Get(id);
                        if (def == null || Find(d,id) != null) continue;
                        d.gadgetCards.Add(new GadgetCard {id=id,level=Mathf.Clamp(d.gadgetLevel,def.minLevel,13)});
                    }
                    d.gadgetAccess = d.gadgetCards.Count > 0;
                }
                d.saveVersion = 2;
            }
            d.gadgetCards.RemoveAll(x => x == null || GadgetCatalog.Get(x.id)==null);
            foreach (var x in d.gadgetCards)
            {
                x.level=Mathf.Clamp(x.level,GadgetCatalog.Get(x.id).minLevel,13);
                x.cards=Mathf.Max(0,x.cards);
            }
            d.equippedStringsId = Valid(d,d.equippedStringsId,GadgetCategory.Strings);
            d.equippedShoesId = Valid(d,d.equippedShoesId,GadgetCategory.Shoes);
            d.equippedDrinkId = Valid(d,d.equippedDrinkId,GadgetCategory.Drinks);
        }
        static string Valid(PlayerSaveData d,string id,GadgetCategory category) =>
            GadgetCatalog.Get(id)?.category == category && Find(d,id)!=null ? id : "";

        public static bool Equip(PlayerSaveData d, string id)
        {
            var def = GadgetCatalog.Get(id);
            var card = Find(d,id);
            if (!Open(d) || card == null || def == null) return false;
            card.isNew=false;
            string target = d.ToGadgetLoadout().GetSlot(def.category)==id ? "" : id;
            if (def.category==GadgetCategory.Strings) d.equippedStringsId=target;
            if (def.category==GadgetCategory.Shoes) d.equippedShoesId=target;
            if (def.category==GadgetCategory.Drinks) d.equippedDrinkId=target;
            return true;
        }
        public static bool Upgrade(PlayerSaveData d,string id)
        {
            var card=Find(d,id);
            if (!Open(d) || card==null) return false;
            var cost=GadgetDatabase.Instance.Next(GadgetCatalog.Get(id),card.level);
            if (cost==null || d.coins<cost.coins || card.cards<cost.cards) return false;
            d.coins-=cost.coins;
            card.cards-=cost.cards;
            card.level++;
            card.isNew=false;
            return true;
        }

        // The current campaign has no timed bag queue. Resolve the APK bag on a win.
        public sealed class BagResult
        {
            public int type, coins;
            public readonly Dictionary<string,int> cards=new Dictionary<string,int>();
        }
        public static string Reward(PlayerSaveData d) => Reward(d,out _);
        public static string Reward(PlayerSaveData d,out BagResult result)
        {
            result=null;
            if (!Open(d)) return "";
            var db=GadgetDatabase.Instance;
            float roll=UnityEngine.Random.value;
            var bag=db.bags[0];
            foreach (var b in db.bags) { roll-=b.weight; if (roll<=0) { bag=b; break; } }
            float multiplier=db.multipliers[Mathf.Min(Area(d)-1,db.multipliers.Length-1)];
            result=new BagResult {type=bag.type,
                coins=Mathf.RoundToInt(bag.coins*db.coinMultipliers[Mathf.Min(Area(d)-1,db.coinMultipliers.Length-1)])};
            d.coins+=result.coins;
            var rewards=result.cards;
            float weight=0;
            foreach (var drop in bag.drops) if (drop.primary) weight+=drop.chance;
            float choice=UnityEngine.Random.value*weight;
            bool granted=false;
            foreach (var drop in bag.drops)
            {
                if (drop.primary)
                {
                    if (granted || (choice-=drop.chance)>0) continue;
                    granted=true;
                }
                else if (UnityEngine.Random.value>=drop.chance) continue;

                var eligible=new List<GadgetDefinition>();
                var fallback=new List<GadgetDefinition>();
                foreach (var def in GadgetCatalog.All)
                {
                    if ((int)def.rarity!=drop.tier) continue;
                    var owned=Find(d,def.id);
                    if (owned!=null && owned.level>=13) continue;
                    fallback.Add(def);
                    if ((owned==null)==drop.fresh) eligible.Add(def);
                }
                if (eligible.Count==0) eligible=fallback;
                if (eligible.Count==0) continue;
                var item=eligible[UnityEngine.Random.Range(0,eligible.Count)];
                var card=Find(d,item.id);
                if (card==null)
                {
                    card=new GadgetCard {id=item.id,level=item.minLevel,isNew=true};
                    d.gadgetCards.Add(card);
                }
                int count=Mathf.Max(1,Mathf.RoundToInt(drop.amount*multiplier));
                card.cards+=count;
                rewards.TryGetValue(item.id,out int prior);
                rewards[item.id]=prior+count;
            }
            var labels=new List<string>();
            foreach (var pair in rewards) labels.Add(GadgetCatalog.Get(pair.Key).chineseName+" ×"+pair.Value);
            return string.Join("  ",labels);
        }
    }
}
