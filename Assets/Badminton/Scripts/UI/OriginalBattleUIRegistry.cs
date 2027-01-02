using System;
using UnityEngine;

namespace Badminton.Battle
{
    [Serializable]
    public struct ClothingCosmeticEntry
    {
        public string id;
        public string chineseName;
        public ItemRarity rarity;
        public int coinCost;
        public bool freeDefault;
        public bool hasLocalTexture;
        public Material material;
        public Sprite icon;
    }

    public enum GearSlotType
    {
        Racket = 0,
        Head = 1,
        Back = 2
    }

    [Serializable]
    public struct GearEquipmentEntry
    {
        public string id;
        public string chineseName;
        public GearSlotType slotType;
        public ItemRarity rarity;
        public int coinCost;
        public bool freeDefault;
        public string linkedGadgetId; // Maps 1:1 to GadgetCatalog (Racket->Strings, Back->Shoes, Head->Drinks)
        public GameObject prefab;
        public Sprite icon;
    }

    /// <summary>
    /// Holds direct Unity prefab references to the 7 authentic original Battle & Tutorial UI prefabs
    /// (stored cleanly under Assets/Badminton/Prefabs/UI/Battle/ and Prefabs/Gameplay/).
    /// Loaded via Resources.Load&lt;OriginalBattleUIRegistry&gt;("OriginalBattleUIRegistry") so both
    /// Unity Editor and Douyin/WebGL builds automatically bundle and resolve them with zero scene edits.
    /// </summary>
    [CreateAssetMenu(fileName = "OriginalBattleUIRegistry", menuName = "Badminton/Original Battle UI Registry")]
    public class OriginalBattleUIRegistry : ScriptableObject
    {
        [Header("In-Battle HUD & Animation Prefabs (Original)")]
        public GameObject gameCanvasPrefab;
        public GameObject scoreScreenPrefab;
        public GameObject serveCanvasPrefab;
        public GameObject messageScreenPrefab;
        public GameObject feedbackMessagePrefab;
        public GameObject matchOverScreenPrefab;
        public GameObject inOutIndicatorPrefab;

        [Header("Tutorial UI & Gesture Animation Prefabs (Original)")]
        public GameObject swipeTutoScreenPrefab;
        public GameObject tutorialUIPrefab;
        public GameObject tutorialTargetPrefab;

        [Header("Home Wardrobe / Skin Store Prefabs (Original)")]
        public GameObject cadreStorePrefab;
        public GameObject storeItemUIPrefab;
        public GameObject storeBackgroundPrefab;
        public GameObject[] characterSkinPrefabs; // All 34 character 3D renderer prefabs (11 local + 23 remote)
        public Sprite[] characterSkinIcons;       // Circular head portraits (*_ico) for all 34 skins
        public Sprite[] variantSwatchIcons;       // Color-swatch balls (* base / * Alt) for all 34 skins
        public Sprite skinEntryIcon;
        public Sprite noneSlotIcon;
        public Sprite[] rarityOutlineSprites;     // 6 exact original Outline *.asset thick rings (Common..Mythical)
        public ClothingCosmeticEntry[] topClothes;    // 36 local original T-Shirts
        public ClothingCosmeticEntry[] bottomClothes; // 12 local original Shorts

        [Header("Visible 3D Equipment = 34 Official Buffs (Step 3)")]
        public GearEquipmentEntry[] rackets;         // 11 3D Rackets -> 11 Strings Buffs
        public GearEquipmentEntry[] headAccessories; // 11 3D Head    -> 11 Drinks Buffs
        public GearEquipmentEntry[] backAccessories; // 12 3D Back    -> 12 Shoes Buffs

        [Header("Phase 1 Rank & Trophy Road UI Prefabs (Original)")]
        public GameObject tabViewHomePrefab;
        public GameObject canvasTopHomePrefab;
        public GameObject bagsSectionPrefab;
        public GameObject noBagSlotsLeftPrefab;
        public GameObject trophyRoadPrefab;
        public GameObject trophyRoadRewardPrefab;
        public GameObject trophyRoadEndRewardPrefab;
        public GameObject searchingMatchPrefab;
        public GameObject claimLeagueRewardPrefab;
        public GameObject bagRevealPrefab;
        public GameObject singleItemRevealPrefab;
        public GameObject infoBoxPrefab;
        public GameObject tabViewShopPrefab;
        public GameObject compareStatsPrefab;
        public GameObject[] leagueIconPrefabs;       // IconLeague_1..8
        public GameObject greenBagRendererPrefab;    // chest_common
        public GameObject blueBagRendererPrefab;     // chest_rare
        public GameObject purpleBagRendererPrefab;   // chest_epic
        public GameObject goldenBagRendererPrefab;   // chest_legend
        public Sprite coinIconSprite;
        public Sprite gemIconSprite;
        public Sprite trophyIconSprite;
        public Sprite lockIconSprite;
        public Sprite checkIconSprite;
        public Sprite bagGreenIconSprite;
        public Sprite bagBlueIconSprite;
        public Sprite bagPurpleIconSprite;
        public Sprite bagGoldenIconSprite;

        public GameObject GetBagRendererPrefab(string chestId)
        {
            switch (chestId)
            {
                case "chest_rare": return blueBagRendererPrefab;
                case "chest_epic": return purpleBagRendererPrefab;
                case "chest_legend": return goldenBagRendererPrefab;
                default: return greenBagRendererPrefab;
            }
        }

        public GameObject GetLeagueIconPrefab(int majorTierIndex)
        {
            if (leagueIconPrefabs == null || leagueIconPrefabs.Length == 0) return null;
            int idx = Mathf.Clamp(majorTierIndex, 0, leagueIconPrefabs.Length - 1);
            return leagueIconPrefabs[idx];
        }

        public Sprite GetCharacterIconById(string charId)
        {
            int idx = RankConfigDatabase.GetCharacterSkinIndex(charId);
            if (characterSkinIcons != null && idx >= 0 && idx < characterSkinIcons.Length)
                return characterSkinIcons[idx];
            return null;
        }

        public Sprite GetRarityOutlineSprite(ItemRarity rarity)
        {
            if (rarityOutlineSprites == null || rarityOutlineSprites.Length == 0) return null;
            int idx = Mathf.Clamp((int)rarity, 0, rarityOutlineSprites.Length - 1);
            return rarityOutlineSprites[idx];
        }

        public Material FindTopMaterial(string topId)
        {
            if (topClothes == null || string.IsNullOrEmpty(topId)) return null;
            for (int i = 0; i < topClothes.Length; i++)
                if (topClothes[i].id == topId) return topClothes[i].material;
            return null;
        }

        public Material FindBottomMaterial(string bottomId)
        {
            if (bottomClothes == null || string.IsNullOrEmpty(bottomId)) return null;
            for (int i = 0; i < bottomClothes.Length; i++)
                if (bottomClothes[i].id == bottomId) return bottomClothes[i].material;
            return null;
        }

        public bool TryFindRacket(string id, out GearEquipmentEntry entry)
        {
            if (rackets != null && !string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < rackets.Length; i++)
                    if (rackets[i].id == id) { entry = rackets[i]; return true; }
            }
            if (rackets != null && rackets.Length > 0)
            {
                entry = rackets[0];
                return true;
            }
            entry = default;
            return false;
        }

        public bool TryFindHead(string id, out GearEquipmentEntry entry)
        {
            if (headAccessories != null && !string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < headAccessories.Length; i++)
                    if (headAccessories[i].id == id) { entry = headAccessories[i]; return true; }
            }
            entry = default;
            return false;
        }

        public bool TryFindBack(string id, out GearEquipmentEntry entry)
        {
            if (backAccessories != null && !string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < backAccessories.Length; i++)
                    if (backAccessories[i].id == id) { entry = backAccessories[i]; return true; }
            }
            entry = default;
            return false;
        }

        public bool TryFindGearByGadgetId(string gadgetId, GadgetCategory category, out GearEquipmentEntry entry)
        {
            GearEquipmentEntry[] arr = category == GadgetCategory.Strings ? rackets
                : (category == GadgetCategory.Drinks ? headAccessories : backAccessories);
            if (arr != null && !string.IsNullOrEmpty(gadgetId))
            {
                for (int i = 0; i < arr.Length; i++)
                    if (arr[i].linkedGadgetId == gadgetId) { entry = arr[i]; return true; }
            }
            entry = default;
            return false;
        }

        public Sprite FindGearIconForGadget(string gadgetId, GadgetCategory category)
        {
            return TryFindGearByGadgetId(gadgetId, category, out GearEquipmentEntry e) ? e.icon : null;
        }

        [Header("Chinese Dynamic TTF Font (NotoSansSC-Black)")]
        public Font chineseTtfFont;

        private static OriginalBattleUIRegistry _cached;

        public static OriginalBattleUIRegistry Load()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<OriginalBattleUIRegistry>("OriginalBattleUIRegistry");
            if (_cached == null)
            {
                _cached = CreateInstance<OriginalBattleUIRegistry>();
            }
            _cached.EnsureEditorFallbackLoaded();
            return _cached;
        }

        public void EnsureEditorFallbackLoaded()
        {
#if UNITY_EDITOR
            if (gameCanvasPrefab == null)
                gameCanvasPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/GameCanvas.prefab");
            if (scoreScreenPrefab == null)
                scoreScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/ScoreScreen.prefab");
            if (serveCanvasPrefab == null)
                serveCanvasPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/ServeCanvas.prefab");
            if (messageScreenPrefab == null)
                messageScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/MessageScreen.prefab");
            if (feedbackMessagePrefab == null)
                feedbackMessagePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/Gameplay/FeedbackMessage.prefab");
            if (swipeTutoScreenPrefab == null)
                swipeTutoScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/SwipeTutoScreen.prefab");
            if (tutorialUIPrefab == null)
                tutorialUIPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/TutorialUI.prefab");
            if (tutorialTargetPrefab == null)
                tutorialTargetPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/Gameplay/TutorialTarget.prefab");
            if (chineseTtfFont == null)
                chineseTtfFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Badminton/Art/Fonts/NotoSansSC-Black.ttf");
            if (cadreStorePrefab == null)
                cadreStorePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Cadre_Store.prefab");
            if (storeItemUIPrefab == null)
                storeItemUIPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/StoreItemUI.prefab");
            if (storeBackgroundPrefab == null)
                storeBackgroundPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Store Background.prefab");
            if (skinEntryIcon == null)
                skinEntryIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Badminton/Art/Sprites/Icon_store_Tshirt_only.asset");
            if (characterSkinIcons == null || characterSkinIcons.Length < 11)
            {
                string[] paths =
                {
                    "Assets/Badminton/Art/Sprites/Lucas_ico.asset",
                    "Assets/Badminton/Art/Sprites/Eleanor_ico.asset",
                    "Assets/Badminton/Art/Sprites/Josh_ico.asset",
                    "Assets/Badminton/Art/Sprites/Harvey_ico.asset",
                    "Assets/Badminton/Art/Sprites/Suki_ico.asset",
                    "Assets/Badminton/Art/Sprites/Kaori_ico.asset",
                    "Assets/Badminton/Art/Sprites/Kaori_ico.asset",
                    "Assets/Badminton/Art/Sprites/Rudy_ico.asset",
                    "Assets/Badminton/Art/Sprites/Rudy_ico.asset",
                    "Assets/Badminton/Art/Sprites/Maboroshi_ico.asset",
                    "Assets/Badminton/Art/Sprites/Maboroshi_ico.asset",
                };
                characterSkinIcons = new Sprite[paths.Length];
                for (int i = 0; i < paths.Length; i++)
                    characterSkinIcons[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            }
            if (variantSwatchIcons == null || variantSwatchIcons.Length < 11)
            {
                string[] vPaths =
                {
                    null, null, null, null, null,
                    "Assets/Badminton/Art/Sprites/Kaori base.asset",
                    "Assets/Badminton/Art/Sprites/Kaori Alt.asset",
                    "Assets/Badminton/Art/Sprites/Rudy base.asset",
                    "Assets/Badminton/Art/Sprites/Rudy Alt.asset",
                    "Assets/Badminton/Art/Sprites/Maboroshi base.asset",
                    "Assets/Badminton/Art/Sprites/Maboroshi Alt.asset",
                };
                variantSwatchIcons = new Sprite[vPaths.Length];
                for (int i = 0; i < vPaths.Length; i++)
                    if (!string.IsNullOrEmpty(vPaths[i]))
                        variantSwatchIcons[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(vPaths[i]);
            }
            EnsurePhase1PrefabsEditorLoaded();
#endif
        }

#if UNITY_EDITOR
        public void EnsurePhase1PrefabsEditorLoaded()
        {
            if (tabViewHomePrefab == null) tabViewHomePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/TabView_Home.prefab");
            if (canvasTopHomePrefab == null) canvasTopHomePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/CanvasTopHome.prefab");
            if (bagsSectionPrefab == null) bagsSectionPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/BagsSection.prefab");
            if (noBagSlotsLeftPrefab == null) noBagSlotsLeftPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Cadre_No_Bag_Slots_Left_Screen.prefab");
            if (trophyRoadPrefab == null) trophyRoadPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Cadre_Trophy_Road_new.prefab");
            if (trophyRoadRewardPrefab == null) trophyRoadRewardPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/TrophyRoadReward.prefab");
            if (trophyRoadEndRewardPrefab == null) trophyRoadEndRewardPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/TrophyRoadEndReward.prefab");
            if (searchingMatchPrefab == null) searchingMatchPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/SearchingMatchScreen.prefab");
            if (claimLeagueRewardPrefab == null) claimLeagueRewardPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Cadre_Claim_League_Reward.prefab");
            if (bagRevealPrefab == null) bagRevealPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Bag_Reveal.prefab");
            if (singleItemRevealPrefab == null) singleItemRevealPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Single_Item_Reveal.prefab");
            if (infoBoxPrefab == null) infoBoxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/Cadre_Info_Box Variant.prefab");
            if (tabViewShopPrefab == null) tabViewShopPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Home/TabView_Shop.prefab");
            if (compareStatsPrefab == null) compareStatsPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/Cadre_CompareStats.prefab");

            if (leagueIconPrefabs == null || leagueIconPrefabs.Length < 8)
            {
                leagueIconPrefabs = new GameObject[8];
                for (int i = 0; i < 8; i++)
                    leagueIconPrefabs[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Badminton/Prefabs/UI/Common/IconLeague_{i + 1}.prefab");
            }
            if (greenBagRendererPrefab == null) greenBagRendererPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/Green Bag renderer.prefab");
            if (blueBagRendererPrefab == null) blueBagRendererPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/Blue Bag renderer.prefab");
            if (purpleBagRendererPrefab == null) purpleBagRendererPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/Purple Bag renderer.prefab");
            if (goldenBagRendererPrefab == null) goldenBagRendererPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Common/Golden Bag renderer.prefab");

            if (coinIconSprite == null) coinIconSprite = FindSpriteByName("ItemIcon_Money_Coin");
            if (gemIconSprite == null) gemIconSprite = FindSpriteByName("ItemIcon_Money_Diamond");
            if (trophyIconSprite == null) trophyIconSprite = FindSpriteByName("Icon_Trophy");
            if (lockIconSprite == null) lockIconSprite = FindSpriteByName("Locker ico");
            if (checkIconSprite == null) checkIconSprite = FindSpriteByName("Tic");
        }

        private static Sprite FindSpriteByName(string spriteName)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(spriteName + " t:Sprite", new[] { "Assets/Badminton/Art" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null && sp.name.Equals(spriteName, StringComparison.OrdinalIgnoreCase))
                    return sp;
            }
            if (guids.Length > 0)
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }
#endif
    }
}
