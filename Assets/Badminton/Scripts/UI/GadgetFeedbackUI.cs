using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact port of original GadgetFeedbackUI + in-match equipped Gadget HUD slots:
    /// - Bottom-left (P1) & Top-left (AI) 3-slot equipped Gadget icon strips with original 2D icons,
    ///   rarity borders, stack counters (×N), countdown timers (14s), and Poison disabled overlay.
    /// - Floating green/red Buff & Debuff pill tags anchored over PlayerOne / PlayerTwo when
    ///   Gadgets activate, stack, sabotage, or expire in battle.
    /// </summary>
    public class GadgetFeedbackUI : MonoBehaviour
    {
        private MatchController _match;
        private Font _font;
        private Canvas _canvas;
        private RectTransform _canvasRect;

        private GameObject _p1StripRoot;
        private GameObject _p2StripRoot;
        private SlotCard[] _p1Cards;
        private SlotCard[] _p2Cards;

        private Transform _floatingLayer;
        private int _activePopupsP1;
        private int _activePopupsP2;
        private bool _showCornerStrips = true;

        public void SetCornerStripsVisible(bool visible)
        {
            _showCornerStrips = visible;
            if (_p1StripRoot != null && !visible) _p1StripRoot.SetActive(false);
            if (_p2StripRoot != null && !visible) _p2StripRoot.SetActive(false);
        }

        private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();
        private static readonly GadgetCategory[] SlotOrder = { GadgetCategory.Shoes, GadgetCategory.Strings, GadgetCategory.Drinks };

        private class SlotCard
        {
            public GameObject root;
            public Image borderImg;
            public RawImage iconImg;
            public AspectRatioFitter aspect;
            public Text nameText;
            public Text badgeText;
            public Image badgeBg;
        }

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = GetComponentInParent<Canvas>();
            _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : GetComponent<RectTransform>();

            BuildUI();

            if (_match != null)
            {
                _match.Gadgets.OnGadgetTriggered += HandleGadgetTriggered;
            }
            RefreshStrips();
        }

        private void OnDestroy()
        {
            if (_match != null)
            {
                _match.Gadgets.OnGadgetTriggered -= HandleGadgetTriggered;
            }
        }

        private void Update()
        {
            if (_match == null) return;
            RefreshStrips();
        }

        private void BuildUI()
        {
            RectTransform rt = GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            // Floating popup layer (rendered behind GM modal, non-blocking raycasts)
            GameObject fl = new GameObject("FloatingGadgetTags", typeof(RectTransform));
            fl.transform.SetParent(transform, false);
            RectTransform flRt = fl.GetComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero;
            flRt.anchorMax = Vector2.one;
            flRt.offsetMin = Vector2.zero;
            flRt.offsetMax = Vector2.zero;
            _floatingLayer = fl.transform;

            // Player One equipped strip (bottom-left above stamina bar)
            _p1StripRoot = CreateStripContainer("P1_GadgetStrip", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 128f));
            _p1Cards = new SlotCard[3];
            for (int i = 0; i < 3; i++)
                _p1Cards[i] = CreateSlotCard(_p1StripRoot.transform, "P1_Slot_" + i, 96f, 118f);

            // Player Two (AI) equipped strip (top-left under scoreboard)
            _p2StripRoot = CreateStripContainer("P2_GadgetStrip", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -124f));
            _p2Cards = new SlotCard[3];
            for (int i = 0; i < 3; i++)
                _p2Cards[i] = CreateSlotCard(_p2StripRoot.transform, "P2_Slot_" + i, 82f, 100f);
        }

        private GameObject CreateStripContainer(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;

            HorizontalLayoutGroup hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter csf = go.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        private SlotCard CreateSlotCard(Transform parent, string name, float width, float height)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            Image borderImg = root.GetComponent<Image>();
            borderImg.color = new Color(0.25f, 0.35f, 0.50f, 0.92f);
            borderImg.raycastTarget = false;

            // Inner dark background
            GameObject inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(root.transform, false);
            RectTransform inRt = inner.GetComponent<RectTransform>();
            inRt.anchorMin = Vector2.zero;
            inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(3f, 3f);
            inRt.offsetMax = new Vector2(-3f, -3f);
            Image innerImg = inner.GetComponent<Image>();
            innerImg.color = new Color(0.08f, 0.12f, 0.20f, 0.92f);
            innerImg.raycastTarget = false;

            // Icon container (top 68%)
            GameObject iconBox = new GameObject("IconBox", typeof(RectTransform));
            iconBox.transform.SetParent(inner.transform, false);
            RectTransform ibRt = iconBox.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.08f, 0.26f);
            ibRt.anchorMax = new Vector2(0.92f, 0.94f);
            ibRt.offsetMin = Vector2.zero;
            ibRt.offsetMax = Vector2.zero;

            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            iconObj.transform.SetParent(iconBox.transform, false);
            RectTransform icRt = iconObj.GetComponent<RectTransform>();
            icRt.anchorMin = Vector2.zero;
            icRt.anchorMax = Vector2.one;
            icRt.offsetMin = Vector2.zero;
            icRt.offsetMax = Vector2.zero;
            RawImage raw = iconObj.GetComponent<RawImage>();
            raw.raycastTarget = false;
            AspectRatioFitter arf = iconObj.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            // Bottom name label
            GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameObj.transform.SetParent(inner.transform, false);
            RectTransform nmRt = nameObj.GetComponent<RectTransform>();
            nmRt.anchorMin = new Vector2(0f, 0f);
            nmRt.anchorMax = new Vector2(1f, 0.28f);
            nmRt.offsetMin = new Vector2(2f, 2f);
            nmRt.offsetMax = new Vector2(-2f, 0f);
            Text nmTxt = nameObj.GetComponent<Text>();
            nmTxt.font = _font;
            nmTxt.fontSize = width >= 90f ? 17 : 15;
            nmTxt.color = new Color(0.94f, 0.97f, 1f, 1f);
            nmTxt.alignment = TextAnchor.MiddleCenter;
            nmTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            nmTxt.verticalOverflow = VerticalWrapMode.Overflow;
            nmTxt.raycastTarget = false;

            // Top-right badge pill (stack / countdown / disabled)
            GameObject badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(root.transform, false);
            RectTransform bRt = badgeObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(4f, 4f);
            bRt.sizeDelta = new Vector2(54f, 26f);
            Image bImg = badgeObj.GetComponent<Image>();
            bImg.color = new Color(0.14f, 0.64f, 0.36f, 0.96f);
            bImg.raycastTarget = false;

            GameObject bTxtObj = new GameObject("BadgeText", typeof(RectTransform), typeof(Text));
            bTxtObj.transform.SetParent(badgeObj.transform, false);
            RectTransform btRt = bTxtObj.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = Vector2.zero;
            btRt.offsetMax = Vector2.zero;
            Text bTxt = bTxtObj.GetComponent<Text>();
            bTxt.font = _font;
            bTxt.fontSize = 15;
            bTxt.color = Color.white;
            bTxt.alignment = TextAnchor.MiddleCenter;
            bTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            bTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bTxt.raycastTarget = false;

            root.SetActive(false);
            return new SlotCard
            {
                root = root,
                borderImg = borderImg,
                iconImg = raw,
                aspect = arf,
                nameText = nmTxt,
                badgeText = bTxt,
                badgeBg = bImg
            };
        }

        public void RefreshStrips()
        {
            if (_match == null) return;
            if (!_showCornerStrips)
            {
                if (_p1StripRoot != null && _p1StripRoot.activeSelf) _p1StripRoot.SetActive(false);
                if (_p2StripRoot != null && _p2StripRoot.activeSelf) _p2StripRoot.SetActive(false);
                return;
            }
            RefreshSideStrip(PlayerType.PlayerOne, _p1StripRoot, _p1Cards);
            RefreshSideStrip(PlayerType.PlayerTwo, _p2StripRoot, _p2Cards);
        }

        private void RefreshSideStrip(PlayerType side, GameObject stripRoot, SlotCard[] cards)
        {
            if (stripRoot == null || cards == null) return;
            GadgetLoadout loadout = _match.Gadgets.GetLoadout(side);
            int visibleCount = 0;

            for (int i = 0; i < 3; i++)
            {
                GadgetCategory cat = SlotOrder[i];
                string id = loadout.GetSlot(cat);
                GadgetDefinition def = GadgetCatalog.Get(id);
                SlotCard card = cards[i];

                if (def == null)
                {
                    if (card.root.activeSelf) card.root.SetActive(false);
                    continue;
                }

                visibleCount++;
                if (!card.root.activeSelf) card.root.SetActive(true);

                Texture2D tex = LoadGadgetIcon(id);
                if (tex != null && card.iconImg.texture != tex)
                {
                    card.iconImg.texture = tex;
                    card.aspect.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
                }

                string badge = _match.Gadgets.GetSlotLiveBadge(side, cat, out bool isDisabled, out bool isExpired);
                card.borderImg.color = isDisabled
                    ? new Color(0.88f, 0.20f, 0.20f, 0.96f)
                    : (isExpired ? new Color(0.36f, 0.38f, 0.44f, 0.72f) : CharacterSkinCatalog.GetRarityColor(def.rarity));

                card.iconImg.color = (isDisabled || isExpired) ? new Color(0.45f, 0.45f, 0.45f, 0.7f) : Color.white;
                card.nameText.text = TrimShortName(def.chineseName);
                card.badgeText.text = badge;
                card.badgeBg.color = isDisabled
                    ? new Color(0.82f, 0.18f, 0.18f, 0.96f)
                    : (isExpired ? new Color(0.32f, 0.34f, 0.40f, 0.90f) : new Color(0.12f, 0.56f, 0.34f, 0.96f));
            }

            bool shouldShow = visibleCount > 0;
            if (stripRoot.activeSelf != shouldShow)
                stripRoot.SetActive(shouldShow);
        }

        private float nextSound;
        private void HandleGadgetTriggered(PlayerType targetSide, string gadgetId, string message, bool isPositive, bool activated)
        {
            if (!gameObject.activeInHierarchy) return;
            if(activated && Time.unscaledTime>=nextSound)
            {
                nextSound=Time.unscaledTime+.3f;
                _match.audioManager?.PlayGadget(false);
            }
            StartCoroutine(SpawnFloatingTagRoutine(targetSide, gadgetId, message, isPositive));
        }

        private IEnumerator SpawnFloatingTagRoutine(PlayerType targetSide, string gadgetId, string message, bool isPositive)
        {
            int stackIdx = targetSide == PlayerType.PlayerOne ? _activePopupsP1++ : _activePopupsP2++;

            GameObject pill = new GameObject("GadgetTag", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            pill.transform.SetParent(_floatingLayer, false);

            RectTransform rt = pill.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(310f, 54f);
            Image bg = pill.GetComponent<Image>();
            var assets=GadgetAssets.Load();
            var tag=isPositive?assets.positiveTag:assets.negativeTag;
            bg.sprite=assets.Original(tag,"RB_256px White");
            bg.type=Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier=5f;
            bg.color = isPositive
                ? new Color(0.10f, 0.58f, 0.32f, 0.94f)
                : new Color(0.78f, 0.18f, 0.22f, 0.94f);
            bg.raycastTarget = false;

            CanvasGroup cg = pill.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var tex = LoadGadgetIcon(gadgetId);
            if (tex)
            {
                var icon = new GameObject("Icon",typeof(RectTransform),typeof(RawImage));
                var box = (RectTransform)icon.transform;
                box.SetParent(pill.transform,false);
                box.anchorMin=box.anchorMax=new Vector2(0f,.5f);
                box.anchoredPosition=new Vector2(30f,0);
                float scale=44f/Mathf.Max(tex.width,tex.height);
                box.sizeDelta=new Vector2(tex.width*scale,tex.height*scale);
                var image=icon.GetComponent<RawImage>();
                image.texture=tex;
                image.raycastTarget=false;
            }

            // Right label text
            GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblObj.transform.SetParent(pill.transform, false);
            RectTransform lRt = lblObj.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(tex != null ? 58f : 14f, 0f);
            lRt.offsetMax = new Vector2(-12f, 0f);

            Text txt = lblObj.GetComponent<Text>();
            txt.font = _font;
            txt.fontSize = 22;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.resizeTextForBestFit=true;
            txt.resizeTextMinSize=16;
            txt.resizeTextMaxSize=22;
            txt.horizontalOverflow=HorizontalWrapMode.Wrap;
            txt.verticalOverflow=VerticalWrapMode.Truncate;
            rt.sizeDelta = new Vector2(Mathf.Clamp(108f+message.Length*22f,318f,530f),54f);
            txt.text = (isPositive ? "▲ " : "▼ ") + message;
            txt.raycastTarget = false;

            // Position over target player projected to Canvas coordinates
            Vector2 startAnchored = GetAnchorPosForPlayer(targetSide, stackIdx);
            rt.anchoredPosition = startAnchored;

            // Unscaled animation so even equipping in paused GM or immediate start pops smoothly
            float elapsed = 0f;
            const float totalDuration = 1.85f;
            while (elapsed < totalDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / totalDuration);

                // Pop-in scale (first 12%)
                float scale = t < 0.12f
                    ? Mathf.Lerp(0.65f, 1.06f, t / 0.12f)
                    : (t < 0.22f ? Mathf.Lerp(1.06f, 1.0f, (t - 0.12f) / 0.10f) : 1f);
                rt.localScale = Vector3.one * (scale * .8f);

                // Gentle upward float
                rt.anchoredPosition = startAnchored + new Vector2(0f, t * 72f);

                // Fade out in final 28%
                cg.alpha = t > 0.72f ? Mathf.Clamp01(1f - (t - 0.72f) / 0.28f) : 1f;
                yield return null;
            }

            if (targetSide == PlayerType.PlayerOne) _activePopupsP1 = Mathf.Max(0, _activePopupsP1 - 1);
            else _activePopupsP2 = Mathf.Max(0, _activePopupsP2 - 1);

            if (pill != null) Destroy(pill);
        }

        private Vector2 GetAnchorPosForPlayer(PlayerType side, int stackIdx)
        {
            PlayerController pc = _match != null
                ? (side == PlayerType.PlayerOne ? _match.playerOne : _match.playerTwo)
                : null;
            Camera cam = Camera.main;

            if (pc != null && cam != null && _canvasRect != null)
            {
                Vector3 worldPos = pc.transform.position + Vector3.up * 1.75f;
                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z > 0f &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _canvasRect, screenPos, _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? cam : null, out Vector2 localPt))
                {
                    float xClamped = Mathf.Clamp(localPt.x, -_canvasRect.rect.width * 0.25f, _canvasRect.rect.width * 0.25f);
                    float yOffset = (stackIdx % 4) * 55f;
                    return new Vector2(xClamped, localPt.y + yOffset);
                }
            }

            float fallbackY = side == PlayerType.PlayerOne ? -180f : 260f;
            return new Vector2(0f, fallbackY + (stackIdx % 4) * 55f);
        }

        private static Texture2D LoadGadgetIcon(string gadgetId)
        {
            if (string.IsNullOrEmpty(gadgetId)) return null;
            if (IconCache.TryGetValue(gadgetId, out Texture2D cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("GadgetIcons/" + gadgetId);
            IconCache[gadgetId] = tex;
            return tex;
        }

        private static string TrimShortName(string zh)
        {
            if (string.IsNullOrEmpty(zh)) return "";
            int idx = zh.IndexOf('(');
            if (idx > 0) zh = zh.Substring(0, idx);
            return zh.Length > 5 ? zh.Substring(0, 5) : zh;
        }
    }
}
