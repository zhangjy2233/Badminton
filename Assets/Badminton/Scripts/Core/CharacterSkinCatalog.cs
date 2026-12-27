using System;
using UnityEngine;

namespace Badminton.Battle
{
    public enum ItemRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    /// <summary>
    /// Metadata for the 11 playable character 3D skins locally bundled in base.apk
    /// (8 distinct characters + 3 paid/legendary variant skins).
    /// In the original game, character skins are purely visual/voice cosmetics with no stat differences.
    /// </summary>
    [Serializable]
    public struct CharacterSkinEntry
    {
        public string id;
        public string displayName;
        public string chineseName;
        public ItemRarity rarity;
        public bool isFemale;
        public GameObject rendererPrefab;
    }

    public static class CharacterSkinCatalog
    {
        public struct SkinMeta
        {
            public string id;
            public string displayName;
            public string chineseName;
            public ItemRarity rarity;
            public bool isFemale;
            public string prefabGuid;
            public string sourceTag;
        }

        public static readonly SkinMeta[] LocalSkins =
        {
            new SkinMeta
            {
                id = "character_lucas",
                displayName = "Lucas",
                chineseName = "卢卡斯",
                rarity = ItemRarity.Common,
                isFemale = false,
                prefabGuid = "7a18d3091ebadcd4d91368f1e5095796",
                sourceTag = "默认"
            },
            new SkinMeta
            {
                id = "character_eleanor",
                displayName = "Eleanor",
                chineseName = "埃莉诺",
                rarity = ItemRarity.Common,
                isFemale = true,
                prefabGuid = "d44accd8e9b869345831636c7fcbc5cc",
                sourceTag = "免费"
            },
            new SkinMeta
            {
                id = "character_josh",
                displayName = "Josh",
                chineseName = "乔什",
                rarity = ItemRarity.Common,
                isFemale = false,
                prefabGuid = "96fa4e7d9f2484741a722455d4c9b078",
                sourceTag = "免费"
            },
            new SkinMeta
            {
                id = "character_harvey",
                displayName = "Harvey",
                chineseName = "哈维",
                rarity = ItemRarity.Common,
                isFemale = false,
                prefabGuid = "2c5d729041db18a40a2959f3a92717cc",
                sourceTag = "免费"
            },
            new SkinMeta
            {
                id = "character_suki",
                displayName = "Suki",
                chineseName = "苏琪",
                rarity = ItemRarity.Rare,
                isFemale = true,
                prefabGuid = "fb1dcf2613726e6478f5ac2bb6e93216",
                sourceTag = "稀有"
            },
            new SkinMeta
            {
                id = "character_kaori",
                displayName = "Kaori",
                chineseName = "香织·原版",
                rarity = ItemRarity.Epic,
                isFemale = true,
                prefabGuid = "5a3954c5104873146b606360257fcbbd",
                sourceTag = "付费礼包"
            },
            new SkinMeta
            {
                id = "character_kaori_var1",
                displayName = "Kaori Disciple",
                chineseName = "香织·弟子",
                rarity = ItemRarity.Epic,
                isFemale = true,
                prefabGuid = "80f29c26c66f78d4dbad4d41c5bc03af",
                sourceTag = "付费皮肤"
            },
            new SkinMeta
            {
                id = "character_rudy",
                displayName = "Rudy",
                chineseName = "鲁迪·原版",
                rarity = ItemRarity.Legendary,
                isFemale = false,
                prefabGuid = "13c6cd31b27f29c498265013b701430c",
                sourceTag = "传说"
            },
            new SkinMeta
            {
                id = "character_rudy_var1",
                displayName = "Rudy Var1",
                chineseName = "鲁迪·变体",
                rarity = ItemRarity.Legendary,
                isFemale = false,
                prefabGuid = "a26ca73fc8421db40a6ab168336f9f45",
                sourceTag = "传说皮肤"
            },
            new SkinMeta
            {
                id = "character_maboroshi",
                displayName = "Maboroshi",
                chineseName = "幻影·原版",
                rarity = ItemRarity.Legendary,
                isFemale = false,
                prefabGuid = "364609e06db6ff14eb1c5640f5b8f2ec",
                sourceTag = "传说"
            },
            new SkinMeta
            {
                id = "character_maboroshi_var1",
                displayName = "Maboroshi Var1",
                chineseName = "幻影·变体",
                rarity = ItemRarity.Legendary,
                isFemale = false,
                prefabGuid = "e9d6ba999b5a4ee4fa47dfebc8dc394c",
                sourceTag = "传说皮肤"
            }
        };

        public static string GetRarityLabel(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: return "稀有";
                case ItemRarity.Epic: return "史诗";
                case ItemRarity.Legendary: return "传说";
                default: return "普通";
            }
        }

        public static Color GetRarityColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: return new Color(0.22f, 0.56f, 0.94f, 1f);
                case ItemRarity.Epic: return new Color(0.66f, 0.30f, 0.90f, 1f);
                case ItemRarity.Legendary: return new Color(0.92f, 0.62f, 0.12f, 1f);
                default: return new Color(0.32f, 0.42f, 0.56f, 1f);
            }
        }
    }
}
