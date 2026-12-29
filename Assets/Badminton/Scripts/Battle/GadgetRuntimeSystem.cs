using System;
using System.Collections.Generic;
using UnityEngine;
using static Badminton.Battle.GadgetRules;

namespace Badminton.Battle
{
    /// <summary>
    /// Computed live gameplay modifiers from all active Gadgets (own buffs + opponent sabotages).
    /// Applied dynamically onto PlayerController every tick & on every match event.
    /// </summary>
    public struct ComputedGadgetModifiers
    {
        public float agilityLevelDelta;
        public float enduranceLevelDelta;
        public float powerLevelDelta;
        public float techniqueLevelDelta;

        public float extraMoveSpeed;               // ShoesRookie (+0.10..+0.34 m/s)
        public float extraThrowDurationDelta;      // DrinkJuicyPower (-0.20..-0.44 s)
        public float perfectShotEnergyReduction;   // StringsCelestial (0..1)
        public float manualReplaceEnergyReduction; // ShoesRollers (0..1)
        public float coinBonusPercent;             // DrinkCloverShot (+4..+25%)

        public string disabledGadgetSlotName;      // DrinkPoison disabled slot
        public string activeStatusSummary;
    }

    // One runtime entry per bound effect. Instances are rebuilt on equipment changes;
    // charges, rolls and elapsed time belong to this match only.
    public sealed class GadgetRuntimeSystem
    {
        public event Action<PlayerType, string, string, bool, bool> OnGadgetTriggered;
        private static readonly string[] Names={"敏捷","耐力","力量","技术"};
        private static readonly string[] Slots={"球鞋","饮料","拍线"};

        sealed class Active
        {
            public GadgetDefinition def;
            public Effect rule;
            public int level, stacks, blockedCount;
            public bool tested, resisted, expired, energyOn;
            public Choice roll;
            public float Read(ValueRef v) => v.Get(def,level);
            public int Limit => rule.maxCumulativeValue==null ? 1 : Mathf.Max(1,Mathf.RoundToInt(Read(rule.maxCumulativeValue)));
            public string Describe(LevelValue[] values,float scale)
            {
                var text=new System.Text.StringBuilder(def.chineseName);
                foreach(var stat in values) text.Append($" {Names[stat.Stat]}{Read(stat.Value)*scale:+0.##;-0.##;0}");
                return text.ToString();
            }
        }
        sealed class Side
        {
            public PlayerType player;
            public Side other;
            public GadgetLoadout loadout=GadgetLoadout.Empty;
            public ComputedGadgetModifiers mods;
            public readonly List<Active> effects=new List<Active>(8);
            public GadgetCategory? disabled;
            public int disabledUntil;
            public float cancelChance, sabotageScale;
            public bool Enabled(Active a) => disabled!=a.def.category && !a.expired;
            public void Bind()
            {
                effects.Clear();
                disabled=null;
                disabledUntil=0;
                mods=default;
                for(int i=0;i<3;i++)
                {
                    var def=GadgetCatalog.Get(loadout.GetSlot((GadgetCategory)i));
                    if(def==null || (int)def.category!=i) continue;
                    var source=GadgetRules.Get(def.id);
                    foreach(var effect in source.rules)
                        effects.Add(new Active {def=def,rule=effect,level=loadout.LevelFor(def.id)});
                }
                effects.Sort((a,b)=>a.rule.executionPriority.CompareTo(b.rule.executionPriority));
            }
        }
        readonly Side[] sides={new Side {player=PlayerType.PlayerOne},new Side {player=PlayerType.PlayerTwo}};
        int points;
        float elapsed;
        public GadgetRuntimeSystem()
        {
            sides[0].other=sides[1]; sides[1].other=sides[0];
        }
        Side For(PlayerType player) => sides[(int)player];
        public GadgetLoadout GetLoadout(PlayerType player) => For(player).loadout;
        public ComputedGadgetModifiers GetModifiers(PlayerType player) => For(player).mods;
        public void SetLoadout(PlayerType player, GadgetLoadout loadout)
        {
            loadout.level=loadout.level<=0 ? 13 : Mathf.Clamp(loadout.level,1,13);
            var s=For(player);
            s.loadout=loadout;
            s.Bind();
        }
        public void SetSlot(PlayerType player, GadgetCategory category, string id)
        {
            var s=For(player);
            s.loadout.SetSlot(category,id);
            if(category==GadgetCategory.Shoes) s.loadout.shoesLevel=0;
            if(category==GadgetCategory.Strings) s.loadout.stringsLevel=0;
            if(category==GadgetCategory.Drinks) s.loadout.drinkLevel=0;
            s.Bind();
        }
        public void SetLevel(PlayerType player,int level)
        {
            var s=For(player);
            s.loadout.level=Mathf.Clamp(level,1,13);
            s.loadout.shoesLevel=s.loadout.drinkLevel=s.loadout.stringsLevel=0;
            foreach(var effect in s.effects) effect.level=s.loadout.level;
        }
        public void ClearLoadout(PlayerType player)
        {
            var empty=GadgetLoadout.Empty;
            empty.level=For(player).loadout.level;
            SetLoadout(player,empty);
            For(player).other.disabled=null;
        }
        void Notify(Side recipient,Active a,string message,bool positive,bool activated=true)
        {
            OnGadgetTriggered?.Invoke(recipient.player,a.def.id,message,positive,activated);
        }
        void DisableOne(Side target,Active a)
        {
            var slots=new List<GadgetCategory>(3);
            foreach(var entry in target.effects)
                if(!slots.Contains(entry.def.category)) slots.Add(entry.def.category);
            if(slots.Count==0) return;
            var chosen=slots[UnityEngine.Random.Range(0,slots.Count)];
            target.disabled=chosen;
            target.disabledUntil=Mathf.RoundToInt(a.Read(a.rule.numberOfPoints));
            Notify(target,a,$"{Slots[(int)chosen]}禁用 {target.disabledUntil} 分",false);
        }
        public void OnMatchStart(PlayerController p1,PlayerController p2)
        {
            points=0;
            elapsed=0;
            foreach(var s in sides) s.Bind();
            // Both sides choose from their initial equipment before priority -1 stat modifiers.
            foreach(var s in sides)
                foreach(var a in s.effects)
                    if(a.rule.kind==Kind.DeactivateRandomGadget) DisableOne(s.other,a);
            ReevaluateAll(p1,p2);
            foreach(var s in sides)
            {
                var shown=new HashSet<string>();
                foreach(var a in s.effects)
                {
                    if(!s.Enabled(a) || a.rule.condition.Event!=When.Passive || a.rule.kind==Kind.DeactivateRandomGadget || a.resisted) continue;
                    var target=a.rule.target==1 ? s.other : s;
                    if(!shown.Add(a.def.id+(int)target.player)) continue;
                    bool friendly=target==s;
                    string message=friendly ? a.def.chineseName+" · "+a.def.shortEffectZh : a.Describe(a.rule.value,s.sabotageScale);
                    Notify(target,a,message,friendly);
                }
            }
        }
        public void OnNewPointStart(PlayerController p1,PlayerController p2)
        {
            foreach(var s in sides)
            foreach(var a in s.effects)
            {
                if(!s.Enabled(a) || a.rule.condition.Event!=When.EachPoint) continue;
                var choices=a.rule.randomValues;
                float total=0;
                foreach(var choice in choices) total+=a.Read(choice.weight);
                float roll=UnityEngine.Random.value*total;
                foreach(var choice in choices)
                {
                    a.roll=choice;
                    roll-=a.Read(choice.weight);
                    if(roll<=0) break;
                }
                Notify(s,a,a.Describe(a.roll.stats,1f),a.Read(a.roll.stats[0].Value)>0);
            }
            ReevaluateAll(p1,p2);
        }
        bool Resist(Side victim,Active a)
        {
            if(a.rule.isSabotage==0 || victim.cancelChance<=0 || UnityEngine.Random.value>=victim.cancelChance) return false;
            foreach(var block in victim.effects)
            {
                if(!victim.Enabled(block) || block.rule.kind!=Kind.StatBoost) continue;
                foreach(var stat in block.rule.values)
                {
                    if(stat.type!=Modifier.CancelSabotage) continue;
                    block.blockedCount++;
                    Notify(victim,block,"黑洞免疫干扰",true);
                    return true;
                }
            }
            return false;
        }
        void Stack(Side s,Active a)
        {
            if(a.stacks>=a.Limit) return;
            var trigger=a.rule.condition;
            if(trigger.when==When.ProbabilityDecorator && UnityEngine.Random.value>a.Read(trigger.probabilities)) return;
            var target=a.rule.target==1 ? s.other : s;
            if(Resist(target,a)) return;
            a.stacks++;
            Notify(target,a,a.Describe(a.rule.value,a.rule.isSabotage==1 ? s.sabotageScale : 1f)+$" ×{a.stacks}",target==s);
        }
        public void OnPlayerHit(PlayerType shooter,ShootDetails details,PlayerController p1,PlayerController p2)
        {
            var s=For(shooter);
            foreach(var a in s.effects)
            {
                var condition=a.rule.condition;
                if(!s.Enabled(a) || condition.Event!=When.Hit) continue;
                var trigger=condition.inner??condition;
                if(trigger.shotZone!=(int)details.shotZone || details.shotType==ShotType.Miss) continue;
                if(trigger.trajectoryType==(int)TrajectoryType.Super && !details.isSuper) continue;
                Stack(s,a);
            }
            ReevaluateAll(p1,p2);
        }
        public void OnPointEnded(PlayerType winner,PlayerController p1,PlayerController p2,float distanceFromNet)
        {
            foreach(var s in sides)
            foreach(var a in s.effects)
            {
                a.roll=null;
                var gate=a.rule.condition;
                if(!s.Enabled(a) || gate.Event!=When.PointEnded) continue;
                int category=(gate.inner??gate).playerWonPoint;
                if(category!=2 && (category==0)!=(s.player==winner)) continue;
                if(gate.when==When.ShuttleFallRangeDecorator &&
                   (distanceFromNet<gate.range.Min || distanceFromNet>gate.range.Max)) continue;
                Stack(s,a);
            }
            points++;
            ReevaluateAll(p1,p2);
        }
        bool Expired(Active a)
        {
            var gate=a.rule.condition;
            if(gate.when==When.LimitedDurationDecorator) return elapsed>=a.Read(gate.duration);
            if(gate.when==When.LimitedPointsDecorator) return points>=Mathf.RoundToInt(a.Read(gate.amountOfPoints));
            return false;
        }
        static bool HighEnergy(Active a,PlayerController p)
        {
            var gate=a.rule.condition;
            float remaining=p ? p.EnergyNormalized : 1f;
            return gate.energyTriggerType==1 ? remaining>=a.Read(gate.energyThreshold) : remaining<=a.Read(gate.energyThreshold);
        }
        public void Tick(float dt,PlayerController p1,PlayerController p2,bool isPlaying)
        {
            if(!isPlaying) return;
            elapsed+=Mathf.Max(0,dt);
            // Avoid per-frame modifier and string allocations while all gates are unchanged.
            foreach(var s in sides)
            foreach(var a in s.effects)
            {
                if(!s.Enabled(a)) continue;
                if(Expired(a) || (a.rule.condition.Event==When.Energy && a.energyOn!=HighEnergy(a,s==sides[0]?p1:p2)))
                {
                    ReevaluateAll(p1,p2);
                    return;
                }
            }
        }
        public void ReevaluateAll(PlayerController p1,PlayerController p2)
        {
            // Resolve immediate modifiers for both players before testing incoming sabotage.
            foreach(var s in sides)
            {
                if(s.disabled.HasValue && points>=s.disabledUntil) s.disabled=null;
                s.mods=default;
                s.mods.disabledGadgetSlotName=s.disabled?.ToString();
                s.cancelChance=0;
                s.sabotageScale=1;
                foreach(var a in s.effects)
                {
                    bool expired=Expired(a);
                    if(expired && !a.expired && s.Enabled(a) && !a.resisted)
                    {
                        var receiver=a.rule.target==1 ? s.other : s;
                        Notify(receiver,a,a.def.chineseName+" 效果结束",receiver!=s,false);
                    }
                    a.expired=expired;
                    if(!s.Enabled(a) || a.rule.kind!=Kind.StatBoost) continue;
                    foreach(var stat in a.rule.values)
                    {
                        float value=a.Read(stat.value);
                        switch(stat.type)
                        {
                            case Modifier.Speed:s.mods.extraMoveSpeed+=value;break;
                            case Modifier.ThrowDuration:s.mods.extraThrowDurationDelta+=value;break;
                            case Modifier.CancelSabotage:s.cancelChance=Mathf.Clamp01(value);break;
                            case Modifier.AmplifySabotage:s.sabotageScale+=value;break;
                        }
                    }
                }
            }
            foreach(var s in sides)
            {
                var controller=s==sides[0]?p1:p2;
                foreach(var a in s.effects)
                {
                    if(!s.Enabled(a)) continue;
                    var rule=a.rule;
                    var target=rule.target==1 ? s.other : s;
                    float scale=1;
                    switch(rule.condition.Event)
                    {
                        case When.Hit:
                        case When.PointEnded:
                            a.stacks=Mathf.Min(a.stacks,a.Limit);
                            if(a.stacks==0) continue;
                            scale=a.stacks;
                            break;
                        case When.Energy:
                            bool wasOn=a.energyOn;
                            a.energyOn=HighEnergy(a,controller);
                            if(!a.energyOn) continue;
                            if(!wasOn && elapsed>0) Notify(s,a,a.Describe(rule.value,1f),true);
                            break;
                        case When.Passive:
                            if(!a.tested)
                            {
                                a.tested=true;
                                a.resisted=Resist(target,a);
                            }
                            if(a.resisted) continue;
                            break;
                    }
                    if(rule.isSabotage!=0) scale*=s.sabotageScale;
                    switch(rule.kind)
                    {
                        case Kind.LevelStatBoost:
                            foreach(var value in rule.value)
                                Add(ref target.mods,value.Stat,a.Read(value.Value)*scale);
                            break;
                        case Kind.EnergyUsageReduction:
                            foreach(var reduction in rule.energyUsageReductionsRatio)
                            {
                                float amount=Mathf.Clamp01(a.Read(reduction.Value));
                                if(reduction.ReductionType==1) target.mods.perfectShotEnergyReduction=amount;
                                if(reduction.ReductionType==2) target.mods.manualReplaceEnergyReduction=amount;
                            }
                            break;
                        case Kind.EndMatchCoinBonus:
                            target.mods.coinBonusPercent+=a.Read(rule.coin);
                            break;
                        case Kind.EqualizeOneStatBoost:
                            if(controller) Equalize(controller.stats,ref target.mods);
                            break;
                        case Kind.RandomLevelBoost:
                            if(a.roll!=null)
                                foreach(var v in a.roll.stats) Add(ref target.mods,v.Stat,a.Read(v.Value));
                            break;
                    }
                }
            }
            foreach(var s in sides)
            {
                ref var m=ref s.mods;
                m.activeStatusSummary=$"敏{m.agilityLevelDelta:+0.##;-0.##;0} 耐{m.enduranceLevelDelta:+0.##;-0.##;0} 力{m.powerLevelDelta:+0.##;-0.##;0} 技{m.techniqueLevelDelta:+0.##;-0.##;0}";
                if(s.disabled.HasValue) m.activeStatusSummary+=" "+Slots[(int)s.disabled.Value]+"禁用";
            }
            if(p1) p1.gadgetModifiers=sides[0].mods;
            if(p2) p2.gadgetModifiers=sides[1].mods;
        }
        static void Add(ref ComputedGadgetModifiers m,int stat,float value)
        {
            switch(stat)
            {
                case 0:m.agilityLevelDelta+=value;break;
                case 1:m.enduranceLevelDelta+=value;break;
                case 2:m.powerLevelDelta+=value;break;
                case 3:m.techniqueLevelDelta+=value;break;
                default:throw new ArgumentOutOfRangeException(nameof(stat));
            }
        }
        static void Equalize(PlayerStatsProfile profile,ref ComputedGadgetModifiers m)
        {
            int[] stats={profile.agilityLevel,profile.enduranceLevel,profile.powerLevel,profile.techniqueLevel};
            int low=Mathf.Min(stats);
            Add(ref m,Array.IndexOf(stats,low),Mathf.Max(stats)-low);
        }
        public string GetSlotLiveBadge(PlayerType side,GadgetCategory cat,out bool isDisabled,out bool isExpired)
        {
            var s=For(side);
            isDisabled=s.disabled==cat;
            isExpired=false;
            if(isDisabled) return "禁"+Mathf.Max(0,s.disabledUntil-points)+"分";
            string id=s.loadout.GetSlot(cat);
            var def=GadgetCatalog.Get(id);
            if(def==null) return "";
            bool live=false;
            bool count=GadgetRules.Get(id).inGameShowTriggerCount==1;
            string badge=null;
            foreach(var a in s.effects)
            {
                if(a.def!=def || a.expired) continue;
                live=true;
                var gate=a.rule.condition;
                if(gate.when==When.LimitedDurationDecorator) badge=$"{Mathf.CeilToInt(a.Read(gate.duration)-elapsed)}s";
                else if(gate.when==When.LimitedPointsDecorator) badge=$"{Mathf.RoundToInt(a.Read(gate.amountOfPoints))-points}分";
                else if(gate.when==When.Energy && a.energyOn) badge="力量↑";
                else if(a.roll!=null) badge=$"{Names[a.roll.stats[0].Stat]}{a.Read(a.roll.stats[0].Value):+0.##;-0.##}";
                else if(count && a.stacks>0) badge="×"+a.stacks;
                else if(count && a.blockedCount>0) badge="×"+a.blockedCount;
            }
            isExpired=!live;
            return live ? badge??$"Lv.{Mathf.Clamp(s.loadout.LevelFor(id),def.minLevel,13)}" : "结束";
        }
    }
}
