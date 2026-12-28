using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Helper component attached to Cadre_Store's UpPanel/Preview/Scroll hit area
    /// so horizontal finger/mouse drags rotate the 3D hero 360° smoothly.
    /// </summary>
    public class WardrobeDragRotator : MonoBehaviour, IDragHandler
    {
        public Action<float> OnHorizontalDrag;

        public void OnDrag(PointerEventData eventData)
        {
            OnHorizontalDrag?.Invoke(eventData.delta.x);
        }
    }

    /// <summary>
    /// Exact 1:1 original skin wardrobe & clothing customization controller driving reconstructed:
    /// - Store Background.prefab (ScreenSpaceCamera behind 3D hero, rarity-reactive Universal BG + scrolling pattern + UnderLight)
    /// - Cadre_Store.prefab (exact dynamic 5-tab vs 6-tab TabBar matching original game!)
    /// - StoreItemUI.prefab (3-column grids):
    ///     Tab 0 (角色): 8 distinct circular character portraits (*_ico)
    ///     Tab 1 (服装): per-character color-swatch balls (* base / * Alt) for Kaori/Rudy/Maboroshi
    ///     Tab 2 (上衣): all 35 local original T-Shirts with real-time 3D material swapping!
    ///     Tab 3 (短裤): all 12 local original Shorts with real-time 3D material swapping!
    ///     Tab 4..6 (球拍/头饰/背饰): reserved cleanly for P2 remote bundles.
    /// </summary>
    public class OriginalWardrobeUIController : MonoBehaviour
    {
        public event Action OnClosed;
        public event Action<int> OnSkinEquipped;

        public bool IsOpen { get; private set; }

        private MatchController _match;
        private OriginalBattleUIRegistry _registry;

        private GameObject _canvasRoot;
        private GameObject _storeInst;
        private GameObject _bgInst;
        private Canvas _bgCanvas;
        private readonly List<RawImage> _scrollingPatterns = new List<RawImage>();
        private GameObject _bgStore;
        private GameObject _bgBasic;
        private GameObject _bgRare;
        private GameObject _bgEpic;
        private GameObject _bgLegendary;

        private TMP_Text _coinsBadgeText;

        // RightRoot detail widgets
        private RectTransform _rightRootRt;
        private TMP_Text _charNameText;
        private TMP_Text _charDescText;
        private GameObject[] _rarityTags; // 0=Common..5=Mythical
        private GameObject _panelUnlockObj;
        private TMP_Text _panelUnlockText;
        private Image[] _panelUnlockIcons;

        private GameObject _btnBuyObj;
        private Button _btnBuy;
        private TMP_Text _btnBuyLabel;
        private TMP_Text _btnBuyCost;
        private Image _btnBuyCurrencyIcon;
        private Sprite _coinIconSprite;
        private GameObject _btnEquipObj;
        private Button _btnEquip;
        private TMP_Text _btnEquipLabel;
        private GameObject _equippedObj;
        private TMP_Text _equippedLabel;
        private GameObject _lockedObj;
        private TMP_Text _lockedLabel;

        // TabBar & pages
        private RectTransform _tabBarRt;
        private RectTransform _tabFocusRt;
        private Button[] _tabButtons;
        private RectTransform[] _tabButtonRts;
        private GameObject[] _tabPages;
        private ScrollRect[] _tabScrollRects;
        private GridLayoutGroup _variantsGrid;
        private int _activeTabIndex;

        // Active preview states
        private int _selectedSkinIndex;
        private string _selectedTopId;
        private string _selectedBottomId;
        private string _selectedRacketId;
        private string _selectedHeadId;
        private string _selectedBackId;
        private int _lastVariantFamilyBase = -1;
        // Exact 1:1 HomeScene.unity "PlayerRootPreview" transform
        private static readonly Vector3 WardrobeHeroPosition = new Vector3(0.135f, 0f, -4.357f);
        private const float WardrobeHeroDefaultYaw = -169.513f;

        private float _previewYaw = WardrobeHeroDefaultYaw;

        private enum CardKind { Character, Variant, TopCloth, BottomCloth, Racket, HeadGear, BackGear }

        private class CardView
        {
            public CardKind kind;
            public int skinIndex;
            public string itemId;
            public int coinCost;
            public ItemRarity rarity;
            public bool hasLocalTexture;
            public GameObject root;
            public GameObject selectedBg;
            public Image rarityOutline;
            public Image portraitImg;
            public GameObject previewBadge;
            public GameObject equippedBadge;
            public GameObject priceContainer;
            public TMP_Text amountText;
            public GameObject amountObj;
            public TMP_Text amountExpensiveText;
            public GameObject amountExpensiveObj;
            public GameObject lockContainer;
        }

        private readonly List<CardView> _characterCards = new List<CardView>();
        private readonly List<CardView> _variantCards = new List<CardView>();
        private readonly List<CardView> _topCards = new List<CardView>();
        private readonly List<CardView> _bottomCards = new List<CardView>();
        private readonly List<CardView> _racketCards = new List<CardView>();
        private readonly List<CardView> _headCards = new List<CardView>();
        private readonly List<CardView> _backCards = new List<CardView>();
        private readonly List<GameObject> _hiddenFloorIndicators = new List<GameObject>();

        private static readonly string[] TabChineseTitles =
        {
            "角色",
            "服装",
            "上衣",
            "短裤",
            "球拍 · 战力拍线",
            "头饰 · 秘饮加成",
            "背饰 · 迅捷战靴"
        };

        private static readonly string[] RarityChineseNames =
        {
            "普通", "稀有", "超稀有", "史诗", "传说", "神话"
        };

        private static readonly string[] SkinDescriptions =
        {
            "热血阳光的新锐选手，全能均衡，陪伴你踏上球王之路。",
            "步法轻盈的学院派高手，网前反应迅速，节奏把控极佳。",
            "力量十足的街头强攻手，擅长后场重杀压制对手。",
            "经验老到的全能老将，攻防转换沉稳，失误率极低。",
            "务实而精准的疾速少女，击败首领关即可免费解锁！",
            "樱花道场出身的技巧大师，挥拍如剑，吊球极为刁钻。",
            "暗月流派传承服装，专属紫黑战袍，气场全开！",
            "铜墙铁壁般的防守战神，体力充沛，耐力战无人能敌。",
            "雷霆觉醒专属服装，爆发力与压迫感拉满的球场霸主！",
            "行踪诡谲的暗影宗师，高阶首领级传奇外观！",
            "终极暗影魔王服装，球场之巅的至高荣耀象征！",
            "热爱极限挑战的少年健将，可自由混搭全部上衣与短裤！",
            "伯纳黛特最爱的莫过于她的孙辈们，除了在羽毛球比赛中打败他们之外！",
            "伯纳黛特·典藏版礼服，慈祥又犀利的球场传说！",
            "优雅绅士热尔曼，每一拍都精准如法式剑术。",
            "热尔曼·典藏燕尾战袍，贵族气场拉满！",
            "头戴王冠的罗宾王，球场上的绝对王者风范！",
            "罗宾王·典藏黄金圣装，尽显尊贵荣耀！",
            "随性不羁的街头潮人马文，节奏多变令人捉摸不透。",
            "马文·典藏潮牌配色，霓虹街头最耀眼的存在！",
            "充满艺术气息的球场大师马蒂佐，挥拍充满表现力。",
            "马蒂佐·典藏大师配色，独特审美惊艳全场！",
            "冷静沉着的眼镜学霸敏浩，靠精准计算统治每一分。",
            "敏浩·典藏学院套装，干练清爽的冠军风采！",
            "动感十足的潮酷少女娜雅，灵动敏捷横扫球场！",
            "娜雅·典藏幻彩战衣，街头最吸睛的焦点！",
            "西装革履的社畜42号，下班后的球场才是真正的主场！",
            "社畜42号·典藏精英西装，效率拉满的隐藏高手！",
            "武韵飘逸的功夫宗师珊蒂，轻功步法如行云流水！",
            "珊蒂·典藏宗师战袍，刚柔并济的无双气势！",
            "特工代号斯普林特，高科技装备加持的精准杀手！",
            "斯普林特·典藏暗夜特工装，极速出击一击制胜！",
            "高雅强势的冠军名媛卡琳，攻防兼备气场十足！",
            "卡琳·典藏星耀礼服，闪耀全场的顶级造型！"
        };

        private static readonly Color[] RarityColors =
        {
            new Color(0.65f, 0.72f, 0.82f, 1f), // Common
            new Color(0.24f, 0.82f, 0.44f, 1f), // Rare (Green)
            new Color(0.24f, 0.66f, 0.98f, 1f), // SuperRare
            new Color(0.74f, 0.36f, 0.96f, 1f), // Epic (Purple)
            new Color(1.00f, 0.76f, 0.16f, 1f), // Legendary (Gold)
            new Color(0.98f, 0.28f, 0.36f, 1f), // Mythical (Crimson)
        };

        public bool Initialize(MatchController match)
        {
            _match = match;
            _registry = OriginalBattleUIRegistry.Load();
            if (_registry == null || _registry.cadreStorePrefab == null || _registry.storeItemUIPrefab == null)
                return false;

            BattleHUDController.EnsureDynamicChineseFallback(_registry);
            BuildStoreBackground();
            BuildFromOriginalPrefabs();
            SaveManager.OnSaveChanged += RefreshAll;
            _canvasRoot.SetActive(false);
            if (_bgInst != null) _bgInst.SetActive(false);
            return true;
        }

        private void OnDestroy()
        {
            SaveManager.OnSaveChanged -= RefreshAll;
            if (_canvasRoot != null) Destroy(_canvasRoot);
            if (_bgInst != null) Destroy(_bgInst);
        }

        private void Update()
        {
            if (!IsOpen) return;

            for (int i = 0; i < _scrollingPatterns.Count; i++)
            {
                RawImage raw = _scrollingPatterns[i];
                if (raw != null && raw.gameObject.activeInHierarchy)
                {
                    Rect uv = raw.uvRect;
                    uv.x = (uv.x + Time.unscaledDeltaTime * 0.04f) % 1f;
                    uv.y = (uv.y + Time.unscaledDeltaTime * 0.04f) % 1f;
                    raw.uvRect = uv;
                }
            }
        }

        public void Open()
        {
            if (_canvasRoot == null || _match == null) return;
            IsOpen = true;
            _selectedSkinIndex = Mathf.Clamp(SaveManager.Data.equippedSkinIndex, 0, CharacterSkinCatalog.LocalSkins.Length - 1);
            _selectedTopId = string.IsNullOrEmpty(SaveManager.Data.equippedTopId) ? "top_official_blue" : SaveManager.Data.equippedTopId;
            _selectedBottomId = string.IsNullOrEmpty(SaveManager.Data.equippedBottomId) ? "short_blue" : SaveManager.Data.equippedBottomId;
            _selectedRacketId = string.IsNullOrEmpty(SaveManager.Data.equippedRacketId) ? "racket_classic" : SaveManager.Data.equippedRacketId;
            _selectedHeadId = SaveManager.Data.equippedHeadId ?? "";
            _selectedBackId = SaveManager.Data.equippedBackId ?? "";
            _previewYaw = WardrobeHeroDefaultYaw;

            SetActiveArenaVisible(false);

            if (_bgInst != null)
            {
                if (_bgCanvas != null) _bgCanvas.worldCamera = Camera.main;
                _bgInst.SetActive(true);
            }

            HideCourtFloorIndicatorsForWardrobe();

            if (_match.playerOne != null)
            {
                _match.playerOne.SetRacketTrailEnabled(false);
                ApplyWardrobeHeroTransform(_previewYaw);
                ApplyPreviewClothing();
                ApplyPreviewGear();
            }
            if (_match.playerTwo != null)
            {
                _match.playerTwo.gameObject.SetActive(false);
            }
            _match.shuttlecock?.gameObject.SetActive(false);

            _canvasRoot.SetActive(true);
            SelectSkinForPreview(_selectedSkinIndex, false);
            SelectTab(0);
            _match.cameraController?.SetWardrobeShowcaseView();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
            if (_bgInst != null) _bgInst.SetActive(false);

            SetActiveArenaVisible(true);
            RestoreCourtFloorIndicatorsAfterWardrobe();

            if (_match != null)
            {
                _match.ApplySavedPlayerProfile();

                if (_match.playerOne != null)
                {
                    _match.playerOne.transform.localScale = Vector3.one;
                    _match.playerOne.SetRacketTrailEnabled(false);
                    _match.playerOne.SetHomeShowcasePose(new Vector3(0f, 0f, -3.55f), 180f);
                }
                if (_match.playerTwo != null)
                {
                    _match.playerTwo.gameObject.SetActive(true);
                    _match.playerTwo.SetHomeShowcasePose(new Vector3(0f, 0f, 4.2f), 180f);
                }
                if (_match.shuttlecock != null)
                {
                    _match.shuttlecock.gameObject.SetActive(false);
                    if (_match.shuttlecock.shadowTransform != null)
                        _match.shuttlecock.shadowTransform.gameObject.SetActive(false);
                }
                _match.cameraController?.SetHomeShowcaseView();
            }

            OnClosed?.Invoke();
        }

        private void ApplyPreviewClothing()
        {
            if (_match == null || _match.playerOne == null || _registry == null) return;
            Material topMat = _registry.FindTopMaterial(_selectedTopId);
            Material botMat = _registry.FindBottomMaterial(_selectedBottomId);
            _match.playerOne.ApplyClothingMaterials(topMat, botMat);
        }

        private void ApplyPreviewGear()
        {
            if (_match == null || _match.playerOne == null || _registry == null) return;
            GameObject racketPrefab = _match.defaultRacketPrefab;
            if (_registry.TryFindRacket(_selectedRacketId, out GearEquipmentEntry rEntry) && rEntry.prefab != null)
                racketPrefab = rEntry.prefab;
            GameObject headPrefab = _registry.TryFindHead(_selectedHeadId, out GearEquipmentEntry hEntry) ? hEntry.prefab : null;
            GameObject backPrefab = _registry.TryFindBack(_selectedBackId, out GearEquipmentEntry bEntry) ? bEntry.prefab : null;
            _match.playerOne.ApplyEquippedGear(racketPrefab, headPrefab, backPrefab);
            _match.playerOne.SetRacketTrailEnabled(false);
        }

        private void SetActiveArenaVisible(bool visible)
        {
            if (_match == null || _match.arenas == null) return;
            for (int i = 0; i < _match.arenas.Length; i++)
            {
                if (_match.arenas[i] != null)
                    _match.arenas[i].SetActive(visible && i == _match.CurrentArenaIndex);
            }
        }

        private void ApplyWardrobeHeroTransform(float yawDeg)
        {
            if (_match == null || _match.playerOne == null) return;
            _match.playerOne.transform.localScale = Vector3.one;
            _match.playerOne.SetHomeShowcasePose(WardrobeHeroPosition, yawDeg);
            HidePlayerFloorRings(_match.playerOne.transform);
        }

        private void HidePlayerFloorRings(Transform root)
        {
            if (root == null) return;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform ch = root.GetChild(i);
                string n = ch.name;
                if (n.Equals("TargetZone", StringComparison.OrdinalIgnoreCase) ||
                    n.Equals("Shadow", StringComparison.OrdinalIgnoreCase))
                {
                    if (ch.gameObject.activeSelf)
                    {
                        ch.gameObject.SetActive(false);
                        if (!_hiddenFloorIndicators.Contains(ch.gameObject))
                            _hiddenFloorIndicators.Add(ch.gameObject);
                    }
                }
                else
                {
                    HidePlayerFloorRings(ch);
                }
            }
        }

        private void HideCourtFloorIndicatorsForWardrobe()
        {
            _hiddenFloorIndicators.Clear();
            string[] floorNames = { "TargetShuttercock", "ShadowShuttleCock", "TapToMoveIndicator", "CurrentServiceZone", "InOutIndicator" };
            for (int i = 0; i < floorNames.Length; i++)
            {
                GameObject go = GameObject.Find(floorNames[i]);
                if (go != null && go.activeSelf)
                {
                    go.SetActive(false);
                    _hiddenFloorIndicators.Add(go);
                }
            }
            if (_match != null && _match.currentServiceZoneVisual != null && _match.currentServiceZoneVisual.gameObject.activeSelf)
            {
                GameObject go = _match.currentServiceZoneVisual.gameObject;
                go.SetActive(false);
                if (!_hiddenFloorIndicators.Contains(go)) _hiddenFloorIndicators.Add(go);
            }
            if (_match != null && _match.shuttlecock != null)
            {
                GameObject[] shuttleIndicators =
                {
                    _match.shuttlecock.shadowTransform != null ? _match.shuttlecock.shadowTransform.gameObject : null,
                    _match.shuttlecock.targetIndicator != null ? _match.shuttlecock.targetIndicator.gameObject : null,
                    _match.shuttlecock.hitCircleObject,
                    _match.shuttlecock.inOutIndicatorTransform != null ? _match.shuttlecock.inOutIndicatorTransform.gameObject : null,
                };
                for (int i = 0; i < shuttleIndicators.Length; i++)
                {
                    GameObject go = shuttleIndicators[i];
                    if (go != null && go.activeSelf)
                    {
                        go.SetActive(false);
                        if (!_hiddenFloorIndicators.Contains(go)) _hiddenFloorIndicators.Add(go);
                    }
                }
            }
        }

        private void RestoreCourtFloorIndicatorsAfterWardrobe()
        {
            for (int i = 0; i < _hiddenFloorIndicators.Count; i++)
            {
                if (_hiddenFloorIndicators[i] != null)
                    _hiddenFloorIndicators[i].SetActive(true);
            }
            _hiddenFloorIndicators.Clear();
        }

        // ==================== Background Construction ====================

        private void BuildStoreBackground()
        {
            if (_registry.storeBackgroundPrefab == null) return;
            _bgInst = Instantiate(_registry.storeBackgroundPrefab);
            _bgInst.name = "Orig_StoreBackground";

            _bgCanvas = _bgInst.GetComponent<Canvas>();
            if (_bgCanvas != null)
            {
                _bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                _bgCanvas.worldCamera = Camera.main;
                _bgCanvas.planeDistance = 100f;
                _bgCanvas.sortingOrder = 0;
            }

            Graphic[] gs = _bgInst.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < gs.Length; i++) gs[i].raycastTarget = false;

            RawImage[] raws = _bgInst.GetComponentsInChildren<RawImage>(true);
            for (int i = 0; i < raws.Length; i++)
            {
                if (raws[i].name.Contains("PatternScrolling"))
                    _scrollingPatterns.Add(raws[i]);
            }

            Transform ubg = _bgInst.transform.Find("Universal BG");
            if (ubg != null)
            {
                _bgStore = FindChildObj(ubg, "BG Store");
                _bgBasic = FindChildObj(ubg, "BG Basic");
                _bgRare = FindChildObj(ubg, "BG Rare");
                _bgEpic = FindChildObj(ubg, "BG Epic");
                _bgLegendary = FindChildObj(ubg, "BG Legendary");

                for (int i = 0; i < ubg.childCount; i++)
                    ubg.GetChild(i).gameObject.SetActive(false);
                if (_bgStore != null) _bgStore.SetActive(true);
            }

            // Hide dark floor ring UnderLight cleanly per user request
            SetActiveIfFound(_bgInst.transform, "UnderLight", false);
        }

        private void UpdateRarityBackground(ItemRarity rarity)
        {
            // Exact original Cadre_Store behavior: Store Background always stays on deep-blue BG Store
            // (BG Rare/Epic/Legendary in Universal BG are only for Box Reveal screens, never for clothing switches!)
            if (_bgInst == null) return;
            if (_bgStore != null && !_bgStore.activeSelf) _bgStore.SetActive(true);
            if (_bgBasic != null && _bgBasic.activeSelf) _bgBasic.SetActive(false);
            if (_bgRare != null && _bgRare.activeSelf) _bgRare.SetActive(false);
            if (_bgEpic != null && _bgEpic.activeSelf) _bgEpic.SetActive(false);
            if (_bgLegendary != null && _bgLegendary.activeSelf) _bgLegendary.SetActive(false);
        }

        // ==================== Cadre_Store Construction ====================

        private void BuildFromOriginalPrefabs()
        {
            _canvasRoot = new GameObject("OriginalWardrobeCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = _canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8;

            CanvasScaler scaler = _canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170f, 1421f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _storeInst = Instantiate(_registry.cadreStorePrefab, _canvasRoot.transform, false);
            _storeInst.name = "Orig_Cadre_Store";
            RectTransform srt = _storeInst.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
                srt.localScale = Vector3.one;
            }

            BindUpPanel();
            BindDownPanel();
            BuildTopCoinPill();

            BattleHUDController.EnsureTMPChineseFallbackOnTree(_canvasRoot);
        }

        private void BuildTopCoinPill()
        {
            GameObject pill = new GameObject("WardrobeCoinsPill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(_canvasRoot.transform, false);
            RectTransform prt = pill.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(24f, -20f);
            prt.sizeDelta = new Vector2(240f, 58f);
            Image bg = pill.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.12f, 0.24f, 0.88f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("CoinsTMP", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(pill.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 0f);
            trt.offsetMax = new Vector2(-10f, 0f);
            _coinsBadgeText = txtObj.GetComponent<TextMeshProUGUI>();
            _coinsBadgeText.fontSize = 30f;
            _coinsBadgeText.alignment = TextAlignmentOptions.Center;
            _coinsBadgeText.color = new Color(1f, 0.86f, 0.24f, 1f);
            _coinsBadgeText.raycastTarget = false;
            TMP_FontAsset cn = BattleHUDController.EnsureDynamicChineseFallback(_registry);
            if (cn != null) _coinsBadgeText.font = cn;
        }

        private void BindUpPanel()
        {
            Transform up = _storeInst.transform.Find("Root/Panels/UpPanel");
            if (up == null) return;

            Transform scrollArea = up.Find("Preview/Scroll");
            if (scrollArea != null)
            {
                Image hitImg = scrollArea.GetComponent<Image>();
                if (hitImg == null)
                {
                    hitImg = scrollArea.gameObject.AddComponent<Image>();
                    hitImg.color = new Color(0f, 0f, 0f, 0f);
                }
                hitImg.raycastTarget = true;

                WardrobeDragRotator rotator = scrollArea.gameObject.AddComponent<WardrobeDragRotator>();
                rotator.OnHorizontalDrag = deltaX =>
                {
                    _previewYaw -= deltaX * 0.55f;
                    if (_match != null && _match.playerOne != null)
                    {
                        _match.playerOne.transform.rotation = Quaternion.Euler(0f, _previewYaw, 0f);
                    }
                };
            }

            SetActiveIfFound(up, "Preview/Spinner", false);
            SetActiveIfFound(up, "Preview/RVRoot", false);

            Transform right = up.Find("RightRoot");
            if (right == null) return;
            _rightRootRt = right.GetComponent<RectTransform>();

            _charNameText = FindTMP(right, "PanelTitle/Name/Name");
            _charDescText = FindTMP(right, "PanelTitle/Description/Text");
            if (_charDescText != null)
            {
                // Stretch Description/Text cleanly across the 400x180 Description panel so multi-line Chinese never clips
                RectTransform descRt = _charDescText.rectTransform;
                descRt.anchorMin = Vector2.zero;
                descRt.anchorMax = Vector2.one;
                descRt.pivot = new Vector2(0.5f, 0.5f);
                descRt.offsetMin = new Vector2(18f, 14f);
                descRt.offsetMax = new Vector2(-26f, -14f);
                _charDescText.alignment = TextAlignmentOptions.MidlineRight;
                _charDescText.enableWordWrapping = true;
                _charDescText.enableAutoSizing = true;
                _charDescText.fontSizeMin = 16f;
                _charDescText.fontSizeMax = 24f;
                _charDescText.lineSpacing = 6f;
                _charDescText.overflowMode = TextOverflowModes.Truncate;
            }

            string[] rarityPaths = { "Common", "Rare", "Super Rare", "Epic", "Legendary", "Mythical" };
            _rarityTags = new GameObject[rarityPaths.Length];
            Transform rarityRoot = right.Find("PanelTitle/Name/RarityType/Tag Rarity");
            if (rarityRoot != null)
            {
                for (int i = 0; i < rarityPaths.Length; i++)
                {
                    Transform rt = rarityRoot.Find(rarityPaths[i]);
                    if (rt != null)
                    {
                        _rarityTags[i] = rt.gameObject;
                        TMP_Text tt = FindTMP(rt, "Tag text");
                        if (tt != null) tt.text = RarityChineseNames[i];
                        rt.gameObject.SetActive(false);
                    }
                }
            }

            Transform unlockTf = right.Find("PanelUnlock");
            if (unlockTf != null)
            {
                _panelUnlockObj = unlockTf.gameObject;
                _panelUnlockText = FindTMP(unlockTf, "Text");
                if (_panelUnlockText != null) _panelUnlockText.text = "你将解锁";
                Transform unlockItemsTf = unlockTf.Find("UnlockItems");
                if (unlockItemsTf != null)
                {
                    unlockItemsTf.gameObject.SetActive(true);
                    var iconsList = new List<Image>();
                    for (int i = 0; i < unlockItemsTf.childCount; i++)
                    {
                        Image img = unlockItemsTf.GetChild(i).GetComponent<Image>();
                        if (img != null)
                        {
                            img.preserveAspect = true;
                            img.gameObject.SetActive(false);
                            iconsList.Add(img);
                        }
                    }
                    _panelUnlockIcons = iconsList.ToArray();
                }
            }

            Transform btns = right.Find("Buttons zone");
            if (btns != null)
            {
                SetActiveIfFound(btns, "Button Buy IAP", false);
                for (int i = 0; i < btns.childCount; i++)
                {
                    Transform ch = btns.GetChild(i);
                    if (ch.name.Contains("Season")) ch.gameObject.SetActive(false);
                }

                Transform buyTf = btns.Find("Button Buy");
                if (buyTf != null)
                {
                    _btnBuyObj = buyTf.gameObject;
                    _btnBuy = buyTf.GetComponent<Button>();
                    _btnBuyLabel = FindTMP(buyTf, "Text");
                    _btnBuyCost = FindTMP(buyTf, "Cost");
                    Transform curImgTf = buyTf.Find("Cost/Image");
                    if (curImgTf != null) _btnBuyCurrencyIcon = curImgTf.GetComponent<Image>();
                    if (_btnBuy != null)
                    {
                        _btnBuy.onClick.RemoveAllListeners();
                        _btnBuy.onClick.AddListener(OnPrimaryActionClicked);
                    }
                }

                Transform equipTf = btns.Find("Button Equip");
                if (equipTf != null)
                {
                    _btnEquipObj = equipTf.gameObject;
                    _btnEquip = equipTf.GetComponent<Button>();
                    _btnEquipLabel = FindTMP(equipTf, "text equip");
                    SetActiveIfFound(equipTf, "Text", false);
                    if (_btnEquipLabel != null) _btnEquipLabel.text = "穿戴";
                    if (_btnEquip != null)
                    {
                        _btnEquip.onClick.RemoveAllListeners();
                        _btnEquip.onClick.AddListener(OnPrimaryActionClicked);
                    }
                }

                Transform eqdTf = btns.Find("Equipped");
                if (eqdTf != null)
                {
                    _equippedObj = eqdTf.gameObject;
                    _equippedLabel = FindTMP(eqdTf, "text equip");
                    SetActiveIfFound(eqdTf, "Text", false);
                    if (_equippedLabel != null) _equippedLabel.text = "已穿戴";
                }

                Transform lockTf = btns.Find("Locked");
                if (lockTf != null)
                {
                    _lockedObj = lockTf.gameObject;
                    _lockedLabel = FindTMP(lockTf, "text equip");
                    SetActiveIfFound(lockTf, "Text", false);
                    if (_lockedLabel != null) _lockedLabel.text = "未解锁";
                }
            }
        }

        private void BindDownPanel()
        {
            Transform downRoot = _storeInst.transform.Find("Root/Panels/DownPanel/Root");
            if (downRoot == null) return;

            ScrollRect outerSr = downRoot.GetComponent<ScrollRect>();
            if (outerSr != null) outerSr.enabled = false;

            Transform quitTf = downRoot.Find("Button_quit");
            if (quitTf != null)
            {
                Button quitBtn = quitTf.GetComponent<Button>();
                if (quitBtn != null)
                {
                    quitBtn.onClick.RemoveAllListeners();
                    quitBtn.onClick.AddListener(Close);
                }
            }

            Transform sectionsRoot = downRoot.Find("MainContent/Content/StoreTabView/Sections/Root");
            if (sectionsRoot == null) return;

            ScrollRect tabMenuSr = sectionsRoot.GetComponent<ScrollRect>();
            if (tabMenuSr != null) tabMenuSr.enabled = false;

            Transform focusTf = sectionsRoot.Find("Menu/TabFocus");
            if (focusTf != null) _tabFocusRt = focusTf.GetComponent<RectTransform>();

            string[] tabBtnNames = { "Tab chara", "Tab variants", "Tab top", "Tab bottom", "Tab racket", "Tab item head", "Tab item back" };
            string[] tabPageNames = { "TabCharacters", "TabVariants", "TabTopClothes", "TabBottomClothes", "TabRackets", "TabHeadAccessories", "TabBackAccessories" };

            Transform tabBar = sectionsRoot.Find("Menu/TabBar");
            if (tabBar != null) _tabBarRt = tabBar.GetComponent<RectTransform>();
            Transform contentRoot = sectionsRoot.Find("Content");

            _tabButtons = new Button[tabBtnNames.Length];
            _tabButtonRts = new RectTransform[tabBtnNames.Length];
            _tabPages = new GameObject[tabPageNames.Length];
            _tabScrollRects = new ScrollRect[tabPageNames.Length];

            for (int i = 0; i < tabBtnNames.Length; i++)
            {
                int capturedIdx = i;
                if (tabBar != null)
                {
                    Transform tb = tabBar.Find(tabBtnNames[i]);
                    if (tb != null)
                    {
                        _tabButtons[i] = tb.GetComponent<Button>();
                        _tabButtonRts[i] = tb.GetComponent<RectTransform>();
                        // All 7 tabs unlocked (including Step 3 3D Rackets / Head / Back!)
                        SetActiveIfFound(tb, "LockedContainer", false);
                        if (_tabButtons[i] != null)
                        {
                            _tabButtons[i].onClick.RemoveAllListeners();
                            _tabButtons[i].onClick.AddListener(() => SelectTab(capturedIdx));
                        }
                    }
                }

                if (contentRoot != null)
                {
                    Transform tp = contentRoot.Find(tabPageNames[i]);
                    if (tp != null)
                    {
                        _tabPages[i] = tp.gameObject;
                        _tabScrollRects[i] = tp.GetComponentInChildren<ScrollRect>(true);
                        TMP_Text headerTitle = tp.GetComponentInChildren<TMP_Text>(true);
                        if (headerTitle != null) headerTitle.text = TabChineseTitles[i];
                    }
                }
            }

            // Tab 0: 8 distinct Characters
            GridLayoutGroup charGrid = _tabPages[0] != null ? _tabPages[0].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (charGrid != null)
            {
                ConfigureStoreGrid(charGrid);
                PopulateCharacterCards(charGrid);
            }

            // Tab 1: Dynamic per-character color variants
            _variantsGrid = _tabPages[1] != null ? _tabPages[1].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (_variantsGrid != null) ConfigureStoreGrid(_variantsGrid);

            // Tab 2: All 35 local original T-Shirts!
            GridLayoutGroup topGrid = _tabPages[2] != null ? _tabPages[2].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (topGrid != null)
            {
                ConfigureStoreGrid(topGrid);
                PopulateClothingCards(topGrid, _registry.topClothes, CardKind.TopCloth, _topCards);
            }

            // Tab 3: All 12 local original Shorts!
            GridLayoutGroup botGrid = _tabPages[3] != null ? _tabPages[3].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (botGrid != null)
            {
                ConfigureStoreGrid(botGrid);
                PopulateClothingCards(botGrid, _registry.bottomClothes, CardKind.BottomCloth, _bottomCards);
            }

            // Tab 4: 11 3D Rackets (linked 1:1 to 11 Strings Buffs)
            GridLayoutGroup racketGrid = _tabPages[4] != null ? _tabPages[4].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (racketGrid != null)
            {
                ConfigureStoreGrid(racketGrid);
                PopulateGearCards(racketGrid, _registry.rackets, CardKind.Racket, _racketCards, false);
            }

            // Tab 5: 11 3D Head Accessories (linked 1:1 to 11 Drinks Buffs) + None unequip card
            GridLayoutGroup headGrid = _tabPages[5] != null ? _tabPages[5].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (headGrid != null)
            {
                ConfigureStoreGrid(headGrid);
                PopulateGearCards(headGrid, _registry.headAccessories, CardKind.HeadGear, _headCards, true);
            }

            // Tab 6: 12 3D Back Accessories (linked 1:1 to 12 Shoes Buffs) + None unequip card
            GridLayoutGroup backGrid = _tabPages[6] != null ? _tabPages[6].GetComponentInChildren<GridLayoutGroup>(true) : null;
            if (backGrid != null)
            {
                ConfigureStoreGrid(backGrid);
                PopulateGearCards(backGrid, _registry.backAccessories, CardKind.BackGear, _backCards, true);
            }
        }

        private static void ConfigureStoreGrid(GridLayoutGroup grid)
        {
            // Exact 1:1 original Cadre_Store.prefab grid dimensions (matching StoreItemUI native 190x220 size!)
            // At 190x220, Item Zone (142x170) sits cleanly above PriceContainer (y=-75) with zero icon/price overlap
            // and 3 centered columns fit comfortably inside the scroll panel without clipping the scrollbar.
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(190f, 220f);
            grid.spacing = new Vector2(20f, 20f);
            grid.padding = new RectOffset(0, 0, 20, 100);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        private void PopulateCharacterCards(GridLayoutGroup grid)
        {
            for (int i = grid.transform.childCount - 1; i >= 0; i--)
                Destroy(grid.transform.GetChild(i).gameObject);
            _characterCards.Clear();

            var skins = CharacterSkinCatalog.LocalSkins;
            // Show ALL 20 distinct original characters (including Marvin & Kareen for full testing preview),
            // sorted strictly from Low Rarity -> High Rarity (Common -> Rare -> Epic -> Legendary -> Mythical)!
            var orderedIndices = new List<int>();
            for (int baseIdx = 0; baseIdx < skins.Length; baseIdx++)
            {
                CharacterSkinCatalog.SkinMeta meta = skins[baseIdx];
                if (meta.isAltVariant) continue;
                orderedIndices.Add(baseIdx);
            }
            orderedIndices.Sort((a, b) =>
            {
                int cmp = ((int)skins[a].rarity).CompareTo((int)skins[b].rarity);
                if (cmp != 0) return cmp;
                return skins[a].storeOrder.CompareTo(skins[b].storeOrder);
            });

            for (int k = 0; k < orderedIndices.Count; k++)
            {
                int baseIdx = orderedIndices[k];
                CharacterSkinCatalog.SkinMeta meta = skins[baseIdx];

                GameObject cardObj = Instantiate(_registry.storeItemUIPrefab, grid.transform, false);
                cardObj.name = $"CharCard_{baseIdx}_{meta.id}";
                Sprite portrait = (_registry.characterSkinIcons != null && baseIdx < _registry.characterSkinIcons.Length)
                    ? _registry.characterSkinIcons[baseIdx]
                    : null;
                CardView cv = BindCardView(cardObj, CardKind.Character, baseIdx, meta.id, SaveManager.GetSkinUnlockCost(baseIdx), meta.rarity, true, portrait);
                _characterCards.Add(cv);
            }
        }

        private void PopulateClothingCards(GridLayoutGroup grid, ClothingCosmeticEntry[] entries, CardKind kind, List<CardView> targetList)
        {
            for (int i = grid.transform.childCount - 1; i >= 0; i--)
                Destroy(grid.transform.GetChild(i).gameObject);
            targetList.Clear();

            if (entries == null) return;
            var sorted = new List<ClothingCosmeticEntry>(entries);
            sorted.Sort((a, b) =>
            {
                int f = b.freeDefault.CompareTo(a.freeDefault);
                if (f != 0) return f;
                int r = ((int)a.rarity).CompareTo((int)b.rarity);
                if (r != 0) return r;
                return a.coinCost.CompareTo(b.coinCost);
            });
            for (int i = 0; i < sorted.Count; i++)
            {
                ClothingCosmeticEntry entry = sorted[i];
                GameObject cardObj = Instantiate(_registry.storeItemUIPrefab, grid.transform, false);
                cardObj.name = $"{kind}_{entry.id}";
                CardView cv = BindCardView(cardObj, kind, -1, entry.id, entry.coinCost, entry.rarity, entry.hasLocalTexture, entry.icon);
                targetList.Add(cv);
            }
        }

        private void PopulateGearCards(GridLayoutGroup grid, GearEquipmentEntry[] entries, CardKind kind, List<CardView> targetList, bool includeNoneCard)
        {
            for (int i = grid.transform.childCount - 1; i >= 0; i--)
                Destroy(grid.transform.GetChild(i).gameObject);
            targetList.Clear();

            if (includeNoneCard)
            {
                GameObject noneObj = Instantiate(_registry.storeItemUIPrefab, grid.transform, false);
                noneObj.name = $"{kind}_NONE";
                CardView noneCv = BindCardView(noneObj, kind, -1, "", 0, ItemRarity.Common, true, _registry.noneSlotIcon);
                targetList.Add(noneCv);
            }

            if (entries == null) return;
            var sorted = new List<GearEquipmentEntry>(entries);
            sorted.Sort((a, b) =>
            {
                int f = b.freeDefault.CompareTo(a.freeDefault);
                if (f != 0) return f;
                int r = ((int)a.rarity).CompareTo((int)b.rarity);
                if (r != 0) return r;
                return a.coinCost.CompareTo(b.coinCost);
            });
            for (int i = 0; i < sorted.Count; i++)
            {
                GearEquipmentEntry entry = sorted[i];
                GameObject cardObj = Instantiate(_registry.storeItemUIPrefab, grid.transform, false);
                cardObj.name = $"{kind}_{entry.id}";
                bool ready = entry.prefab != null;
                CardView cv = BindCardView(cardObj, kind, -1, entry.id, entry.coinCost, entry.rarity, ready, entry.icon);
                targetList.Add(cv);
            }
        }

        private void RebuildVariantsGridForFamily(int familyBaseIdx)
        {
            if (_variantsGrid == null || _lastVariantFamilyBase == familyBaseIdx) return;
            _lastVariantFamilyBase = familyBaseIdx;

            for (int i = _variantsGrid.transform.childCount - 1; i >= 0; i--)
                Destroy(_variantsGrid.transform.GetChild(i).gameObject);
            _variantCards.Clear();

            if (!HasColorVariants(familyBaseIdx)) return;

            int[] pair = { familyBaseIdx, familyBaseIdx + 1 };
            var skins = CharacterSkinCatalog.LocalSkins;
            for (int i = 0; i < pair.Length; i++)
            {
                int idx = pair[i];
                if (idx < 0 || idx >= skins.Length) continue;
                CharacterSkinCatalog.SkinMeta meta = skins[idx];

                GameObject cardObj = Instantiate(_registry.storeItemUIPrefab, _variantsGrid.transform, false);
                cardObj.name = $"VariantCard_{idx}_{meta.id}";
                Sprite swatch = (_registry.variantSwatchIcons != null && idx < _registry.variantSwatchIcons.Length)
                    ? _registry.variantSwatchIcons[idx]
                    : null;
                CardView cv = BindCardView(cardObj, CardKind.Variant, idx, meta.id, SaveManager.GetSkinUnlockCost(idx), meta.rarity, true, swatch);
                _variantCards.Add(cv);
            }
        }

        private CardView BindCardView(GameObject cardObj, CardKind kind, int skinIdx, string itemId, int cost, ItemRarity rarity, bool hasLocalTex, Sprite iconSprite)
        {
            CardView cv = new CardView
            {
                kind = kind,
                skinIndex = skinIdx,
                itemId = itemId,
                coinCost = cost,
                rarity = rarity,
                hasLocalTexture = hasLocalTex,
                root = cardObj
            };
            Transform t = cardObj.transform;

            Transform sel = t.Find("BackgroundSelected");
            cv.selectedBg = sel != null ? sel.gameObject : null;

            Transform rar = t.Find("Item Zone/Rarity Outline");
            cv.rarityOutline = rar != null ? rar.GetComponent<Image>() : null;
            if (cv.rarityOutline != null)
            {
                cv.rarityOutline.gameObject.SetActive(true);
                Sprite origRing = _registry != null ? _registry.GetRarityOutlineSprite(rarity) : null;
                if (origRing != null)
                {
                    cv.rarityOutline.sprite = origRing;
                    cv.rarityOutline.color = Color.white;
                }
                else
                {
                    cv.rarityOutline.color = RarityColors[MapRarityTagIndex(rarity)];
                }
                cv.rarityOutline.preserveAspect = true;
            }

            Transform imgTf = t.Find("Item Zone/ItemImage");
            cv.portraitImg = imgTf != null ? imgTf.GetComponent<Image>() : null;
            if (cv.portraitImg != null)
            {
                // Inset portrait inside the 21px-thick original Outline ring so AssetRipper-trimmed portraits never cover the ring!
                RectTransform imgRt = cv.portraitImg.rectTransform;
                imgRt.offsetMin = new Vector2(11f, 11f);
                imgRt.offsetMax = new Vector2(-11f, -11f);
                if (iconSprite != null)
                {
                    cv.portraitImg.sprite = iconSprite;
                    cv.portraitImg.preserveAspect = true;
                    cv.portraitImg.color = Color.white;
                }
            }

            Transform prev = t.Find("Preview");
            cv.previewBadge = prev != null ? prev.gameObject : null;

            Transform eq = t.Find("Equiped");
            cv.equippedBadge = eq != null ? eq.gameObject : null;

            // Keep ProductName OFF matching original StoreItemUI so it never overlaps PriceContainer!
            SetActiveIfFound(t, "ProductName", false);

            Transform pc = t.Find("PriceContainer");
            cv.priceContainer = pc != null ? pc.gameObject : null;
            cv.amountText = FindTMP(t, "PriceContainer/Amount");
            cv.amountObj = cv.amountText != null ? cv.amountText.gameObject : null;
            cv.amountExpensiveText = FindTMP(t, "PriceContainer/AmountExpensive");
            cv.amountExpensiveObj = cv.amountExpensiveText != null ? cv.amountExpensiveText.gameObject : null;

            // Grab the authentic gold coin sprite once from StoreItemUI and apply it to Button Buy (replacing pink diamond!)
            if (_coinIconSprite == null)
            {
                Transform coinImgTf = t.Find("PriceContainer/Amount/Image");
                if (coinImgTf != null)
                {
                    Image ci = coinImgTf.GetComponent<Image>();
                    if (ci != null && ci.sprite != null)
                    {
                        _coinIconSprite = ci.sprite;
                        if (_btnBuyCurrencyIcon != null) _btnBuyCurrencyIcon.sprite = _coinIconSprite;
                    }
                }
            }

            Transform lk = t.Find("LockContainer");
            cv.lockContainer = lk != null ? lk.gameObject : null;
            SetActiveIfFound(t, "UnavailableContainer", false);
            SetActiveIfFound(t, "Panel_New", false);

            Button btn = cardObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnCardClicked(cv));
            }

            BattleHUDController.EnsureTMPChineseFallbackOnTree(cardObj);
            return cv;
        }

        private void OnCardClicked(CardView cv)
        {
            switch (cv.kind)
            {
                case CardKind.Character:
                {
                    int target = cv.skinIndex;
                    if (HasColorVariants(cv.skinIndex) && SaveManager.Data.equippedSkinIndex == cv.skinIndex + 1)
                        target = cv.skinIndex + 1;
                    SelectSkinForPreview(target, true);
                    break;
                }
                case CardKind.Variant:
                    SelectSkinForPreview(cv.skinIndex, true);
                    break;
                case CardKind.TopCloth:
                    _selectedTopId = cv.itemId;
                    if (cv.hasLocalTexture) ApplyPreviewClothing();
                    RefreshAll();
                    break;
                case CardKind.BottomCloth:
                    _selectedBottomId = cv.itemId;
                    if (cv.hasLocalTexture) ApplyPreviewClothing();
                    RefreshAll();
                    break;
                case CardKind.Racket:
                    _selectedRacketId = cv.itemId;
                    if (cv.hasLocalTexture) ApplyPreviewGear();
                    RefreshAll();
                    break;
                case CardKind.HeadGear:
                    _selectedHeadId = cv.itemId;
                    if (cv.hasLocalTexture) ApplyPreviewGear();
                    RefreshAll();
                    break;
                case CardKind.BackGear:
                    _selectedBackId = cv.itemId;
                    if (cv.hasLocalTexture) ApplyPreviewGear();
                    RefreshAll();
                    break;
            }
        }

        // ==================== Dynamic 5-Tab vs 6-Tab Original Rule ====================

        private static bool HasColorVariants(int skinIndex)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            return skinIndex >= 0 && skinIndex < skins.Length && skins[skinIndex].hasVariantPair;
        }

        private static int GetFamilyBaseIndex(int skinIndex)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            if (skinIndex >= 1 && skinIndex < skins.Length && skins[skinIndex].isAltVariant)
                return skinIndex - 1;
            return skinIndex;
        }

        private void UpdateDynamicTabVisibility(int selectedSkinIndex)
        {
            if (_tabButtons == null || _tabButtons.Length < 7) return;
            bool hasVariants = HasColorVariants(selectedSkinIndex);

            if (_tabButtons[1] != null) _tabButtons[1].gameObject.SetActive(hasVariants);  // Tab variants (服装)
            if (_tabButtons[2] != null) _tabButtons[2].gameObject.SetActive(!hasVariants); // Tab top (上衣)
            if (_tabButtons[3] != null) _tabButtons[3].gameObject.SetActive(!hasVariants); // Tab bottom (短裤)

            if (_tabBarRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_tabBarRt);
            }

            if ((hasVariants && (_activeTabIndex == 2 || _activeTabIndex == 3)) ||
                (!hasVariants && _activeTabIndex == 1))
            {
                SelectTab(0);
            }
            else
            {
                AlignTabFocus();
            }
        }

        private void SelectTab(int tabIndex)
        {
            _activeTabIndex = Mathf.Clamp(tabIndex, 0, _tabPages != null ? _tabPages.Length - 1 : 0);
            if (_tabPages != null)
            {
                for (int i = 0; i < _tabPages.Length; i++)
                {
                    if (_tabPages[i] != null) _tabPages[i].SetActive(i == _activeTabIndex);
                }
            }

            AlignTabFocus();

            // Pure character showcase on Tab 0/1: strip preview accessories so only the character body is shown
            if (_activeTabIndex == 0 || _activeTabIndex == 1)
            {
                _selectedRacketId = "racket_classic";
                _selectedHeadId = "";
                _selectedBackId = "";
                ApplyPreviewGear();
            }

            // Auto-orient hero to 3/4 back view when opening Back Accessories tab so wings/bags/katanas are clearly visible!
            if (_match != null && _match.playerOne != null)
            {
                _previewYaw = _activeTabIndex == 6 ? 25f : WardrobeHeroDefaultYaw;
                _match.playerOne.transform.rotation = Quaternion.Euler(0f, _previewYaw, 0f);
            }

            if (_tabScrollRects != null && _activeTabIndex < _tabScrollRects.Length && _tabScrollRects[_activeTabIndex] != null)
            {
                Canvas.ForceUpdateCanvases();
                _tabScrollRects[_activeTabIndex].verticalNormalizedPosition = 1f;
            }

            RefreshAll();
        }

        private void AlignTabFocus()
        {
            if (_tabFocusRt != null && _tabButtonRts != null &&
                _activeTabIndex >= 0 && _activeTabIndex < _tabButtonRts.Length &&
                _tabButtonRts[_activeTabIndex] != null && _tabButtonRts[_activeTabIndex].gameObject.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
                Vector3 targetWorld = _tabButtonRts[_activeTabIndex].position;
                _tabFocusRt.position = new Vector3(targetWorld.x, _tabFocusRt.position.y, _tabFocusRt.position.z);
                Vector2 sz = _tabFocusRt.sizeDelta;
                sz.x = _tabButtonRts[_activeTabIndex].rect.width;
                _tabFocusRt.sizeDelta = sz;
            }
        }

        private void SelectSkinForPreview(int skinIndex, bool keepCurrentYaw)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            _selectedSkinIndex = Mathf.Clamp(skinIndex, 0, skins.Length - 1);

            // Pure character showcase mode: do NOT bind or auto-mount any character-linked accessories
            // (reset preview head/back to empty & default racket when browsing Tab 0/1 so pure character body is shown cleanly)
            if (_activeTabIndex == 0 || _activeTabIndex == 1)
            {
                _selectedRacketId = "racket_classic";
                _selectedHeadId = "";
                _selectedBackId = "";
            }

            if (_match != null)
            {
                if (_match.PlayerOneSkinIndex != _selectedSkinIndex)
                {
                    _match.SetPlayerSkin(PlayerType.PlayerOne, _selectedSkinIndex);
                    if (_match.playerOne != null)
                    {
                        if (!keepCurrentYaw) _previewYaw = WardrobeHeroDefaultYaw;
                        ApplyWardrobeHeroTransform(_previewYaw);
                    }
                }
                ApplyPreviewClothing();
                ApplyPreviewGear();
            }

            int familyBase = GetFamilyBaseIndex(_selectedSkinIndex);
            RebuildVariantsGridForFamily(familyBase);
            UpdateDynamicTabVisibility(_selectedSkinIndex);
            RefreshAll();
        }

        private void OnPrimaryActionClicked()
        {
            bool ok = false;
            if (_activeTabIndex == 2)
            {
                if (TryFindClothing(_registry.topClothes, _selectedTopId, out ClothingCosmeticEntry top) && top.hasLocalTexture)
                {
                    ok = SaveManager.TryBuyOrEquipTop(top.id, top.coinCost);
                    if (ok) ApplyPreviewClothing();
                }
            }
            else if (_activeTabIndex == 3)
            {
                if (TryFindClothing(_registry.bottomClothes, _selectedBottomId, out ClothingCosmeticEntry bot) && bot.hasLocalTexture)
                {
                    ok = SaveManager.TryBuyOrEquipBottom(bot.id, bot.coinCost);
                    if (ok) ApplyPreviewClothing();
                }
            }
            else if (_activeTabIndex == 4)
            {
                if (_registry.TryFindRacket(_selectedRacketId, out GearEquipmentEntry rkt) && rkt.prefab != null)
                {
                    ok = SaveManager.TryBuyOrEquipRacket(rkt.id, rkt.coinCost, rkt.linkedGadgetId);
                    if (ok)
                    {
                        ApplyPreviewGear();
                        _match?.ApplySavedPlayerProfile();
                    }
                }
            }
            else if (_activeTabIndex == 5)
            {
                if (string.IsNullOrEmpty(_selectedHeadId))
                {
                    ok = SaveManager.TryBuyOrEquipHead("", 0, "");
                }
                else if (_registry.TryFindHead(_selectedHeadId, out GearEquipmentEntry hd) && hd.prefab != null)
                {
                    ok = SaveManager.TryBuyOrEquipHead(hd.id, hd.coinCost, hd.linkedGadgetId);
                }
                if (ok)
                {
                    ApplyPreviewGear();
                    _match?.ApplySavedPlayerProfile();
                }
            }
            else if (_activeTabIndex == 6)
            {
                if (string.IsNullOrEmpty(_selectedBackId))
                {
                    ok = SaveManager.TryBuyOrEquipBack("", 0, "");
                }
                else if (_registry.TryFindBack(_selectedBackId, out GearEquipmentEntry bk) && bk.prefab != null)
                {
                    ok = SaveManager.TryBuyOrEquipBack(bk.id, bk.coinCost, bk.linkedGadgetId);
                }
                if (ok)
                {
                    ApplyPreviewGear();
                    _match?.ApplySavedPlayerProfile();
                }
            }
            else
            {
                // Pure character unlock/equip — completely decoupled from accessories
                ok = SaveManager.TryBuyOrEquipSkin(_selectedSkinIndex);
                if (ok)
                {
                    _match?.ApplySavedPlayerProfile();
                    OnSkinEquipped?.Invoke(_selectedSkinIndex);
                }
            }

            if (ok)
            {
                _match?.playerOne?.PlayMatchResultAnim(true);
                RefreshAll();
            }
        }

        private void RefreshAll()
        {
            if (!IsOpen) return;
            PlayerSaveData d = SaveManager.Data;

            if (_coinsBadgeText != null)
                _coinsBadgeText.text = $"金币  {d.coins}";

            int totalClothes = (_registry.topClothes != null ? _registry.topClothes.Length : 0)
                             + (_registry.bottomClothes != null ? _registry.bottomClothes.Length : 0);
            int ownedClothes = SaveManager.GetUnlockedClothingCount();
            int collectionBonusPct = Mathf.RoundToInt(SaveManager.GetClothingCollectionBonusPercent());

            // Refresh RightRoot based on which category tab the player is currently viewing!
            if (_activeTabIndex == 2 && TryFindClothing(_registry.topClothes, _selectedTopId, out ClothingCosmeticEntry top))
            {
                bool unlocked = d.IsTopUnlocked(top.id);
                bool equipped = d.equippedTopId == top.id;
                string desc = top.hasLocalTexture
                    ? $"个性球衣，基础角色通用。\n图鉴收集：{ownedClothes}/{totalClothes}（金币 +{collectionBonusPct}%）"
                    : "该上衣贴图位于远程资源包，导入后自动解锁。";
                RefreshRightPanel(top.chineseName, desc, top.rarity, unlocked, equipped, top.coinCost, d.coins, !top.hasLocalTexture);
            }
            else if (_activeTabIndex == 3 && TryFindClothing(_registry.bottomClothes, _selectedBottomId, out ClothingCosmeticEntry bot))
            {
                bool unlocked = d.IsBottomUnlocked(bot.id);
                bool equipped = d.equippedBottomId == bot.id;
                string desc = bot.hasLocalTexture
                    ? $"轻盈运动短裤，自由混搭。\n图鉴收集：{ownedClothes}/{totalClothes}（金币 +{collectionBonusPct}%）"
                    : "该短裤贴图位于远程资源包，导入后自动解锁。";
                RefreshRightPanel(bot.chineseName, desc, bot.rarity, unlocked, equipped, bot.coinCost, d.coins, !bot.hasLocalTexture);
            }
            else if (_activeTabIndex == 4 && _registry.TryFindRacket(_selectedRacketId, out GearEquipmentEntry rkt))
            {
                bool unlocked = d.IsRacketUnlocked(rkt.id);
                bool equipped = d.equippedRacketId == rkt.id;
                string desc = BuildGearBuffDescription("球拍拍线加成", rkt.linkedGadgetId, d.gadgetLevel);
                RefreshRightPanel(rkt.chineseName, desc, rkt.rarity, unlocked, equipped, rkt.coinCost, d.coins, rkt.prefab == null);
            }
            else if (_activeTabIndex == 5)
            {
                if (string.IsNullOrEmpty(_selectedHeadId))
                {
                    bool equipped = string.IsNullOrEmpty(d.equippedHeadId);
                    RefreshRightPanel("不佩戴头饰", "卸下当前头饰，同时清除头饰位局内秘饮加成。", ItemRarity.Common, true, equipped, 0, d.coins, false);
                }
                else if (_registry.TryFindHead(_selectedHeadId, out GearEquipmentEntry hd))
                {
                    bool unlocked = d.IsHeadUnlocked(hd.id);
                    bool equipped = d.equippedHeadId == hd.id;
                    string desc = BuildGearBuffDescription("头饰秘饮加成", hd.linkedGadgetId, d.gadgetLevel);
                    RefreshRightPanel(hd.chineseName, desc, hd.rarity, unlocked, equipped, hd.coinCost, d.coins, hd.prefab == null);
                }
            }
            else if (_activeTabIndex == 6)
            {
                if (string.IsNullOrEmpty(_selectedBackId))
                {
                    bool equipped = string.IsNullOrEmpty(d.equippedBackId);
                    RefreshRightPanel("不佩戴背饰", "卸下当前背饰，同时清除背饰位局内战靴加成。", ItemRarity.Common, true, equipped, 0, d.coins, false);
                }
                else if (_registry.TryFindBack(_selectedBackId, out GearEquipmentEntry bk))
                {
                    bool unlocked = d.IsBackUnlocked(bk.id);
                    bool equipped = d.equippedBackId == bk.id;
                    string desc = BuildGearBuffDescription("背饰战靴加成", bk.linkedGadgetId, d.gadgetLevel);
                    RefreshRightPanel(bk.chineseName, desc, bk.rarity, unlocked, equipped, bk.coinCost, d.coins, bk.prefab == null);
                }
            }
            else
            {
                var skins = CharacterSkinCatalog.LocalSkins;
                int idx = Mathf.Clamp(_selectedSkinIndex, 0, skins.Length - 1);
                CharacterSkinCatalog.SkinMeta selMeta = skins[idx];
                bool unlocked = d.IsSkinUnlocked(idx);
                bool equipped = d.equippedSkinIndex == idx;
                int cost = SaveManager.GetSkinUnlockCost(idx);
                string desc = idx < SkinDescriptions.Length ? SkinDescriptions[idx] : "";
                RefreshRightPanel(selMeta.chineseName, desc, selMeta.rarity, unlocked, equipped, cost, d.coins, false);
            }

            int selFamily = GetFamilyBaseIndex(_selectedSkinIndex);
            int eqFamily = GetFamilyBaseIndex(d.equippedSkinIndex);

            RefreshCardList(_characterCards, d, selFamily, eqFamily);
            RefreshCardList(_variantCards, d, selFamily, eqFamily);
            RefreshCardList(_topCards, d, selFamily, eqFamily);
            RefreshCardList(_bottomCards, d, selFamily, eqFamily);
            RefreshCardList(_racketCards, d, selFamily, eqFamily);
            RefreshCardList(_headCards, d, selFamily, eqFamily);
            RefreshCardList(_backCards, d, selFamily, eqFamily);
        }

        private static string BuildGearBuffDescription(string slotTitle, string linkedGadgetId, int gadgetLevel)
        {
            GadgetDefinition def = GadgetCatalog.Get(linkedGadgetId);
            if (def == null) return "专属 3D 外观装备。";
            int effLv = Mathf.Clamp(gadgetLevel <= 0 ? 5 : gadgetLevel, def.minLevel, 13);
            string body = def.detailTemplateZh;
            foreach (var kv in def.curves)
            {
                float v = def.Eval(kv.Key, effLv);
                body = body.Replace("{" + kv.Key + ":F0}", v.ToString("F0"));
                body = body.Replace("{" + kv.Key + ":F1}", v.ToString("F1"));
                body = body.Replace("{" + kv.Key + ":F2}", v.ToString("F2"));
                body = body.Replace("{" + kv.Key + "_pct:F0}", (v * 100f).ToString("F0"));
                body = body.Replace("{" + kv.Key + "_pct:F1}", (v * 100f).ToString("F1"));
            }
            return $"【{slotTitle} · {def.shortEffectZh}】\n{body}";
        }

        private void RefreshRightPanel(string itemName, string desc, ItemRarity rarity, bool isUnlocked, bool isEquipped, int cost, int playerCoins, bool awaitingRemoteBundle)
        {
            bool canAfford = playerCoins >= cost;
            UpdateRarityBackground(rarity);

            if (_charNameText != null) _charNameText.text = itemName;
            if (_charDescText != null) _charDescText.text = desc;

            if (_rarityTags != null)
            {
                int ri = MapRarityTagIndex(rarity);
                for (int i = 0; i < _rarityTags.Length; i++)
                {
                    if (_rarityTags[i] != null) _rarityTags[i].SetActive(i == ri);
                }
            }

            if (awaitingRemoteBundle)
            {
                if (_panelUnlockObj != null) _panelUnlockObj.SetActive(false);
                if (_equippedObj != null) _equippedObj.SetActive(false);
                if (_btnEquipObj != null) _btnEquipObj.SetActive(false);
                if (_btnBuyObj != null) _btnBuyObj.SetActive(false);
                if (_lockedObj != null)
                {
                    _lockedObj.SetActive(true);
                    if (_lockedLabel != null) _lockedLabel.text = "待导入资源包";
                }
                return;
            }

            // Show PanelUnlock ("你将解锁" + bonus linked accessory icons) on Character/Variant tabs for characters
            // with bundled signature accessories (e.g. Bernadette -> Red Glasses + Swirl Racket, matching original Store 1:1!)
            UpdatePanelUnlockForActiveTab();

            if (_equippedObj != null) _equippedObj.SetActive(isEquipped);
            if (_btnEquipObj != null) _btnEquipObj.SetActive(isUnlocked && !isEquipped);
            if (_btnBuyObj != null)
            {
                _btnBuyObj.SetActive(!isUnlocked);
                if (!isUnlocked)
                {
                    if (_btnBuyLabel != null) _btnBuyLabel.text = canAfford ? "购买" : "金币不足";
                    if (_btnBuyCost != null) _btnBuyCost.text = cost.ToString();
                    if (_btnBuy != null) _btnBuy.interactable = canAfford;
                    if (_btnBuyCurrencyIcon != null && _coinIconSprite != null) _btnBuyCurrencyIcon.sprite = _coinIconSprite;
                }
            }
            if (_lockedObj != null) _lockedObj.SetActive(false);

            if (_rightRootRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_rightRootRt);
            }
        }

        private void RefreshCardList(List<CardView> list, PlayerSaveData d, int selFamily, int eqFamily)
        {
            for (int i = 0; i < list.Count; i++)
            {
                CardView cv = list[i];
                bool cUnlocked, cEquipped, cSelected;

                switch (cv.kind)
                {
                    case CardKind.Character:
                        cUnlocked = HasColorVariants(cv.skinIndex)
                            ? (d.IsSkinUnlocked(cv.skinIndex) || d.IsSkinUnlocked(cv.skinIndex + 1))
                            : d.IsSkinUnlocked(cv.skinIndex);
                        cEquipped = eqFamily == cv.skinIndex;
                        cSelected = selFamily == cv.skinIndex;
                        break;
                    case CardKind.Variant:
                        cUnlocked = d.IsSkinUnlocked(cv.skinIndex);
                        cEquipped = d.equippedSkinIndex == cv.skinIndex;
                        cSelected = _selectedSkinIndex == cv.skinIndex;
                        break;
                    case CardKind.TopCloth:
                        cUnlocked = d.IsTopUnlocked(cv.itemId);
                        cEquipped = d.equippedTopId == cv.itemId;
                        cSelected = _selectedTopId == cv.itemId;
                        break;
                    case CardKind.BottomCloth:
                        cUnlocked = d.IsBottomUnlocked(cv.itemId);
                        cEquipped = d.equippedBottomId == cv.itemId;
                        cSelected = _selectedBottomId == cv.itemId;
                        break;
                    case CardKind.Racket:
                        cUnlocked = d.IsRacketUnlocked(cv.itemId);
                        cEquipped = d.equippedRacketId == cv.itemId;
                        cSelected = _selectedRacketId == cv.itemId;
                        break;
                    case CardKind.HeadGear:
                        cUnlocked = d.IsHeadUnlocked(cv.itemId);
                        cEquipped = (d.equippedHeadId ?? "") == (cv.itemId ?? "");
                        cSelected = (_selectedHeadId ?? "") == (cv.itemId ?? "");
                        break;
                    case CardKind.BackGear:
                        cUnlocked = d.IsBackUnlocked(cv.itemId);
                        cEquipped = (d.equippedBackId ?? "") == (cv.itemId ?? "");
                        cSelected = (_selectedBackId ?? "") == (cv.itemId ?? "");
                        break;
                    default:
                        cUnlocked = cEquipped = cSelected = false;
                        break;
                }

                bool cCanAfford = d.coins >= cv.coinCost;

                if (cv.selectedBg != null) cv.selectedBg.SetActive(cSelected);
                if (cv.equippedBadge != null) cv.equippedBadge.SetActive(cEquipped);
                if (cv.previewBadge != null) cv.previewBadge.SetActive(cSelected && !cEquipped && cv.hasLocalTexture);

                if (cv.priceContainer != null) cv.priceContainer.SetActive(!cUnlocked && cv.hasLocalTexture);
                if (!cUnlocked && cv.hasLocalTexture)
                {
                    if (cv.amountObj != null) cv.amountObj.SetActive(cCanAfford);
                    if (cv.amountText != null) cv.amountText.text = cv.coinCost.ToString();
                    if (cv.amountExpensiveObj != null) cv.amountExpensiveObj.SetActive(!cCanAfford);
                    if (cv.amountExpensiveText != null) cv.amountExpensiveText.text = cv.coinCost.ToString();
                }

                if (cv.lockContainer != null) cv.lockContainer.SetActive(!cv.hasLocalTexture);
                if (cv.portraitImg != null)
                    cv.portraitImg.color = (cUnlocked || cv.hasLocalTexture) ? Color.white : new Color(0.75f, 0.78f, 0.86f, 1f);
            }
        }

        private static bool TryFindClothing(ClothingCosmeticEntry[] arr, string id, out ClothingCosmeticEntry found)
        {
            if (arr != null && !string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i].id == id) { found = arr[i]; return true; }
                }
                if (arr.Length > 0) { found = arr[0]; return true; }
            }
            found = default;
            return false;
        }

        private void UpdatePanelUnlockForActiveTab()
        {
            // Keep "你将解锁" bundle panel hidden while characters are completely decoupled from accessories
            if (_panelUnlockObj != null)
            {
                _panelUnlockObj.SetActive(false);
            }
        }

        private static int MapRarityTagIndex(ItemRarity rarity)
        {
            return Mathf.Clamp((int)rarity, 0, 5);
        }

        private static GameObject FindChildObj(Transform root, string path)
        {
            if (root == null) return null;
            Transform t = root.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static TMP_Text FindTMP(Transform root, string path)
        {
            if (root == null) return null;
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private static void SetActiveIfFound(Transform root, string path, bool active)
        {
            if (root == null) return;
            Transform t = root.Find(path);
            if (t != null) t.gameObject.SetActive(active);
        }
    }
}
