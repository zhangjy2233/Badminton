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

        [Header("Tutorial UI & Gesture Animation Prefabs (Original)")]
        public GameObject swipeTutoScreenPrefab;
        public GameObject tutorialUIPrefab;
        public GameObject tutorialTargetPrefab;

        [Header("Home Wardrobe / Skin Store Prefabs (Original)")]
        public GameObject cadreStorePrefab;
        public GameObject storeItemUIPrefab;
        public GameObject storeBackgroundPrefab;
        public Sprite[] characterSkinIcons;  // Circular head portraits (*_ico) for Characters tab
        public Sprite[] variantSwatchIcons;  // Color-swatch balls (* base / * Alt) for Variants/Outfits tab
        public Sprite skinEntryIcon;
        public ClothingCosmeticEntry[] topClothes;    // 35 local original T-Shirts
        public ClothingCosmeticEntry[] bottomClothes; // 12 local original Shorts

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
#endif
        }
    }
}
