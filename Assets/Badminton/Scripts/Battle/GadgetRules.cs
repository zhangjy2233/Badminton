using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    // These field names follow the serialized objects in Data/Catalog. Numeric bindings
    // resolve through the equipped item's own upgrade table, never a shared level.
    public static class GadgetRules
    {
        [Serializable] public sealed class ValueRef
        {
            public float defaultValue;
            public string valuesFromGadgetUpgradeId;
            public float Get(GadgetDefinition def, int level)
            {
                if (string.IsNullOrEmpty(valuesFromGadgetUpgradeId)) return defaultValue;
                if (!def.curves.ContainsKey(valuesFromGadgetUpgradeId))
                    throw new InvalidOperationException(def.id+" missing curve "+valuesFromGadgetUpgradeId);
                return def.Eval(valuesFromGadgetUpgradeId, level);
            }
        }

        public enum Kind { LevelStatBoost, StatBoost, EnergyUsageReduction, EndMatchCoinBonus,
            EqualizeOneStatBoost, DeactivateRandomGadget, RandomLevelBoost }
        public enum When { Passive, EachPoint, Hit, PointEnded, Energy, LimitedDurationDecorator,
            LimitedPointsDecorator, ProbabilityDecorator, ShuttleFallRangeDecorator }
        public enum Modifier { Speed=1, ThrowDuration=2, CancelSabotage=16, AmplifySabotage=17 }
        [Serializable] public sealed class Limits { public float Min, Max; }
        [Serializable] public sealed class Trigger
        {
            public string subTriggerSo;
            public int playerWonPoint, playerTarget, shotZone, trajectoryType, energyTriggerType, axis, absolute;
            public Limits range;
            public ValueRef energyThreshold, duration, amountOfPoints, probabilities;
            [NonSerialized] public When when;
            [NonSerialized] public Trigger inner;
            public When Event => inner == null ? when : inner.when;
        }
        [Serializable] public sealed class LevelValue { public int Stat; public ValueRef Value; }
        [Serializable] public sealed class DirectValue { public Modifier type; public ValueRef value; }
        [Serializable] public sealed class Reduction { public int ReductionType; public ValueRef Value; }
        [Serializable] public sealed class Choice { public ValueRef weight; public LevelValue[] stats; }
        [Serializable] public sealed class Coin { public ValueRef value; public string trigger; }
        [Serializable] public sealed class Effect
        {
            public int target, isSabotage, isCumulative, executionPriority;
            public string trigger;
            public ValueRef maxCumulativeValue, numberOfPoints;
            public LevelValue[] value;
            public DirectValue[] values;
            public Reduction[] energyUsageReductionsRatio;
            public Choice[] randomValues;
            [NonSerialized] public string name;
            [NonSerialized] public ValueRef coin;
            [NonSerialized] public Kind kind;
            [NonSerialized] public Trigger condition;
        }
        [Serializable] public sealed class Item
        {
            public string[] effects;
            public int inGameShowTriggerCount;
            [NonSerialized] public Effect[] rules;
        }
        static Dictionary<string,Item> items;
        public static int TriggerCount { get; private set; }
        public static int EffectCount { get; private set; }
        public static Item Get(string id)
        {
            if (items == null) Load(GadgetAssets.Load());
            return items[id];
        }

        public static void Load(GadgetAssets assets)
        {
            var sources=new Dictionary<string,GadgetSource>(StringComparer.Ordinal);
            foreach(var source in assets.catalog) sources.Add(source.name,source);
            var triggers=new Dictionary<string,Trigger>();
            Trigger ReadTrigger(string name)
            {
                if(triggers.TryGetValue(name,out var cached)) return cached;
                var obj=sources[name];
                var rule=JsonUtility.FromJson<Trigger>(obj.payload);
                rule.when=(When)Enum.Parse(typeof(When),obj.sourceType.Replace("TriggerSo",""));
                triggers.Add(name,rule);
                if(!string.IsNullOrEmpty(rule.subTriggerSo)) rule.inner=ReadTrigger(rule.subTriggerSo);
                return rule;
            }
            var effects=new HashSet<string>();
            Effect ReadEffect(string name)
            {
                var obj=sources[name];
                var kind=(Kind)Enum.Parse(typeof(Kind),obj.sourceType.Replace("GadgetEffect","").Replace("So",""));
                Effect rule;
                if (kind==Kind.EndMatchCoinBonus)
                {
                    var coin=JsonUtility.FromJson<Coin>(obj.payload);
                    rule=new Effect {trigger=coin.trigger, coin=coin.value};
                }
                else rule=JsonUtility.FromJson<Effect>(obj.payload);
                rule.name=name;
                rule.kind=kind;
                rule.condition=ReadTrigger(rule.trigger);
                effects.Add(name);
                return rule;
            }
            var result=new Dictionary<string,Item>();
            foreach(var entry in GadgetDatabase.Instance.items)
            {
                var item=JsonUtility.FromJson<Item>(sources[entry.source].payload);
                item.rules=Array.ConvertAll(item.effects,ReadEffect);
                result.Add(entry.id,item);
            }
            items=result;
            TriggerCount=triggers.Count;
            EffectCount=effects.Count;
        }
    }
}
