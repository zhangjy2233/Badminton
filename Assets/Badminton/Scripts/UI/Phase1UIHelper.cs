using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Shared UGUI/TMP builder &amp; prefab-adaptation utilities for Phase 1 Rank/TrophyRoad/Chest/Shop screens.
    /// Guarantees crisp Chinese rendering, clean portrait 1080x1920 scaling, and unified rarity palette.
    /// </summary>
    public static class Phase1UIHelper
    {
        public static readonly Color ColNavyDark = new Color(0.055f, 0.095f, 0.175f, 0.96f);
        public static readonly Color ColNavyPanel = new Color(0.090f, 0.145f, 0.255f, 0.96f);
        public static readonly Color ColCardSurface = new Color(0.125f, 0.195f, 0.325f, 0.97f);
        public static readonly Color ColGold = new Color(1.00f, 0.84f, 0.22f, 1f);
        public static readonly Color ColCyan = new Color(0.32f, 0.86f, 1.00f, 1f);
        public static readonly Color ColGreen = new Color(0.17f, 0.78f, 0.42f, 1f);
        public static readonly Color ColBlue = new Color(0.16f, 0.56f, 0.95f, 1f);
        public static readonly Color ColOrange = new Color(0.95f, 0.48f, 0.14f, 1f);
        public static readonly Color ColRed = new Color(0.88f, 0.27f, 0.27f, 1f);
        public static readonly Color ColPurple = new Color(0.66f, 0.34f, 0.95f, 1f);
        public static readonly Color ColMuted = new Color(0.68f, 0.76f, 0.88f, 1f);
        public static readonly Color ColDisabled = new Color(0.28f, 0.33f, 0.42f, 0.95f);

        public static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static string FormatCountdown(long totalSec)
        {
            if (totalSec <= 0) return "00:00:00";
            long h = totalSec / 3600;
            long m = (totalSec % 3600) / 60;
            long s = totalSec % 60;
            return $"{h:00}:{m:00}:{s:00}";
        }

        public static string FormatDurationShort(int minutes)
        {
            if (minutes >= 60 && minutes % 60 == 0) return $"{minutes / 60}小时";
            return $"{minutes}分钟";
        }

        public static Color GetChestColor(string chestId)
        {
            switch (chestId)
            {
                case "chest_rare": return ColBlue;
                case "chest_epic": return ColPurple;
                case "chest_legend": return ColGold;
                default: return ColGreen;
            }
        }

        public static string GetChestShortName(string chestId)
        {
            var c = RankConfigDatabase.GetChest(chestId);
            return c != null ? c.displayName : "普通礼盒";
        }

        public static Font ResolveChineseFont(Font fallback = null)
        {
            var reg = OriginalBattleUIRegistry.Load();
            if (reg != null && reg.chineseTtfFont != null) return reg.chineseTtfFont;
            if (fallback != null) return fallback;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static GameObject CreateOverlayCanvas(string name, int sortingOrder, out Canvas canvas)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        public static void StretchFull(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(
            Transform parent, string name, string content, Font font, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool outline = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font != null ? font : ResolveChineseFont();
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.text = content;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0f, 0f, 0f, 0.72f);
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        public static Button CreateButton(
            Transform parent, string name, string label, Font font, int fontSize, Color bgColor,
            out Image bgImg, out Text labelTxt, Action onClick = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bgImg = go.GetComponent<Image>();
            bgImg.color = bgColor;
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.45f);
            ol.effectDistance = new Vector2(2f, -2f);

            labelTxt = CreateText(go.transform, "Label", label, font, fontSize, Color.white, TextAnchor.MiddleCenter, true);
            StretchFull(labelTxt.rectTransform);
            labelTxt.resizeTextForBestFit = true;
            labelTxt.resizeTextMinSize = Mathf.Max(16, fontSize - 12);
            labelTxt.resizeTextMaxSize = fontSize;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bgImg;
            if (onClick != null) btn.OnGameClick(() => onClick());
            return btn;
        }

        public static void AddLayoutSize(GameObject go, float minW = -1f, float minH = -1f, float prefW = -1f, float prefH = -1f, float flexW = -1f, float flexH = -1f)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minW >= 0f) le.minWidth = minW;
            if (minH >= 0f) le.minHeight = minH;
            if (prefW >= 0f) le.preferredWidth = prefW;
            if (prefH >= 0f) le.preferredHeight = prefH;
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (flexH >= 0f) le.flexibleHeight = flexH;
        }

        public static GameObject SpawnUIPrefabIcon(GameObject prefab, Transform parent, float scale = 1f)
        {
            if (prefab == null || parent == null) return null;
            var inst = UnityEngine.Object.Instantiate(prefab, parent, false);
            var rt = inst.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one * scale;
            }
            DisableAllRaycasts(inst);
            AttachUIParticles(inst);
            BattleHUDController.EnsureTMPChineseFallbackOnTree(inst);
            return inst;
        }

        public static void DisableAllRaycasts(GameObject root)
        {
            if (root == null) return;
            var graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;
        }

        public static void AttachUIParticles(GameObject root)
        {
            if (root == null) return;
            var systems = root.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                var g = systems[i].GetComponent<UIParticleGraphic>();
                if (g == null) g = systems[i].gameObject.AddComponent<UIParticleGraphic>();
                g.BindParticleSystem(systems[i]);
            }
        }

        public static void ApplyDynamicChineseFont(GameObject root)
        {
            if (root == null) return;
            var reg = OriginalBattleUIRegistry.Load();
            BattleHUDController.EnsureDynamicChineseFallback(reg);
            BattleHUDController.EnsureTMPChineseFallbackOnTree(root);
        }

        /// <summary>Mounts the authentic Universal BG subtree cloned from an original prefab for crisp brand look.</summary>
        public static RawImage TryMountOriginalUniversalBG(Transform parent, GameObject sourcePrefab, string bgVariant = "BG Basic")
        {
            if (parent == null || sourcePrefab == null) return null;
            Transform srcBg = sourcePrefab.transform.Find("Root/Universal BG");
            if (srcBg == null) srcBg = sourcePrefab.transform.Find("Root/BG/Universal BG");
            if (srcBg == null) return null;

            var inst = UnityEngine.Object.Instantiate(srcBg.gameObject, parent, false);
            inst.name = "UniversalBG";
            inst.SetActive(true);
            StretchFull(inst.GetComponent<RectTransform>());
            DisableAllRaycasts(inst);
            AttachUIParticles(inst);

            RawImage scroller = null;
            for (int i = 0; i < inst.transform.childCount; i++)
            {
                Transform ch = inst.transform.GetChild(i);
                bool active = ch.name == bgVariant;
                ch.gameObject.SetActive(active);
                if (active)
                {
                    var pat = ch.Find("PatternScrolling");
                    if (pat != null)
                    {
                        scroller = pat.GetComponent<RawImage>();
                        if (scroller != null)
                            scroller.uvRect = new Rect(0f, 0f, 5f, 5f);
                    }
                }
            }
            return scroller;
        }
    }
}
