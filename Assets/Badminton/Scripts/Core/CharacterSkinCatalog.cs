using System;
using UnityEngine;

namespace Badminton.Battle
{
    public enum ItemRarity
    {
        Common = 0,
        Rare = 1,
        SuperRare = 2,
        Epic = 3,
        Legendary = 4,
        Mythical = 5
    }

    /// <summary>
    /// Metadata for the playable character 3D skins (11 local APK + 23 remote bundles = 34 total skins).
    /// Exact original StoreModuleSettings rarities (0..5), sort order, and linkedAccessories (default bundled gear).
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
            public int storeOrder;
            public bool isFemale;
            public bool hasVariantPair;
            public bool isAltVariant;
            public bool isUnreleasedInOriginal;
            public string defaultRacketId;
            public string defaultHeadId;
            public string defaultBackId;
            public string prefabGuid;
            public string sourceTag;
        }

        // Indices 0..33 are kept stable to match OriginalBattleUIRegistry arrays and existing player saves!
        // Store Character tab sorts live characters by (rarity ASC, storeOrder ASC), matching original StoreModuleSettings 1:1.
        public static readonly SkinMeta[] LocalSkins =
        {
            // 0..4: Base customizable-clothes characters (local APK)
            new SkinMeta { id = "character_lucas",          displayName = "Lucas",          chineseName = "卢卡斯",         rarity = ItemRarity.Common,    storeOrder = 0,  isFemale = false, hasVariantPair = false, isAltVariant = false, prefabGuid = "7a18d3091ebadcd4d91368f1e5095796", sourceTag = "默认" },
            new SkinMeta { id = "character_eleanor",        displayName = "Eleanor",        chineseName = "埃莉诺",         rarity = ItemRarity.Common,    storeOrder = 1,  isFemale = true,  hasVariantPair = false, isAltVariant = false, prefabGuid = "d44accd8e9b869345831636c7fcbc5cc", sourceTag = "免费" },
            new SkinMeta { id = "character_josh",           displayName = "Josh",           chineseName = "乔什",           rarity = ItemRarity.Common,    storeOrder = 3,  isFemale = false, hasVariantPair = false, isAltVariant = false, prefabGuid = "96fa4e7d9f2484741a722455d4c9b078", sourceTag = "普通" },
            new SkinMeta { id = "character_harvey",         displayName = "Harvey",         chineseName = "哈维",           rarity = ItemRarity.Common,    storeOrder = 2,  isFemale = false, hasVariantPair = false, isAltVariant = false, prefabGuid = "2c5d729041db18a40a2959f3a92717cc", sourceTag = "普通" },
            new SkinMeta { id = "character_suki",           displayName = "Suki",           chineseName = "苏琪",           rarity = ItemRarity.Rare,      storeOrder = 5,  isFemale = true,  hasVariantPair = false, isAltVariant = false, prefabGuid = "fb1dcf2613726e6478f5ac2bb6e93216", sourceTag = "稀有" },

            // 5..10: Local full-outfit characters + Var1 variants
            new SkinMeta { id = "character_kaori",          displayName = "Kaori",          chineseName = "香织·原版",      rarity = ItemRarity.Legendary, storeOrder = 10, isFemale = true,  hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_spring_bird", prefabGuid = "5a3954c5104873146b606360257fcbbd", sourceTag = "传说" },
            new SkinMeta { id = "character_kaori_var1",     displayName = "Kaori Disciple", chineseName = "香织·弟子",      rarity = ItemRarity.Legendary, storeOrder = 10, isFemale = true,  hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_spring_bird", prefabGuid = "80f29c26c66f78d4dbad4d41c5bc03af", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_rudy",           displayName = "Rudy",           chineseName = "鲁迪·原版",      rarity = ItemRarity.Mythical,  storeOrder = 17, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_origin", prefabGuid = "13c6cd31b27f29c498265013b701430c", sourceTag = "神话" },
            new SkinMeta { id = "character_rudy_var1",      displayName = "Rudy Var1",      chineseName = "鲁迪·变体",      rarity = ItemRarity.Mythical,  storeOrder = 17, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_origin", prefabGuid = "a26ca73fc8421db40a6ab168336f9f45", sourceTag = "神话皮肤" },
            new SkinMeta { id = "character_maboroshi",      displayName = "Maboroshi",      chineseName = "幻影·原版",      rarity = ItemRarity.Mythical,  storeOrder = 18, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_psi_vortex", defaultHeadId = "head_mask_black", defaultBackId = "back_katanas", prefabGuid = "364609e06db6ff14eb1c5640f5b8f2ec", sourceTag = "神话" },
            new SkinMeta { id = "character_maboroshi_var1", displayName = "Maboroshi Var1", chineseName = "幻影·变体",      rarity = ItemRarity.Mythical,  storeOrder = 18, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_psi_vortex", defaultHeadId = "head_mask_black", defaultBackId = "back_katanas", prefabGuid = "e9d6ba999b5a4ee4fa47dfebc8dc394c", sourceTag = "神话皮肤" },

            // 11: Remote customizable-clothes base character (Kaito)
            new SkinMeta { id = "character_kaito",          displayName = "Kaito",          chineseName = "海斗",           rarity = ItemRarity.Rare,      storeOrder = 4,  isFemale = false, hasVariantPair = false, isAltVariant = false, prefabGuid = "4453c32d933eb484faeea67f883f5d70", sourceTag = "稀有" },

            // 12..33: Remote full-outfit characters + Var1 variants (exact original rarities & linkedAccessories!)
            // Note: Marvin (18-19) & Kareen (32-33) exist in APK assets with 100,000 placeholder coin cost & no IAP/TrophyRoad offer,
            // hidden via RemoteConfig in the live original game (18 live characters = 6 exact rows of 3).
            new SkinMeta { id = "character_bernadette",     displayName = "Bernadette",     chineseName = "伯纳黛特",       rarity = ItemRarity.Mythical,  storeOrder = 16, isFemale = true,  hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_good_old_beating", defaultHeadId = "head_grandma_glasses", prefabGuid = "a39bae2ca713e9a4ab8e308f23295dd3", sourceTag = "神话" },
            new SkinMeta { id = "character_bernadette_v1",  displayName = "Bernadette Alt", chineseName = "伯纳黛特·典藏",  rarity = ItemRarity.Mythical,  storeOrder = 16, isFemale = true,  hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_good_old_beating", defaultHeadId = "head_grandma_glasses", prefabGuid = "83ef195d1a9279f41839b536bc12d8b7", sourceTag = "神话皮肤" },
            new SkinMeta { id = "character_germain",        displayName = "Germain",        chineseName = "热尔曼",         rarity = ItemRarity.Epic,      storeOrder = 7,  isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_space_ranger", defaultBackId = "back_school_satchel", prefabGuid = "6da252121926e6f43b8f617d7f0d2784", sourceTag = "史诗" },
            new SkinMeta { id = "character_germain_v1",     displayName = "Germain Alt",    chineseName = "热尔曼·典藏",    rarity = ItemRarity.Epic,      storeOrder = 7,  isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_space_ranger", defaultBackId = "back_school_satchel", prefabGuid = "008dced0c74760248a939246fc50d5a0", sourceTag = "史诗皮肤" },
            new SkinMeta { id = "character_king_robin",     displayName = "King Robin",     chineseName = "罗宾王",         rarity = ItemRarity.Legendary, storeOrder = 11, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_stratosmasher", defaultHeadId = "head_moriarty_mask", prefabGuid = "a7a59ac044577054198517c313691e60", sourceTag = "传说" },
            new SkinMeta { id = "character_king_robin_v1",  displayName = "King Robin Alt", chineseName = "罗宾王·典藏",    rarity = ItemRarity.Legendary, storeOrder = 11, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_stratosmasher", defaultHeadId = "head_moriarty_mask", prefabGuid = "3aabf599d747ac047b56d82ef856e13a", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_marvin",         displayName = "Marvin",         chineseName = "马文",           rarity = ItemRarity.Epic,      storeOrder = 9,  isFemale = false, hasVariantPair = true,  isAltVariant = false, isUnreleasedInOriginal = true, defaultRacketId = "racket_doomengine", prefabGuid = "dc86ee63f9e23a1499242751baeed0d5", sourceTag = "史诗" },
            new SkinMeta { id = "character_marvin_v1",      displayName = "Marvin Alt",     chineseName = "马文·典藏",      rarity = ItemRarity.Epic,      storeOrder = 9,  isFemale = false, hasVariantPair = true,  isAltVariant = true,  isUnreleasedInOriginal = true, defaultRacketId = "racket_doomengine", prefabGuid = "c2c932de628c6654ca5b3326537332c6", sourceTag = "史诗皮肤" },
            new SkinMeta { id = "character_matizzo",        displayName = "Matizzo",        chineseName = "马蒂佐",         rarity = ItemRarity.Legendary, storeOrder = 12, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_crusty_flip", prefabGuid = "31bf6751e1ac39740812c9cf44744b84", sourceTag = "传说" },
            new SkinMeta { id = "character_matizzo_v1",     displayName = "Matizzo Alt",    chineseName = "马蒂佐·典藏",    rarity = ItemRarity.Legendary, storeOrder = 12, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_crusty_flip", prefabGuid = "ef6cc6b6e9818c745aed05dfaab35b4c", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_minho",          displayName = "Minho",          chineseName = "敏浩",           rarity = ItemRarity.Legendary, storeOrder = 13, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_turing_shot", defaultHeadId = "head_glasses_minho", prefabGuid = "835e07c2ff2d11847a9b7d565a7f3162", sourceTag = "传说" },
            new SkinMeta { id = "character_minho_v1",       displayName = "Minho Alt",      chineseName = "敏浩·典藏",      rarity = ItemRarity.Legendary, storeOrder = 13, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_turing_shot", defaultHeadId = "head_glasses_minho", prefabGuid = "2aaf03938bad44a4298528ae7e8c3a52", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_naya",           displayName = "Naya",           chineseName = "娜雅",           rarity = ItemRarity.Epic,      storeOrder = 6,  isFemale = true,  hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_cypher", defaultBackId = "back_street_bunny", prefabGuid = "2627112bd60bbae438f8c7b1c8f10942", sourceTag = "史诗" },
            new SkinMeta { id = "character_naya_v1",        displayName = "Naya Alt",       chineseName = "娜雅·典藏",      rarity = ItemRarity.Epic,      storeOrder = 6,  isFemale = true,  hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_cypher", defaultBackId = "back_street_bunny", prefabGuid = "b0c6d07a1592eb440a2aeb68e2c1c9a0", sourceTag = "史诗皮肤" },
            new SkinMeta { id = "character_salaryman42",    displayName = "Salaryman 42",   chineseName = "社畜42号",       rarity = ItemRarity.Legendary, storeOrder = 14, isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultHeadId = "head_glasses_corporate", prefabGuid = "02acbf27de4f01d4d826f23d007c5c92", sourceTag = "传说" },
            new SkinMeta { id = "character_salaryman42_v1", displayName = "Salaryman Alt",  chineseName = "社畜42号·典藏",  rarity = ItemRarity.Legendary, storeOrder = 14, isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultHeadId = "head_glasses_corporate", prefabGuid = "14cf1b9606bc7fa4995c7620e7d3d74c", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_shanti_yee",     displayName = "Shanti Yee",     chineseName = "珊蒂",           rarity = ItemRarity.Legendary, storeOrder = 15, isFemale = true,  hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_raquette_night_owl_deluxe", prefabGuid = "0048534fbc9e4a74db85fc597776c422", sourceTag = "传说" },
            new SkinMeta { id = "character_shanti_yee_v1",  displayName = "Shanti Yee Alt", chineseName = "珊蒂·典藏",      rarity = ItemRarity.Legendary, storeOrder = 15, isFemale = true,  hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_raquette_night_owl_deluxe", prefabGuid = "ed090dce46a36a8439dd825387b7a318", sourceTag = "传说皮肤" },
            new SkinMeta { id = "character_splinter",       displayName = "Splinter",       chineseName = "斯普林特",       rarity = ItemRarity.Epic,      storeOrder = 8,  isFemale = false, hasVariantPair = true,  isAltVariant = false, defaultRacketId = "racket_sniper", defaultHeadId = "head_glasses_sniper", defaultBackId = "back_drone_k2", prefabGuid = "9097b06668f73a040812db073a8a5892", sourceTag = "史诗" },
            new SkinMeta { id = "character_splinter_v1",    displayName = "Splinter Alt",   chineseName = "斯普林特·典藏",  rarity = ItemRarity.Epic,      storeOrder = 8,  isFemale = false, hasVariantPair = true,  isAltVariant = true,  defaultRacketId = "racket_sniper", defaultHeadId = "head_glasses_sniper", defaultBackId = "back_drone_k2", prefabGuid = "37095d74ce4e4a749a61077a5a43d570", sourceTag = "史诗皮肤" },
            new SkinMeta { id = "character_kareen",         displayName = "Kareen",         chineseName = "卡琳",           rarity = ItemRarity.Epic,      storeOrder = 10, isFemale = true,  hasVariantPair = true,  isAltVariant = false, isUnreleasedInOriginal = true, defaultRacketId = "racket_raquette_watson", prefabGuid = "7d49a14d1c5ca1d45b279e17adf88031", sourceTag = "史诗" },
            new SkinMeta { id = "character_kareen_v1",      displayName = "Kareen Alt",     chineseName = "卡琳·典藏",      rarity = ItemRarity.Epic,      storeOrder = 10, isFemale = true,  hasVariantPair = true,  isAltVariant = true,  isUnreleasedInOriginal = true, defaultRacketId = "racket_raquette_watson", prefabGuid = "c26b7ca4847fa914bbe1317d91f3f459", sourceTag = "史诗皮肤" }
        };

        public static string GetRarityLabel(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: return "稀有";
                case ItemRarity.SuperRare: return "超稀有";
                case ItemRarity.Epic: return "史诗";
                case ItemRarity.Legendary: return "传说";
                case ItemRarity.Mythical: return "神话";
                default: return "普通";
            }
        }

        public static Color GetRarityColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: return new Color(0.34f, 0.90f, 0.43f, 1f);
                case ItemRarity.SuperRare: return new Color(0.30f, 0.75f, 0.99f, 1f);
                case ItemRarity.Epic: return new Color(0.93f, 0.38f, 1.00f, 1f);
                case ItemRarity.Legendary: return new Color(1.00f, 0.83f, 0.22f, 1f);
                case ItemRarity.Mythical: return new Color(0.85f, 0.16f, 0.24f, 1f);
                default: return new Color(0.69f, 0.86f, 0.97f, 1f);
            }
        }
    }
}
