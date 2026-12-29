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

        [Header("Extra Original 3D Arenas (Paris..Survival, appended after New York/Sydney/Tokyo)")]
        public GameObject[] extraArenaPrefabs;
        public string[] extraArenaNames;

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
#endif
        }
    }
}
