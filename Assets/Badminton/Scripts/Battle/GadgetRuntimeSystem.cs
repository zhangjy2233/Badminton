using System;
using System.Collections.Generic;
using UnityEngine;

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

    /// <summary>
    /// Exact 1:1 runtime engine for all 34 original Gadgets (Shoes + Strings + Drinks)
    /// across both PlayerOne and PlayerTwo:
    /// handles timed buffs, limited-point buffs, cumulative stacks, high-energy thresholds,
    /// opponent sabotages, Cosmopolitan sabotage amplification, Blackhole sabotage cancellation,
    /// Milk stat equalization, and Poison gadget disabling.
    /// </summary>
    public class GadgetRuntimeSystem
    {
        private class SideRuntime
        {
            public GadgetLoadout loadout = GadgetLoadout.Empty;

            // Match-scoped cumulative stack counters
            public int sodaWinStacks;
            public int acrobatThrowStacks;
            public int cosmicWinStacks;
            public int tahTanSabotageStacks;
            public int wiseDropshotWinStacks;
            public int abyssLossStacks;
            public int sacredSmashSabotageStacks;

            // Per-point / per-match rolled states
            public float uncleBrewRoll; // +bonus or -malus for current point
            public bool blackholeCancelledSabotage;
            public GadgetCategory? poisonedSlot;
            public bool hasPoisonedSlot;
            public int milkEqualizedStatIndex = -1;
            public bool coffeeExpiredNotified;
            public bool smoothieSabotageExpiredNotified;

            public ComputedGadgetModifiers computed;

            public void ResetMatchState()
            {
                sodaWinStacks = 0;
                acrobatThrowStacks = 0;
                cosmicWinStacks = 0;
                tahTanSabotageStacks = 0;
                wiseDropshotWinStacks = 0;
                abyssLossStacks = 0;
                sacredSmashSabotageStacks = 0;
                uncleBrewRoll = 0f;
                blackholeCancelledSabotage = false;
                poisonedSlot = null;
                hasPoisonedSlot = false;
                milkEqualizedStatIndex = -1;
                coffeeExpiredNotified = false;
                smoothieSabotageExpiredNotified = false;
            }
        }

        /// <summary>
        /// Fired whenever a Gadget activates, stacks, sabotages, or expires in battle.
        /// Args: (targetPlayer, gadgetId, shortLabelZh, isPositive)
        /// </summary>
        public event Action<PlayerType, string, string, bool> OnGadgetTriggered;

        private readonly SideRuntime _p1 = new SideRuntime();
        private readonly SideRuntime _p2 = new SideRuntime();

        private float _matchElapsedSeconds;
        private int _totalPointsPlayed;
        private ShotType _lastShotTypeP1;
        private ShotType _lastShotTypeP2;

        public GadgetLoadout GetLoadout(PlayerType side) => (side == PlayerType.PlayerOne ? _p1 : _p2).loadout;

        public void SetLoadout(PlayerType side, GadgetLoadout loadout)
        {
            SideRuntime s = side == PlayerType.PlayerOne ? _p1 : _p2;
            loadout.level = Mathf.Clamp(loadout.level <= 0 ? 13 : loadout.level, 1, 13);
            s.loadout = loadout;
            ReevaluateAll(null, null);
        }

        public void SetSlot(PlayerType side, GadgetCategory category, string gadgetId)
        {
            SideRuntime s = side == PlayerType.PlayerOne ? _p1 : _p2;
            s.loadout.SetSlot(category, gadgetId);
        }

        public void SetLevel(PlayerType side, int level)
        {
            SideRuntime s = side == PlayerType.PlayerOne ? _p1 : _p2;
            s.loadout.level = Mathf.Clamp(level, 1, 13);
        }

        public void ClearLoadout(PlayerType side)
        {
            SideRuntime s = side == PlayerType.PlayerOne ? _p1 : _p2;
            int lv = s.loadout.level > 0 ? s.loadout.level : 13;
            s.loadout = new GadgetLoadout { shoesId = "", stringsId = "", drinkId = "", level = lv };
            s.ResetMatchState();
        }

        public ComputedGadgetModifiers GetModifiers(PlayerType side) => (side == PlayerType.PlayerOne ? _p1 : _p2).computed;

        public void OnMatchStart(PlayerController p1, PlayerController p2)
        {
            _matchElapsedSeconds = 0f;
            _totalPointsPlayed = 0;
            _lastShotTypeP1 = ShotType.None;
            _lastShotTypeP2 = ShotType.None;
            _p1.ResetMatchState();
            _p2.ResetMatchState();

            // Roll Blackhole sabotage cancellation once at match start (original passive probability)
            RollBlackhole(_p1);
            RollBlackhole(_p2);

            // Roll Poison disabled enemy gadget slot once at match start
            RollPoisonTarget(_p1, _p2);
            RollPoisonTarget(_p2, _p1);

            // Roll Uncle's Brew for point 0
            RollUncleBrew(_p1, PlayerType.PlayerOne, false);
            RollUncleBrew(_p2, PlayerType.PlayerTwo, false);

            ReevaluateAll(p1, p2);
            EmitOpeningNotifications(PlayerType.PlayerOne, _p1, PlayerType.PlayerTwo, _p2);
            EmitOpeningNotifications(PlayerType.PlayerTwo, _p2, PlayerType.PlayerOne, _p1);
        }

        public void OnNewPointStart(PlayerController p1, PlayerController p2)
        {
            RollUncleBrew(_p1, PlayerType.PlayerOne, true);
            RollUncleBrew(_p2, PlayerType.PlayerTwo, true);
            ReevaluateAll(p1, p2);
        }

        public void Tick(float dt, PlayerController p1, PlayerController p2, bool isPlaying)
        {
            if (isPlaying)
            {
                _matchElapsedSeconds += dt;
                CheckTimedExpiries(PlayerType.PlayerOne, _p1, PlayerType.PlayerTwo);
                CheckTimedExpiries(PlayerType.PlayerTwo, _p2, PlayerType.PlayerOne);
            }
            ReevaluateAll(p1, p2);
        }

        public string GetSlotLiveBadge(PlayerType side, GadgetCategory cat, out bool isDisabled, out bool isExpired)
        {
            SideRuntime s = side == PlayerType.PlayerOne ? _p1 : _p2;
            isDisabled = s.hasPoisonedSlot && s.poisonedSlot == cat;
            isExpired = false;
            if (isDisabled) return "禁用";

            string id = s.loadout.GetSlot(cat);
            if (string.IsNullOrEmpty(id)) return "";
            GadgetDefinition def = GadgetCatalog.Get(id);
            if (def == null) return "";
            int lv = s.loadout.level;

            switch (id)
            {
                case "drink_coffee":
                {
                    float left = def.Eval("duration", lv) - _matchElapsedSeconds;
                    if (left <= 0f) { isExpired = true; return "结束"; }
                    return $"{Mathf.CeilToInt(left)}s";
                }
                case "drink_smoothie":
                {
                    float left = def.Eval("sabotage_duration", lv) - _matchElapsedSeconds;
                    return left > 0f ? $"削{Mathf.CeilToInt(left)}s" : "被动";
                }
                case "shoes_messenger":
                case "drink_milk":
                case "drink_poison":
                {
                    int left = Mathf.RoundToInt(def.Eval("amount_of_points", lv)) - _totalPointsPlayed;
                    if (left <= 0) { isExpired = true; return "结束"; }
                    return $"余{left}分";
                }
                case "shoes_acrobat": return s.acrobatThrowStacks > 0 ? $"×{s.acrobatThrowStacks}" : $"Lv.{lv}";
                case "shoes_cosmic": return s.cosmicWinStacks > 0 ? $"×{s.cosmicWinStacks}" : $"Lv.{lv}";
                case "shoes_tahtan": return s.tahTanSabotageStacks > 0 ? $"削×{s.tahTanSabotageStacks}" : $"Lv.{lv}";
                case "strings_wise": return s.wiseDropshotWinStacks > 0 ? $"×{s.wiseDropshotWinStacks}" : $"Lv.{lv}";
                case "strings_abyss": return s.abyssLossStacks > 0 ? $"×{s.abyssLossStacks}" : $"Lv.{lv}";
                case "strings_sacred": return s.sacredSmashSabotageStacks > 0 ? $"削×{s.sacredSmashSabotageStacks}" : $"Lv.{lv}";
                case "drink_soda": return s.sodaWinStacks > 0 ? $"×{s.sodaWinStacks}" : $"Lv.{lv}";
                case "drink_uncle":
                    if (s.uncleBrewRoll > 0.01f) return $"+{s.uncleBrewRoll:F0}";
                    if (s.uncleBrewRoll < -0.01f) return $"{s.uncleBrewRoll:F0}";
                    return $"Lv.{lv}";
                case "strings_blackhole": return s.blackholeCancelledSabotage ? "免干扰" : $"Lv.{lv}";
                default: return $"Lv.{Mathf.Clamp(lv, def.minLevel, 13)}";
            }
        }

        private void CheckTimedExpiries(PlayerType ownerSide, SideRuntime owner, PlayerType oppSide)
        {
            int lv = owner.loadout.level;
            if (!owner.coffeeExpiredNotified && IsActiveGadget(owner, "drink_coffee", out GadgetDefinition coffee))
            {
                if (_matchElapsedSeconds > coffee.Eval("duration", lv))
                {
                    owner.coffeeExpiredNotified = true;
                    OnGadgetTriggered?.Invoke(ownerSide, "drink_coffee", "浓缩咖啡 效果结束", false);
                }
            }
            if (!owner.smoothieSabotageExpiredNotified && IsActiveGadget(owner, "drink_smoothie", out GadgetDefinition smoothie))
            {
                if (_matchElapsedSeconds > smoothie.Eval("sabotage_duration", lv))
                {
                    owner.smoothieSabotageExpiredNotified = true;
                    OnGadgetTriggered?.Invoke(oppSide, "drink_smoothie", "王者奶昔 削弱结束", true);
                }
            }
        }

        private void EmitOpeningNotifications(PlayerType selfSide, SideRuntime self, PlayerType oppSide, SideRuntime opp)
        {
            int lv = self.loadout.level;
            bool oppImmune = opp.blackholeCancelledSabotage && IsActiveGadget(opp, "strings_blackhole", out _);

            // Shoes opening popup
            if (!string.IsNullOrEmpty(self.loadout.shoesId) && IsActiveGadget(self, self.loadout.shoesId, out GadgetDefinition shoe))
            {
                if (shoe.id == "shoes_high_heels")
                {
                    if (!oppImmune)
                        OnGadgetTriggered?.Invoke(oppSide, shoe.id, $"高跟鞋 敏/技{shoe.Eval("agility_malus", lv):F0}", false);
                }
                else
                {
                    OnGadgetTriggered?.Invoke(selfSide, shoe.id, $"{shoe.chineseName} · {shoe.shortEffectZh}", true);
                }
            }

            // Strings opening popup
            if (!string.IsNullOrEmpty(self.loadout.stringsId) && IsActiveGadget(self, self.loadout.stringsId, out GadgetDefinition str))
            {
                if (str.id == "strings_lead" || str.id == "strings_jester")
                {
                    if (!oppImmune)
                        OnGadgetTriggered?.Invoke(oppSide, str.id, $"{str.chineseName} · {str.shortEffectZh}", false);
                }
                else
                {
                    string extra = (str.id == "strings_blackhole" && self.blackholeCancelledSabotage) ? "免干扰生效!" : str.shortEffectZh;
                    OnGadgetTriggered?.Invoke(selfSide, str.id, $"{str.chineseName} · {extra}", true);
                }
            }

            // Drink opening popup
            if (!string.IsNullOrEmpty(self.loadout.drinkId) && IsActiveGadget(self, self.loadout.drinkId, out GadgetDefinition drk))
            {
                if (drk.id == "drink_love" || drk.id == "drink_bear")
                {
                    if (!oppImmune)
                        OnGadgetTriggered?.Invoke(oppSide, drk.id, $"{drk.chineseName} · {drk.shortEffectZh}", false);
                }
                else if (drk.id == "drink_poison")
                {
                    if (opp.hasPoisonedSlot)
                        OnGadgetTriggered?.Invoke(oppSide, drk.id, $"剧毒禁用对手{opp.poisonedSlot}!", false);
                    else if (oppImmune)
                        OnGadgetTriggered?.Invoke(oppSide, "strings_blackhole", "黑洞免疫了剧毒!", true);
                }
                else if (drk.id == "drink_smoothie")
                {
                    OnGadgetTriggered?.Invoke(selfSide, drk.id, $"王者奶昔 全属+{drk.Eval("all_stats", lv):F1}", true);
                    if (!oppImmune)
                        OnGadgetTriggered?.Invoke(oppSide, drk.id, $"遭王者奶昔削全属{drk.Eval("sabotage_amount", lv):F0}", false);
                }
                else if (drk.id == "drink_uncle")
                {
                    bool pos = self.uncleBrewRoll >= 0f;
                    OnGadgetTriggered?.Invoke(selfSide, drk.id, $"大叔特酿 全属{(pos ? "+" : "")}{self.uncleBrewRoll:F1}", pos);
                }
                else
                {
                    OnGadgetTriggered?.Invoke(selfSide, drk.id, $"{drk.chineseName} · {drk.shortEffectZh}", true);
                }
            }
        }

        public void OnPlayerHit(PlayerType shooter, ShootDetails details, PlayerController p1, PlayerController p2)
        {
            SideRuntime s = shooter == PlayerType.PlayerOne ? _p1 : _p2;
            PlayerType oppSide = shooter == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne;
            SideRuntime opp = shooter == PlayerType.PlayerOne ? _p2 : _p1;
            if (shooter == PlayerType.PlayerOne) _lastShotTypeP1 = details.shotType;
            else _lastShotTypeP2 = details.shotType;

            bool isThrow = (details.shotType & ShotType.ThrowShot) != 0 || details.shotZone == ShotZone.Front;
            bool isSmash = (details.shotType & ShotType.Smash) != 0;
            bool oppImmune = opp.blackholeCancelledSabotage && IsActiveGadget(opp, "strings_blackhole", out _);

            if (isThrow)
            {
                if (IsActiveGadget(s, "shoes_acrobat", out GadgetDefinition acro))
                {
                    int maxStacks = Mathf.RoundToInt(acro.Eval("max_cumulative", s.loadout.level));
                    if (s.acrobatThrowStacks < maxStacks)
                    {
                        s.acrobatThrowStacks++;
                        OnGadgetTriggered?.Invoke(shooter, "shoes_acrobat", $"杂技鞋 敏捷+{acro.Eval("agility", s.loadout.level):F1} (×{s.acrobatThrowStacks})", true);
                    }
                }
                if (IsActiveGadget(s, "shoes_tahtan", out GadgetDefinition tahtan))
                {
                    int maxStacks = Mathf.RoundToInt(tahtan.Eval("max_cumulative", s.loadout.level));
                    float proba = tahtan.Eval("malus_proba", s.loadout.level);
                    if (s.tahTanSabotageStacks < maxStacks && UnityEngine.Random.value <= proba)
                    {
                        s.tahTanSabotageStacks++;
                        if (!oppImmune)
                            OnGadgetTriggered?.Invoke(oppSide, "shoes_tahtan", $"泰坦削力量 {tahtan.Eval("power", s.loadout.level):F1} (×{s.tahTanSabotageStacks})", false);
                    }
                }
            }

            if (isSmash)
            {
                if (IsActiveGadget(s, "strings_sacred", out GadgetDefinition sacred))
                {
                    int maxStacks = Mathf.RoundToInt(sacred.Eval("max_cumulative", s.loadout.level));
                    if (s.sacredSmashSabotageStacks < maxStacks)
                    {
                        s.sacredSmashSabotageStacks++;
                        if (!oppImmune)
                            OnGadgetTriggered?.Invoke(oppSide, "strings_sacred", $"圣火削敏捷 {sacred.Eval("agility", s.loadout.level):F0} (×{s.sacredSmashSabotageStacks})", false);
                    }
                }
            }

            ReevaluateAll(p1, p2);
        }

        public void OnPointEnded(PlayerType winner, PlayerController p1, PlayerController p2)
        {
            _totalPointsPlayed++;

            SideRuntime winSide = winner == PlayerType.PlayerOne ? _p1 : _p2;
            SideRuntime loseSide = winner == PlayerType.PlayerOne ? _p2 : _p1;
            PlayerType loser = winner == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne;
            ShotType winLastShot = winner == PlayerType.PlayerOne ? _lastShotTypeP1 : _lastShotTypeP2;

            // Hothead Soda: +stack on point won
            if (IsActiveGadget(winSide, "drink_soda", out GadgetDefinition soda))
            {
                int maxStacks = Mathf.RoundToInt(soda.Eval("max_cumulative", winSide.loadout.level));
                if (winSide.sodaWinStacks < maxStacks)
                {
                    winSide.sodaWinStacks++;
                    OnGadgetTriggered?.Invoke(winner, "drink_soda", $"暴躁汽水 敏/力+{soda.Eval("agility_bonus", winSide.loadout.level):F1} (×{winSide.sodaWinStacks})", true);
                }
            }

            // Cosmic Shoes: +stack technique on point won
            if (IsActiveGadget(winSide, "shoes_cosmic", out GadgetDefinition cosmic))
            {
                int maxStacks = Mathf.RoundToInt(cosmic.Eval("max_cumulative", winSide.loadout.level));
                if (winSide.cosmicWinStacks < maxStacks)
                {
                    winSide.cosmicWinStacks++;
                    OnGadgetTriggered?.Invoke(winner, "shoes_cosmic", $"宇宙鞋 技术+{cosmic.Eval("technique", winSide.loadout.level):F1} (×{winSide.cosmicWinStacks})", true);
                }
            }

            // Wise Strings: +stack power when winning point with DropShot
            bool wonByDrop = (winLastShot & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0;
            if (wonByDrop && IsActiveGadget(winSide, "strings_wise", out GadgetDefinition wise))
            {
                int maxStacks = Mathf.RoundToInt(wise.Eval("max_cumulative", winSide.loadout.level));
                if (winSide.wiseDropshotWinStacks < maxStacks)
                {
                    winSide.wiseDropshotWinStacks++;
                    OnGadgetTriggered?.Invoke(winner, "strings_wise", $"智者拍线 力量+{wise.Eval("power", winSide.loadout.level):F1} (×{winSide.wiseDropshotWinStacks})", true);
                }
            }

            // Abyss Strings: +stack agility when losing a point
            if (IsActiveGadget(loseSide, "strings_abyss", out GadgetDefinition abyss))
            {
                int maxStacks = Mathf.RoundToInt(abyss.Eval("max_cumulative", loseSide.loadout.level));
                if (loseSide.abyssLossStacks < maxStacks)
                {
                    loseSide.abyssLossStacks++;
                    OnGadgetTriggered?.Invoke(loser, "strings_abyss", $"深渊拍线 敏捷+{abyss.Eval("agility", loseSide.loadout.level):F1} (×{loseSide.abyssLossStacks})", true);
                }
            }

            ReevaluateAll(p1, p2);
        }

        public void ReevaluateAll(PlayerController p1, PlayerController p2)
        {
            // Check if Poison duration expired
            UpdatePoisonExpiry(_p1, _p2);
            UpdatePoisonExpiry(_p2, _p1);

            _p1.computed = ComputeForSide(_p1, _p2, p1, p2);
            _p2.computed = ComputeForSide(_p2, _p1, p2, p1);

            if (p1 != null) p1.gadgetModifiers = _p1.computed;
            if (p2 != null) p2.gadgetModifiers = _p2.computed;
        }

        private void RollBlackhole(SideRuntime s)
        {
            s.blackholeCancelledSabotage = false;
            if (s.loadout.stringsId == "strings_blackhole")
            {
                GadgetDefinition def = GadgetCatalog.Get("strings_blackhole");
                if (def != null)
                {
                    float chance = def.Eval("sabotage_cancel", s.loadout.level);
                    s.blackholeCancelledSabotage = UnityEngine.Random.value <= chance;
                }
            }
        }

        private void RollPoisonTarget(SideRuntime attacker, SideRuntime victim)
        {
            victim.hasPoisonedSlot = false;
            victim.poisonedSlot = null;
            if (attacker.loadout.drinkId != "drink_poison") return;
            if (victim.blackholeCancelledSabotage) return;

            var equipped = new List<GadgetCategory>();
            if (!string.IsNullOrEmpty(victim.loadout.shoesId)) equipped.Add(GadgetCategory.Shoes);
            if (!string.IsNullOrEmpty(victim.loadout.stringsId)) equipped.Add(GadgetCategory.Strings);
            if (!string.IsNullOrEmpty(victim.loadout.drinkId)) equipped.Add(GadgetCategory.Drinks);
            if (equipped.Count == 0) return;

            victim.poisonedSlot = equipped[UnityEngine.Random.Range(0, equipped.Count)];
            victim.hasPoisonedSlot = true;
        }

        private void UpdatePoisonExpiry(SideRuntime attacker, SideRuntime victim)
        {
            if (!victim.hasPoisonedSlot) return;
            GadgetDefinition poison = GadgetCatalog.Get(attacker.loadout.drinkId);
            if (poison == null || poison.id != "drink_poison")
            {
                victim.hasPoisonedSlot = false;
                victim.poisonedSlot = null;
                return;
            }
            int limitPoints = Mathf.RoundToInt(poison.Eval("amount_of_points", attacker.loadout.level));
            if (_totalPointsPlayed >= limitPoints)
            {
                victim.hasPoisonedSlot = false;
                victim.poisonedSlot = null;
            }
        }

        private void RollUncleBrew(SideRuntime s, PlayerType side, bool emitNotification)
        {
            s.uncleBrewRoll = 0f;
            if (!IsActiveGadget(s, "drink_uncle", out GadgetDefinition def)) return;
            bool isBonus = UnityEngine.Random.value < 0.75f;
            s.uncleBrewRoll = isBonus ? def.Eval("bonus", s.loadout.level) : def.Eval("malus", s.loadout.level);
            if (emitNotification)
            {
                OnGadgetTriggered?.Invoke(side, "drink_uncle", $"大叔特酿 全属{(isBonus ? "+" : "")}{s.uncleBrewRoll:F1}", isBonus);
            }
        }

        private bool IsActiveGadget(SideRuntime s, string id, out GadgetDefinition def)
        {
            def = null;
            if (string.IsNullOrEmpty(id)) return false;

            if (s.loadout.shoesId == id)
            {
                if (s.hasPoisonedSlot && s.poisonedSlot == GadgetCategory.Shoes) return false;
                def = GadgetCatalog.Get(id);
                return def != null;
            }
            if (s.loadout.stringsId == id)
            {
                if (s.hasPoisonedSlot && s.poisonedSlot == GadgetCategory.Strings) return false;
                def = GadgetCatalog.Get(id);
                return def != null;
            }
            if (s.loadout.drinkId == id)
            {
                if (s.hasPoisonedSlot && s.poisonedSlot == GadgetCategory.Drinks) return false;
                def = GadgetCatalog.Get(id);
                return def != null;
            }
            return false;
        }

        private ComputedGadgetModifiers ComputeForSide(SideRuntime self, SideRuntime opp, PlayerController selfCtrl, PlayerController oppCtrl)
        {
            ComputedGadgetModifiers m = default;
            int lv = self.loadout.level;
            int oppLv = opp.loadout.level;
            var tags = new List<string>();

            // Sabotage multiplier from opponent's Cosmopolitan
            float oppSabotageMult = 1f;
            if (IsActiveGadget(opp, "drink_cosmopolitan", out GadgetDefinition oppCosmo))
            {
                oppSabotageMult += oppCosmo.Eval("sabotage_multiplier", oppLv);
            }

            // Sabotage cancelled by self Blackhole?
            bool cancelSabotage = self.blackholeCancelledSabotage && IsActiveGadget(self, "strings_blackhole", out _);

            if (self.hasPoisonedSlot && self.poisonedSlot.HasValue)
            {
                m.disabledGadgetSlotName = self.poisonedSlot.Value.ToString();
                tags.Add($"剧毒禁用:{m.disabledGadgetSlotName}");
            }

            // ==================== 1. OWN SHOES ====================
            if (IsActiveGadget(self, "shoes_rookie", out GadgetDefinition g))
            {
                m.extraMoveSpeed += g.Eval("agility_speed", lv);
                tags.Add($"新手鞋(速+{m.extraMoveSpeed:F2})");
            }
            else if (IsActiveGadget(self, "shoes_training", out g))
            {
                m.enduranceLevelDelta += g.Eval("endurance", lv);
            }
            else if (IsActiveGadget(self, "shoes_acrobat", out g))
            {
                m.enduranceLevelDelta += g.Eval("endurance", lv);
                m.agilityLevelDelta += g.Eval("agility", lv) * self.acrobatThrowStacks;
                if (self.acrobatThrowStacks > 0) tags.Add($"杂技×{self.acrobatThrowStacks}");
            }
            else if (IsActiveGadget(self, "shoes_messenger", out g))
            {
                int pts = Mathf.RoundToInt(g.Eval("amount_of_points", lv));
                if (_totalPointsPlayed < pts)
                {
                    m.agilityLevelDelta += g.Eval("agility", lv);
                    tags.Add($"信使({pts - _totalPointsPlayed}分)");
                }
            }
            else if (IsActiveGadget(self, "shoes_flex", out g))
            {
                m.agilityLevelDelta += g.Eval("agility", lv);
                m.enduranceLevelDelta += g.Eval("endurance", lv);
            }
            else if (IsActiveGadget(self, "shoes_king", out g))
            {
                float v = g.Eval("agility", lv);
                m.agilityLevelDelta += v;
                m.enduranceLevelDelta += v;
                m.powerLevelDelta += v;
                m.techniqueLevelDelta += v;
            }
            else if (IsActiveGadget(self, "shoes_cosmic", out g))
            {
                m.agilityLevelDelta += g.Eval("agility", lv);
                m.enduranceLevelDelta += g.Eval("endurance", lv);
                m.techniqueLevelDelta += g.Eval("technique", lv) * self.cosmicWinStacks;
                if (self.cosmicWinStacks > 0) tags.Add($"宇宙×{self.cosmicWinStacks}");
            }
            else if (IsActiveGadget(self, "shoes_flame", out g))
            {
                m.agilityLevelDelta += g.Eval("agility", lv);
                m.enduranceLevelDelta += g.Eval("endurance_malus", lv);
            }
            else if (IsActiveGadget(self, "shoes_oceanic", out g))
            {
                m.agilityLevelDelta += g.Eval("agility", lv);
                float thr = g.Eval("threshold", lv);
                float energyNorm = selfCtrl != null ? selfCtrl.EnergyNormalized : 1f;
                if (energyNorm >= thr)
                {
                    m.powerLevelDelta += g.Eval("power", lv);
                    tags.Add("海洋触发");
                }
            }
            else if (IsActiveGadget(self, "shoes_tahtan", out g))
            {
                m.agilityLevelDelta += g.Eval("agility", lv);
                m.enduranceLevelDelta += g.Eval("endurance", lv);
            }
            else if (IsActiveGadget(self, "shoes_rollers", out g))
            {
                m.enduranceLevelDelta += g.Eval("endurance", lv);
                m.manualReplaceEnergyReduction = Mathf.Clamp01(g.Eval("energy_reduction", lv));
                tags.Add($"轮滑免耗{m.manualReplaceEnergyReduction * 100f:F0}%");
            }

            // ==================== 2. OWN STRINGS ====================
            if (IsActiveGadget(self, "strings_rookie", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
            }
            else if (IsActiveGadget(self, "strings_training", out g))
            {
                m.techniqueLevelDelta += g.Eval("technique", lv);
            }
            else if (IsActiveGadget(self, "strings_wise", out g))
            {
                m.techniqueLevelDelta += g.Eval("technique", lv);
                m.powerLevelDelta += g.Eval("power", lv) * self.wiseDropshotWinStacks;
                if (self.wiseDropshotWinStacks > 0) tags.Add($"智者×{self.wiseDropshotWinStacks}");
            }
            else if (IsActiveGadget(self, "strings_hothead", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
                m.techniqueLevelDelta += g.Eval("technique", lv);
            }
            else if (IsActiveGadget(self, "strings_king", out g))
            {
                float v = g.Eval("agility", lv);
                m.agilityLevelDelta += v;
                m.enduranceLevelDelta += v;
                m.powerLevelDelta += v;
                m.techniqueLevelDelta += v;
            }
            else if (IsActiveGadget(self, "strings_abyss", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
                m.agilityLevelDelta += g.Eval("agility", lv) * self.abyssLossStacks;
                if (self.abyssLossStacks > 0) tags.Add($"深渊×{self.abyssLossStacks}");
            }
            else if (IsActiveGadget(self, "strings_celestial", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
                m.techniqueLevelDelta += g.Eval("technique", lv);
                m.perfectShotEnergyReduction = Mathf.Clamp01(g.Eval("energy_reduction", lv));
                tags.Add($"天界减耗{m.perfectShotEnergyReduction * 100f:F0}%");
            }
            else if (IsActiveGadget(self, "strings_sacred", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
                m.techniqueLevelDelta += g.Eval("technique", lv);
            }
            else if (IsActiveGadget(self, "strings_blackhole", out g))
            {
                m.powerLevelDelta += g.Eval("power", lv);
                if (cancelSabotage) tags.Add("黑洞免干扰生效");
            }

            // ==================== 3. OWN DRINKS ====================
            if (IsActiveGadget(self, "drink_coffee", out g))
            {
                float dur = g.Eval("duration", lv);
                if (_matchElapsedSeconds <= dur)
                {
                    float all = g.Eval("all_stats", lv);
                    m.agilityLevelDelta += all;
                    m.enduranceLevelDelta += all;
                    m.powerLevelDelta += all;
                    m.techniqueLevelDelta += all;
                    tags.Add($"咖啡({Mathf.Max(0f, dur - _matchElapsedSeconds):F0}s)");
                }
            }
            else if (IsActiveGadget(self, "drink_juicy", out g))
            {
                m.extraThrowDurationDelta += g.Eval("jump_duration", lv);
                tags.Add($"果汁(飞扑{m.extraThrowDurationDelta:F2}s)");
            }
            else if (IsActiveGadget(self, "drink_milk", out g))
            {
                int pts = Mathf.RoundToInt(g.Eval("amount_of_points", lv));
                if (_totalPointsPlayed < pts && selfCtrl != null && oppCtrl != null)
                {
                    ApplyMilkEqualization(selfCtrl.stats, oppCtrl.stats, ref m, ref self.milkEqualizedStatIndex);
                    tags.Add($"牛奶拉平({pts - _totalPointsPlayed}分)");
                }
            }
            else if (IsActiveGadget(self, "drink_uncle", out g))
            {
                float v = self.uncleBrewRoll;
                if (Mathf.Abs(v) > 0.01f)
                {
                    m.agilityLevelDelta += v;
                    m.enduranceLevelDelta += v;
                    m.powerLevelDelta += v;
                    m.techniqueLevelDelta += v;
                    tags.Add(v > 0f ? $"特酿+{v:F1}" : $"特酿{v:F1}");
                }
            }
            else if (IsActiveGadget(self, "drink_clover", out g))
            {
                m.coinBonusPercent += g.Eval("coins_bonus", lv);
                tags.Add($"金币+{m.coinBonusPercent:F0}%");
            }
            else if (IsActiveGadget(self, "drink_soda", out g))
            {
                m.agilityLevelDelta += g.Eval("agility_malus", lv) + g.Eval("agility_bonus", lv) * self.sodaWinStacks;
                m.powerLevelDelta += g.Eval("power_malus", lv) + g.Eval("power_bonus", lv) * self.sodaWinStacks;
                tags.Add($"汽水×{self.sodaWinStacks}");
            }
            else if (IsActiveGadget(self, "drink_cosmopolitan", out g))
            {
                float all = g.Eval("all_stats", lv);
                m.agilityLevelDelta += all;
                m.enduranceLevelDelta += all;
                m.powerLevelDelta += all;
                m.techniqueLevelDelta += all;
                tags.Add($"干扰+{g.Eval("sabotage_multiplier", lv) * 100f:F0}%");
            }
            else if (IsActiveGadget(self, "drink_smoothie", out g))
            {
                float all = g.Eval("all_stats", lv);
                m.agilityLevelDelta += all;
                m.enduranceLevelDelta += all;
                m.powerLevelDelta += all;
                m.techniqueLevelDelta += all;
            }

            // ==================== 4. INCOMING OPPONENT SABOTAGES ====================
            if (!cancelSabotage)
            {
                if (IsActiveGadget(opp, "shoes_high_heels", out g))
                {
                    m.agilityLevelDelta += g.Eval("agility_malus", oppLv) * oppSabotageMult;
                    m.techniqueLevelDelta += g.Eval("technique_malus", oppLv) * oppSabotageMult;
                    tags.Add("遭高跟鞋削弱");
                }
                if (IsActiveGadget(opp, "shoes_tahtan", out g) && opp.tahTanSabotageStacks > 0)
                {
                    m.powerLevelDelta += g.Eval("power", oppLv) * opp.tahTanSabotageStacks * oppSabotageMult;
                    tags.Add($"遭泰坦削力×{opp.tahTanSabotageStacks}");
                }
                if (IsActiveGadget(opp, "strings_lead", out g))
                {
                    m.agilityLevelDelta += g.Eval("agility_malus", oppLv) * oppSabotageMult;
                    tags.Add("遭沉铅削敏");
                }
                if (IsActiveGadget(opp, "strings_jester", out g))
                {
                    m.techniqueLevelDelta += g.Eval("technique_malus", oppLv) * oppSabotageMult;
                    tags.Add("遭小丑削技");
                }
                if (IsActiveGadget(opp, "strings_sacred", out g) && opp.sacredSmashSabotageStacks > 0)
                {
                    m.agilityLevelDelta += g.Eval("agility", oppLv) * opp.sacredSmashSabotageStacks * oppSabotageMult;
                    tags.Add($"遭圣火削敏×{opp.sacredSmashSabotageStacks}");
                }
                if (IsActiveGadget(opp, "drink_love", out g))
                {
                    m.powerLevelDelta += g.Eval("power_malus", oppLv) * oppSabotageMult;
                    tags.Add("遭魅惑削力");
                }
                if (IsActiveGadget(opp, "drink_bear", out g))
                {
                    m.enduranceLevelDelta += g.Eval("endurance", oppLv) * oppSabotageMult;
                    tags.Add("遭熊力削耐");
                }
                if (IsActiveGadget(opp, "drink_smoothie", out g))
                {
                    float dur = g.Eval("sabotage_duration", oppLv);
                    if (_matchElapsedSeconds <= dur)
                    {
                        float sab = g.Eval("sabotage_amount", oppLv) * oppSabotageMult;
                        m.agilityLevelDelta += sab;
                        m.enduranceLevelDelta += sab;
                        m.powerLevelDelta += sab;
                        m.techniqueLevelDelta += sab;
                        tags.Add($"遭奶昔削全属({Mathf.Max(0f, dur - _matchElapsedSeconds):F0}s)");
                    }
                }
            }

            m.activeStatusSummary = tags.Count > 0 ? string.Join(" | ", tags) : "被动生效中";
            return m;
        }

        private static void ApplyMilkEqualization(PlayerStatsProfile selfBase, PlayerStatsProfile oppBase, ref ComputedGadgetModifiers m, ref int cachedStatIdx)
        {
            // Find the stat where self lags furthest behind opponent (original EqualizeOneStat)
            int[] selfVals = { selfBase.agilityLevel, selfBase.enduranceLevel, selfBase.powerLevel, selfBase.techniqueLevel };
            int[] oppVals = { oppBase.agilityLevel, oppBase.enduranceLevel, oppBase.powerLevel, oppBase.techniqueLevel };

            if (cachedStatIdx < 0 || cachedStatIdx > 3)
            {
                int bestIdx = -1;
                int maxGap = 0;
                for (int i = 0; i < 4; i++)
                {
                    int gap = oppVals[i] - selfVals[i];
                    if (gap > maxGap)
                    {
                        maxGap = gap;
                        bestIdx = i;
                    }
                }
                cachedStatIdx = bestIdx;
            }

            if (cachedStatIdx >= 0)
            {
                int gap = Mathf.Max(0, oppVals[cachedStatIdx] - selfVals[cachedStatIdx]);
                switch (cachedStatIdx)
                {
                    case 0: m.agilityLevelDelta += gap; break;
                    case 1: m.enduranceLevelDelta += gap; break;
                    case 2: m.powerLevelDelta += gap; break;
                    case 3: m.techniqueLevelDelta += gap; break;
                }
            }
        }
    }
}
