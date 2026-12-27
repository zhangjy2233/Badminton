using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    public enum GadgetCategory
    {
        Shoes = 0,
        Drinks = 1,
        Strings = 2
    }

    /// <summary>
    /// Exact 1:1 production catalog of all 34 official Gadgets (12 Shoes, 11 Strings, 11 Drinks)
    /// extracted directly from remote_config.json (stats_config.gadgetDatabaseCSV) and
    /// GadgetModuleSettings.asset + *Effect.asset + *Trigger.asset.
    /// Level index 0..12 corresponds to Lv.1..Lv.13 (rarity minimum start levels preserved).
    /// </summary>
    public class GadgetDefinition
    {
        public string id;
        public string englishName;
        public string chineseName;
        public GadgetCategory category;
        public ItemRarity rarity;
        public int minLevel; // 1 for Common, 3 for Rare, 5 for Epic, 8 for Legendary
        public string shortEffectZh;
        public string detailTemplateZh;
        public Dictionary<string, float[]> curves;

        public float Eval(string key, int level1To13)
        {
            if (curves == null || !curves.TryGetValue(key, out float[] arr) || arr == null || arr.Length == 0)
                return 0f;
            int clampedLevel = Mathf.Clamp(level1To13, minLevel, 13);
            int idx = Mathf.Clamp(clampedLevel - 1, 0, arr.Length - 1);
            return arr[idx];
        }
    }

    [Serializable]
    public struct GadgetLoadout
    {
        public string shoesId;
        public string stringsId;
        public string drinkId;
        [Range(1, 13)] public int level;

        public static GadgetLoadout Empty => new GadgetLoadout
        {
            shoesId = "",
            stringsId = "",
            drinkId = "",
            level = 13
        };

        public string GetSlot(GadgetCategory cat)
        {
            switch (cat)
            {
                case GadgetCategory.Shoes: return shoesId ?? "";
                case GadgetCategory.Strings: return stringsId ?? "";
                case GadgetCategory.Drinks: return drinkId ?? "";
                default: return "";
            }
        }

        public void SetSlot(GadgetCategory cat, string id)
        {
            id = id ?? "";
            switch (cat)
            {
                case GadgetCategory.Shoes: shoesId = id; break;
                case GadgetCategory.Strings: stringsId = id; break;
                case GadgetCategory.Drinks: drinkId = id; break;
            }
        }
    }

    public static class GadgetCatalog
    {
        private static readonly List<GadgetDefinition> AllList = new List<GadgetDefinition>();
        private static readonly Dictionary<string, GadgetDefinition> ById = new Dictionary<string, GadgetDefinition>();
        private static readonly Dictionary<GadgetCategory, List<GadgetDefinition>> ByCategory = new Dictionary<GadgetCategory, List<GadgetDefinition>>();

        static GadgetCatalog()
        {
            ByCategory[GadgetCategory.Shoes] = new List<GadgetDefinition>();
            ByCategory[GadgetCategory.Strings] = new List<GadgetDefinition>();
            ByCategory[GadgetCategory.Drinks] = new List<GadgetDefinition>();

            // ==================== SHOES (12) ====================
            Add("shoes_rookie", "Rookie Shoes", "新手鞋", GadgetCategory.Shoes, ItemRarity.Common, 1,
                "移速+",
                "被动：直接提升移动速度 +{agility_speed:F2} m/s",
                C("agility_speed", 0.10f, 0.12f, 0.14f, 0.16f, 0.18f, 0.20f, 0.22f, 0.24f, 0.26f, 0.28f, 0.30f, 0.32f, 0.34f));

            Add("shoes_training", "Training Shoes", "训练鞋", GadgetCategory.Shoes, ItemRarity.Common, 1,
                "耐力+",
                "被动：耐力等级 +{endurance:F1}",
                C("endurance", 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f, 5.5f, 6f, 7f, 8f));

            Add("shoes_acrobat", "Acrobat Shoes", "杂技鞋", GadgetCategory.Shoes, ItemRarity.Rare, 3,
                "飞扑叠敏捷",
                "被动：耐力 +{endurance:F1}；每次飞扑救球叠加敏捷 +{agility:F2}（最多 {max_cumulative:F0} 层）",
                C("endurance", 0, 0, 3f, 3.3f, 3.6f, 3.9f, 4.2f, 4.5f, 4.8f, 5.1f, 5.4f, 5.7f, 6f),
                C("agility", 0, 0, 1f, 1.15f, 1.3f, 1.45f, 1.6f, 1.75f, 1.9f, 2.05f, 2.2f, 2.35f, 2.5f),
                C("max_cumulative", 0, 0, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 5));

            Add("shoes_messenger", "Messenger Shoes", "飞翼信使鞋", GadgetCategory.Shoes, ItemRarity.Rare, 3,
                "前N分高敏捷",
                "开局前 {amount_of_points:F0} 分内：敏捷等级 +{agility:F1}",
                C("amount_of_points", 0, 0, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 5),
                C("agility", 0, 0, 4f, 4.5f, 5f, 5.5f, 6f, 6f, 6.5f, 7f, 7.5f, 7.5f, 8f));

            Add("shoes_flex", "Flex Shoes", "灵动鞋", GadgetCategory.Shoes, ItemRarity.Rare, 3,
                "敏捷+耐力",
                "被动：敏捷 +{agility:F1}，耐力 +{endurance:F1}",
                C("agility", 0, 0, 2f, 2.25f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f, 5.5f, 6f, 7f),
                C("endurance", 0, 0, 2f, 2.25f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f, 5.5f, 6f, 7f));

            Add("shoes_king", "King Shoes", "王者鞋", GadgetCategory.Shoes, ItemRarity.Epic, 5,
                "全属性+",
                "被动：敏捷/耐力/力量/技术 全属性 +{agility:F2}",
                C("agility", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("endurance", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("power", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("technique", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f));

            Add("shoes_cosmic", "Cosmic Shoes", "宇宙鞋", GadgetCategory.Shoes, ItemRarity.Epic, 5,
                "赢分叠技术",
                "被动：敏捷 +{agility:F1}、耐力 +{endurance:F1}；每赢1分叠加技术 +{technique:F2}（最多 {max_cumulative:F0} 层）",
                C("technique", 0, 0, 0, 0, 1f, 1.25f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 5f),
                C("agility", 0, 0, 0, 0, 5f, 5.25f, 5.5f, 5.75f, 6f, 6.25f, 6.5f, 6.75f, 7f),
                C("endurance", 0, 0, 0, 0, 5f, 5.25f, 5.5f, 5.75f, 6f, 6.25f, 6.5f, 6.75f, 7f),
                C("max_cumulative", 0, 0, 0, 0, 3, 3, 3, 3, 3, 3, 3, 3, 4));

            Add("shoes_flame", "Flame Shoes", "烈焰鞋", GadgetCategory.Shoes, ItemRarity.Epic, 5,
                "高敏减耐",
                "代价换速：敏捷 +{agility:F1}，但自身耐力 {endurance_malus:F1}",
                C("agility", 0, 0, 0, 0, 6f, 6.5f, 7f, 7.5f, 8f, 8.5f, 9f, 10f, 11f),
                C("endurance_malus", 0, 0, 0, 0, -6f, -5.75f, -5.5f, -5.25f, -5f, -4.75f, -4.5f, -4.25f, -4f));

            Add("shoes_oceanic", "Oceanic Shoes", "海洋鞋", GadgetCategory.Shoes, ItemRarity.Epic, 5,
                "高体加力",
                "被动：敏捷 +{agility:F1}；体力高于 {threshold_pct:F0}% 时额外力量 +{power:F1}",
                C("power", 0, 0, 0, 0, 4f, 4.25f, 4.5f, 4.75f, 5f, 5.5f, 6f, 6.5f, 7f),
                C("agility", 0, 0, 0, 0, 6f, 6.25f, 6.5f, 6.75f, 7f, 7.5f, 8f, 8.5f, 9f),
                C("threshold", 0, 0, 0, 0, 0.25f, 0.28f, 0.30f, 0.33f, 0.35f, 0.38f, 0.40f, 0.43f, 0.45f));

            Add("shoes_high_heels", "High Heels", "高跟鞋(削弱)", GadgetCategory.Shoes, ItemRarity.Epic, 5,
                "削敌敏技",
                "干扰：削弱对手敏捷 {agility_malus:F1}、技术 {technique_malus:F1}",
                C("agility_malus", 0, 0, 0, 0, -2f, -2.25f, -2.5f, -3f, -3.5f, -4f, -4.5f, -5f, -6f),
                C("technique_malus", 0, 0, 0, 0, -2f, -2.25f, -2.5f, -3f, -3.5f, -4f, -4.5f, -5f, -6f));

            Add("shoes_tahtan", "Tah-Tan Shoes", "泰坦鞋", GadgetCategory.Shoes, ItemRarity.Legendary, 8,
                "飞扑削敌力",
                "被动：敏捷 +{agility:F1}、耐力 +{endurance:F1}；飞扑时 {malus_proba_pct:F0}% 概率削弱对手力量 {power:F2}（最多 {max_cumulative:F0} 层）",
                C("endurance", 0, 0, 0, 0, 0, 0, 0, 5f, 5.5f, 6f, 7f, 8f, 9f),
                C("agility", 0, 0, 0, 0, 0, 0, 0, 5f, 5.5f, 6f, 7f, 8f, 9f),
                C("malus_proba", 0, 0, 0, 0, 0, 0, 0, 0.50f, 0.60f, 0.60f, 0.65f, 0.70f, 0.80f),
                C("power", 0, 0, 0, 0, 0, 0, 0, -1.5f, -1.75f, -2f, -2.25f, -2.5f, -2.5f),
                C("max_cumulative", 0, 0, 0, 0, 0, 0, 0, 3, 4, 4, 5, 5, 6));

            Add("shoes_rollers", "Roller Skates", "轮滑鞋", GadgetCategory.Shoes, ItemRarity.Legendary, 8,
                "免跑动耗体",
                "被动：耐力 +{endurance:F1}；手动点击跑位体力消耗降低 {energy_reduction_pct:F0}%",
                C("endurance", 0, 0, 0, 0, 0, 0, 0, 8f, 8.5f, 9f, 9.5f, 10f, 12f),
                C("energy_reduction", 0, 0, 0, 0, 0, 0, 0, 0.50f, 0.60f, 0.70f, 0.80f, 1.00f, 1.00f));

            // ==================== STRINGS (11) ====================
            Add("strings_rookie", "Rookie Strings", "新手拍线", GadgetCategory.Strings, ItemRarity.Common, 1,
                "力量+",
                "被动：力量等级 +{power:F1}",
                C("power", 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f, 5.5f, 6f, 7f, 8f));

            Add("strings_training", "Training Strings", "训练拍线", GadgetCategory.Strings, ItemRarity.Common, 1,
                "技术+",
                "被动：技术等级 +{technique:F1}",
                C("technique", 3f, 3.25f, 3.5f, 3.75f, 4f, 4.5f, 5f, 5.5f, 6f, 6.5f, 7f, 7.5f, 8f));

            Add("strings_wise", "Wise Strings", "智者拍线", GadgetCategory.Strings, ItemRarity.Rare, 3,
                "吊球得分叠力",
                "被动：技术 +{technique:F1}；用吊球得分叠加力量 +{power:F1}（最多 {max_cumulative:F0} 层）",
                C("technique", 0, 0, 4f, 4.25f, 4.5f, 4.75f, 5f, 5.5f, 6f, 6.5f, 7f, 7.5f, 9f),
                C("power", 0, 0, 1f, 1.2f, 1.4f, 1.6f, 1.8f, 2f, 2.2f, 2.4f, 2.6f, 2.8f, 3f),
                C("max_cumulative", 0, 0, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3));

            Add("strings_hothead", "Hothead Strings", "狂暴拍线", GadgetCategory.Strings, ItemRarity.Rare, 3,
                "高力减技",
                "代价换力：力量 +{power:F1}，但自身技术 {technique:F1}",
                C("power", 0, 0, 5f, 5.5f, 6f, 6.5f, 7f, 7.5f, 8f, 8.5f, 9f, 9.5f, 10f),
                C("technique", 0, 0, -7.5f, -7.25f, -7f, -6.75f, -6.5f, -6.25f, -6f, -5.75f, -5.5f, -5.25f, -5f));

            Add("strings_lead", "Lead Strings", "沉铅拍线(削弱)", GadgetCategory.Strings, ItemRarity.Rare, 3,
                "削敌敏捷",
                "干扰：削弱对手敏捷 {agility_malus:F1}",
                C("agility_malus", 0, 0, -2f, -2.25f, -2.5f, -3f, -3.5f, -4f, -4.5f, -5f, -5.5f, -6f, -7f));

            Add("strings_king", "King Strings", "王者拍线", GadgetCategory.Strings, ItemRarity.Epic, 5,
                "全属性+",
                "被动：敏捷/耐力/力量/技术 全属性 +{agility:F2}",
                C("agility", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("endurance", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("power", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f),
                C("technique", 0, 0, 0, 0, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f, 3.5f, 4f));

            Add("strings_abyss", "Abyss Strings", "深渊拍线", GadgetCategory.Strings, ItemRarity.Epic, 5,
                "丢分叠敏捷",
                "被动：力量 +{power:F1}；每丢1分叠加敏捷 +{agility:F1}（最多 {max_cumulative:F0} 层）",
                C("power", 0, 0, 0, 0, 5f, 5.25f, 5.5f, 5.75f, 6f, 6.5f, 7f, 7.5f, 8f),
                C("agility", 0, 0, 0, 0, 1f, 1f, 1f, 1.5f, 1.5f, 1.5f, 2f, 2f, 2.5f),
                C("max_cumulative", 0, 0, 0, 0, 4, 4, 4, 4, 4, 4, 4, 4, 4));

            Add("strings_celestial", "Celestial Strings", "天界拍线", GadgetCategory.Strings, ItemRarity.Epic, 5,
                "完美球减耗",
                "被动：力量 +{power:F1}、技术 +{technique:F1}；Perfect/Super 击球耗体降低 {energy_reduction_pct:F0}%",
                C("power", 0, 0, 0, 0, 3f, 3.25f, 3.5f, 3.75f, 4f, 4.25f, 4.5f, 5f, 6f),
                C("technique", 0, 0, 0, 0, 6f, 6.5f, 7f, 7.5f, 8f, 8.5f, 9f, 9.5f, 10f),
                C("energy_reduction", 0, 0, 0, 0, 0.40f, 0.48f, 0.55f, 0.63f, 0.70f, 0.78f, 0.85f, 0.93f, 1.00f));

            Add("strings_jester", "Jester Strings", "小丑拍线(削弱)", GadgetCategory.Strings, ItemRarity.Epic, 5,
                "削敌技术",
                "干扰：削弱对手技术 {technique_malus:F1}",
                C("technique_malus", 0, 0, 0, 0, -4.5f, -5f, -5.5f, -6f, -6.5f, -7f, -8f, -9f, -11f));

            Add("strings_sacred", "Sacred Fire", "圣火拍线", GadgetCategory.Strings, ItemRarity.Legendary, 8,
                "扣杀削敌敏",
                "被动：力量 +{power:F1}、技术 +{technique:F1}；每次扣杀削弱对手敏捷 {agility:F1}（最多 {max_cumulative:F0} 层）",
                C("technique", 0, 0, 0, 0, 0, 0, 0, 5f, 5.5f, 6f, 7f, 8f, 10f),
                C("power", 0, 0, 0, 0, 0, 0, 0, 4f, 4.5f, 5f, 6f, 7f, 9f),
                C("agility", 0, 0, 0, 0, 0, 0, 0, -1f, -1f, -1f, -2f, -2f, -3f),
                C("max_cumulative", 0, 0, 0, 0, 0, 0, 0, 3, 3, 3, 3, 3, 3));

            Add("strings_blackhole", "Blackhole", "黑洞拍线", GadgetCategory.Strings, ItemRarity.Legendary, 8,
                "高力+免干扰",
                "被动：力量 +{power:F1}；有 {sabotage_cancel_pct:F0}% 概率免疫对手道具干扰效果",
                C("power", 0, 0, 0, 0, 0, 0, 0, 6f, 7f, 8f, 9f, 10f, 12f),
                C("sabotage_cancel", 0, 0, 0, 0, 0, 0, 0, 0.20f, 0.25f, 0.30f, 0.35f, 0.45f, 0.60f));

            // ==================== DRINKS (11) ====================
            Add("drink_coffee", "Coffee", "浓缩咖啡", GadgetCategory.Drinks, ItemRarity.Common, 1,
                "开局全属+",
                "开局前 {duration:F0} 秒内：全属性 +{all_stats:F2}",
                C("duration", 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20),
                C("all_stats", 3f, 3.25f, 3.5f, 3.75f, 4f, 4.25f, 4.5f, 4.75f, 5f, 5.25f, 5.5f, 5.75f, 6f));

            Add("drink_juicy", "Juicy Power", "活力果汁", GadgetCategory.Drinks, ItemRarity.Common, 1,
                "飞扑更快",
                "被动：缩短飞扑救球硬直时间 {jump_duration:F2} 秒",
                C("jump_duration", -0.20f, -0.22f, -0.24f, -0.26f, -0.28f, -0.30f, -0.32f, -0.34f, -0.36f, -0.38f, -0.40f, -0.42f, -0.44f));

            Add("drink_milk", "Milk", "平衡牛奶", GadgetCategory.Drinks, ItemRarity.Rare, 3,
                "拉齐弱项",
                "开局前 {amount_of_points:F0} 分内：将己方落后的一项属性拉平至与对手相同",
                C("amount_of_points", 0, 0, 1, 2, 2, 3, 3, 4, 5, 6, 7, 8, 9));

            Add("drink_uncle", "Uncle's Brew", "大叔特酿", GadgetCategory.Drinks, ItemRarity.Rare, 3,
                "每分抽奖",
                "每回合随机：75% 概率全属性 +{bonus:F2}，25% 概率全属性 {malus:F2}",
                C("bonus", 0, 0, 5f, 5.25f, 5.5f, 5.75f, 6f, 6.5f, 7f, 7.5f, 8f, 9f, 10f),
                C("malus", 0, 0, -5f, -5.25f, -5.5f, -5.75f, -6f, -6.5f, -7f, -7.5f, -8f, -9f, -10f));

            Add("drink_clover", "Clover Shot", "四叶草饮", GadgetCategory.Drinks, ItemRarity.Rare, 3,
                "金币+%",
                "赛后收益：比赛结束获得额外 +{coins_bonus:F0}% 金币奖励（纯收益类道具）",
                C("coins_bonus", 0, 0, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 25));

            Add("drink_soda", "Hothead Soda", "暴躁汽水", GadgetCategory.Drinks, ItemRarity.Epic, 5,
                "越赢越强",
                "开局敏捷/力量各 {agility_malus:F0}；每赢1分叠加敏捷/力量 +{agility_bonus:F1}（最多 7 层）",
                C("agility_malus", 0, 0, 0, 0, -5, -5, -5, -5, -5, -5, -5, -5, -5),
                C("power_malus", 0, 0, 0, 0, -5, -5, -5, -5, -5, -5, -5, -5, -5),
                C("agility_bonus", 0, 0, 0, 0, 2f, 2.1f, 2.2f, 2.3f, 2.4f, 2.5f, 2.6f, 2.8f, 3f),
                C("power_bonus", 0, 0, 0, 0, 2f, 2.1f, 2.2f, 2.3f, 2.4f, 2.5f, 2.6f, 2.8f, 3f),
                C("max_cumulative", 0, 0, 0, 0, 7, 7, 7, 7, 7, 7, 7, 7, 7));

            Add("drink_love", "Love Potion", "魅惑药水(削弱)", GadgetCategory.Drinks, ItemRarity.Epic, 5,
                "削敌力量",
                "干扰：削弱对手力量 {power_malus:F1}",
                C("power_malus", 0, 0, 0, 0, -4f, -4.5f, -5f, -5.5f, -6f, -6.5f, -7f, -8f, -9f));

            Add("drink_bear", "Bearminton", "熊力药水(削弱)", GadgetCategory.Drinks, ItemRarity.Epic, 5,
                "削敌耐力",
                "干扰：削弱对手耐力 {endurance:F1}",
                C("endurance", 0, 0, 0, 0, -4.5f, -5f, -5.5f, -6f, -6.5f, -7f, -8f, -9f, -11f));

            Add("drink_cosmopolitan", "Cosmopolitan", "都会特调", GadgetCategory.Drinks, ItemRarity.Epic, 5,
                "干扰增幅",
                "被动：全属性 +{all_stats:F2}；自身所有削弱类道具效果增幅 +{sabotage_multiplier_pct:F0}%",
                C("all_stats", 0, 0, 0, 0, 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f),
                C("sabotage_multiplier", 0, 0, 0, 0, 0.20f, 0.225f, 0.25f, 0.275f, 0.30f, 0.325f, 0.35f, 0.40f, 0.50f));

            Add("drink_smoothie", "King Smoothie", "王者奶昔", GadgetCategory.Drinks, ItemRarity.Legendary, 8,
                "全属+开局削敌",
                "被动：全属性 +{all_stats:F2}；开局前 {sabotage_duration:F0} 秒削弱对手全属性 {sabotage_amount:F1}",
                C("all_stats", 0, 0, 0, 0, 0, 0, 0, 3f, 3.25f, 3.5f, 4f, 4.5f, 5f),
                C("sabotage_duration", 0, 0, 0, 0, 0, 0, 0, 15, 17, 19, 21, 23, 25),
                C("sabotage_amount", 0, 0, 0, 0, 0, 0, 0, -4f, -4f, -5f, -6f, -7f, -9f));

            Add("drink_poison", "Poison", "剧毒药水(禁用)", GadgetCategory.Drinks, ItemRarity.Legendary, 8,
                "禁用敌道具",
                "干扰：开局前 {amount_of_points:F0} 分禁用对手 1 件随机道具",
                C("amount_of_points", 0, 0, 0, 0, 0, 0, 0, 3, 4, 5, 6, 7, 8),
                C("technique", 0, 0, 0, 0, 0, 0, 0, 5f, 5.25f, 5.5f, 6f, 6.5f, 7f));
        }

        private static KeyValuePair<string, float[]> C(string key, params float[] values)
        {
            return new KeyValuePair<string, float[]>(key, values);
        }

        private static void Add(
            string id,
            string englishName,
            string chineseName,
            GadgetCategory category,
            ItemRarity rarity,
            int minLevel,
            string shortEffectZh,
            string detailTemplateZh,
            params KeyValuePair<string, float[]>[] entries)
        {
            var dict = new Dictionary<string, float[]>();
            foreach (var kv in entries)
                dict[kv.Key] = kv.Value;

            var def = new GadgetDefinition
            {
                id = id,
                englishName = englishName,
                chineseName = chineseName,
                category = category,
                rarity = rarity,
                minLevel = minLevel,
                shortEffectZh = shortEffectZh,
                detailTemplateZh = detailTemplateZh,
                curves = dict
            };
            AllList.Add(def);
            ById[id] = def;
            ByCategory[category].Add(def);
        }

        public static IReadOnlyList<GadgetDefinition> GetByCategory(GadgetCategory category) => ByCategory[category];
        public static IReadOnlyList<GadgetDefinition> All => AllList;

        public static GadgetDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return ById.TryGetValue(id, out GadgetDefinition def) ? def : null;
        }

        public static string FormatDescription(GadgetDefinition def, int level1To13)
        {
            if (def == null) return "未装备";
            string s = def.detailTemplateZh;
            int effLv = Mathf.Clamp(level1To13, def.minLevel, 13);
            foreach (var kv in def.curves)
            {
                float v = def.Eval(kv.Key, effLv);
                s = ReplaceToken(s, kv.Key, v);
                s = ReplaceToken(s, kv.Key + "_pct", v * 100f);
            }
            return $"[{CharacterSkinCatalog.GetRarityLabel(def.rarity)} · Lv.{effLv}] {def.chineseName} ({def.englishName})：{s}";
        }

        private static string ReplaceToken(string input, string key, float val)
        {
            input = input.Replace("{" + key + ":F0}", val.ToString("F0"));
            input = input.Replace("{" + key + ":F1}", val.ToString("F1"));
            input = input.Replace("{" + key + ":F2}", val.ToString("F2"));
            return input;
        }
    }
}
