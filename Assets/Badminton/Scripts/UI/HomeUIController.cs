using System;
using UnityEngine;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Route A (Douyin Mini-Game) streamlined Home overlay over the live 3D court & hero:
    /// - Clean top bar: Coins, Win Streak badge, Skin Wardrobe button
    /// - Lightweight floating 5-node Chapter Progress Strip (NO heavy black box, NO verbose rule text)
    ///   with a reward hook bubble over Node 5 (Boss skin unlock!)
    /// - Wide open center window showcasing the live 3D character on court
    /// - Bottom CTA ("开始第 X 关") + 4-Stat coin upgrade cards + first-time upgrade pulse pointer
    /// </summary>
    public class HomeUIController : MonoBehaviour
    {
        public event Action OnPlayStageClicked;
        public event Action<int> OnSkinEquipped;
        public event Action OnStatsUpgraded;

        private MatchController _match;
        private Font _font;

        private Text _coinsText, _skillsText;
        private GameObject _streakPill;
        private Text _streakText;

        private Text _chapterHeaderText;
        private Image[] _nodeBgs;
        private Text[] _nodeTexts;
        private RectTransform[] _nodeRects;
        private Image[] _connectorImgs;
        private GameObject _bossBubbleObj;
        private Text _bossBubbleText;

        private Button _playButton;
        private Image _playButtonImg;
        private Text _playButtonText;

        private GameObject _upgradeGuidePill;
        private RectTransform _upgradeGuideRt;

        private Button[] _statBtns;
        private Image[] _statCardBgs;
        private Text[] _statLvTexts;
        private Text[] _statCostTexts;
        private Image[] _statCostBgs;

        // Skin wardrobe drawer (1:1 Original Cadre_Store + fallback)
        private OriginalWardrobeUIController _originalWardrobe;
        private GameObject _skinModalRoot;
        private Image[] _wardrobeCardImgs;
        private Text[] _wardrobeSubTexts;

        private static readonly string[] StatNames = { "敏捷", "耐力", "力量", "技术" };
        private static readonly string[] StatDesc = { "移速/飞扑", "体力/回体", "杀球/后场", "吊球/精准" };
        private static readonly Color[] StatAccent =
        {
            new Color(0.16f, 0.70f, 0.92f, 1f),
            new Color(0.20f, 0.76f, 0.44f, 1f),
            new Color(0.92f, 0.36f, 0.24f, 1f),
            new Color(0.76f, 0.42f, 0.94f, 1f)
        };

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();

            GameObject wObj = new GameObject("OriginalWardrobeController");
            wObj.transform.SetParent(transform.parent, false);
            _originalWardrobe = wObj.AddComponent<OriginalWardrobeUIController>();
            if (_originalWardrobe.Initialize(_match))
            {
                _originalWardrobe.OnSkinEquipped += idx => OnSkinEquipped?.Invoke(idx);
                _originalWardrobe.OnClosed += () =>
                {
                    if (_match != null && _match.IsInHomeMenu)
                    {
                        Show();
                    }
                };
            }
            else
            {
                Destroy(wObj);
                _originalWardrobe = null;
            }

            SaveManager.OnSaveChanged += RefreshUI;
            RefreshUI();
        }

        private void OnDestroy()
        {
            SaveManager.OnSaveChanged -= RefreshUI;
        }

        private void Update()
        {
            if (_upgradeGuidePill != null && _upgradeGuidePill.activeSelf && _upgradeGuideRt != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 7f;
                _upgradeGuideRt.anchoredPosition = new Vector2(0f, 224f + bob);
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _match.audioManager?.PlayHome();
            if (_skinModalRoot != null) _skinModalRoot.SetActive(false);
            RefreshUI();
        }

        public void Hide()
        {
            if (_originalWardrobe != null && _originalWardrobe.IsOpen) _originalWardrobe.Close();
            if (_skinModalRoot != null) _skinModalRoot.SetActive(false);
            gameObject.SetActive(false);
        }

        private void AudioToggle(Transform parent, bool music)
        {
            var sound=_match.audioManager;
            if(!sound) return;
            var button=CreateButton(parent,music ? "ToggleMusic" : "ToggleSFX","",_font,25,Color.white,out var bg);
            var rect=(RectTransform)button.transform;
            rect.anchorMin=rect.anchorMax=new Vector2(0f,.5f);
            rect.anchoredPosition=new Vector2(82,music ? -275 : -350);
            rect.sizeDelta=new Vector2(114,62);
            var text=button.GetComponentInChildren<Text>();
            void RefreshToggle()
            {
                bool muted=music ? sound.MusicMuted : sound.SoundMuted;
                text.text=(music ? "音乐 " : "音效 ")+(muted ? "关" : "开");
                bg.color=muted ? new Color(.17f,.22f,.31f,.93f) : new Color(.07f,.26f,.45f,.93f);
            }
            button.onClick.AddListener(()=>
            {
                if(music) sound.SetMusicMuted(!sound.MusicMuted);
                else sound.SetSoundMuted(!sound.SoundMuted);
                sound.PlayClick();
                RefreshToggle();
            });
            RefreshToggle();
        }

        private void BuildUI()
        {
            RectTransform rt = GetComponent<RectTransform>();
            StretchFull(rt);

            // === 1. TOP RESOURCE BAR ===
            GameObject topBar = new GameObject("TopBar", typeof(RectTransform));
            topBar.transform.SetParent(transform, false);
            RectTransform topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -20f);
            topRt.sizeDelta = new Vector2(0f, 72f);

            GameObject coinPill = CreatePill(topBar.transform, "CoinPill", new Vector2(22f, 0f), new Vector2(215f, 62f), new Color(0.08f, 0.12f, 0.22f, 0.86f));
            _coinsText = CreateText(coinPill.transform, "CoinsText", "金币 120", _font, 28, new Color(1f, 0.86f, 0.24f, 1f), TextAnchor.MiddleCenter);
            StretchFull(_coinsText.GetComponent<RectTransform>());

            var skills=CreatePill(topBar.transform,"SkillPill",new Vector2(249f,0f),new Vector2(193f,62f),new Color(.04f,.18f,.35f,.94f));
            _skillsText=CreateText(skills.transform,"SkillsText","",_font,27,new Color(.53f,.9f,1f),TextAnchor.MiddleCenter);
            StretchFull(_skillsText.rectTransform);
            _skillsText.resizeTextForBestFit=true;
            _skillsText.resizeTextMaxSize=27;
            _skillsText.resizeTextMinSize=19;
            _streakPill = CreatePill(topBar.transform, "StreakPill", new Vector2(22f, -440f), new Vector2(158f, 62f), new Color(0.86f, 0.34f, 0.12f, 0.92f));
            _streakText = CreateText(_streakPill.transform, "StreakText", "连胜 ×2", _font, 25, Color.white, TextAnchor.MiddleCenter);
            StretchFull(_streakText.GetComponent<RectTransform>());

            AudioToggle(topBar.transform,true);
            AudioToggle(topBar.transform,false);

            // Top-right Skin Wardrobe entry button (uses authentic original T-Shirt icon + Chinese label)
            GameObject skinBtnObj = new GameObject("WardrobeBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            skinBtnObj.transform.SetParent(topBar.transform, false);
            RectTransform skRt = skinBtnObj.GetComponent<RectTransform>();
            skRt.anchorMin = new Vector2(1f, 0.5f);
            skRt.anchorMax = new Vector2(1f, 0.5f);
            skRt.pivot = new Vector2(1f, 0.5f);
            skRt.anchoredPosition = new Vector2(-22f, 0f);
            skRt.sizeDelta = new Vector2(168f, 64f);
            Image skBg = skinBtnObj.GetComponent<Image>();
            skBg.color = new Color(0.14f, 0.54f, 0.92f, 0.96f);
            Outline skOl = skinBtnObj.AddComponent<Outline>();
            skOl.effectColor = new Color(0.05f, 0.14f, 0.30f, 0.92f);
            skOl.effectDistance = new Vector2(2f, -2f);

            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg != null && reg.skinEntryIcon != null)
            {
                GameObject icoObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icoObj.transform.SetParent(skinBtnObj.transform, false);
                RectTransform irt = icoObj.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(14f, 0f);
                irt.sizeDelta = new Vector2(44f, 44f);
                Image iimg = icoObj.GetComponent<Image>();
                iimg.sprite = reg.skinEntryIcon;
                iimg.preserveAspect = true;
                iimg.raycastTarget = false;
            }

            Text skTxt = CreateOutlinedText(skinBtnObj.transform, "Label", "皮肤", _font, 29, Color.white, TextAnchor.MiddleCenter);
            RectTransform stRt = skTxt.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.32f, 0f);
            stRt.anchorMax = new Vector2(0.96f, 1f);
            stRt.offsetMin = Vector2.zero;
            stRt.offsetMax = Vector2.zero;

            Button skinBtn = skinBtnObj.GetComponent<Button>();
            skinBtn.targetGraphic = skBg;
            skinBtn.OnGameClick(() =>
            {
                _match.audioManager?.PlayStore();
                if (_originalWardrobe != null)
                {
                    gameObject.SetActive(false);
                    _originalWardrobe.Open();
                }
                else if (_skinModalRoot != null)
                {
                    _skinModalRoot.SetActive(true);
                    RefreshWardrobeUI();
                }
            });

            var gadget=Instantiate(skinBtnObj,topBar.transform);
            gadget.name="GadgetButton";
            ((RectTransform)gadget.transform).anchoredPosition=new Vector2(-208,0);
            gadget.GetComponent<Image>().color=new Color(.14f,.62f,.43f,1f);
            gadget.GetComponentInChildren<Text>().text="道具";
            var icon=gadget.transform.Find("Icon");
            if(icon) icon.GetComponent<Image>().sprite=BattleHUDController.LoadGadgetSprite("shoes_acrobat");
            var gadgetBtn=gadget.GetComponent<Button>();
            gadgetBtn.onClick.RemoveAllListeners();
            gadgetBtn.OnGameClick(()=>GadgetScreen.Open(_match,_font));

            // === 2. SLIM FLOATING 5-NODE CHAPTER PROGRESS STRIP (Transparent, No Heavy Box!) ===
            GameObject stripRoot = new GameObject("FloatingStageStrip", typeof(RectTransform));
            stripRoot.transform.SetParent(transform, false);
            RectTransform srRt = stripRoot.GetComponent<RectTransform>();
            srRt.anchorMin = new Vector2(0.08f, 1f);
            srRt.anchorMax = new Vector2(0.92f, 1f);
            srRt.pivot = new Vector2(0.5f, 1f);
            srRt.anchoredPosition = new Vector2(0f, -104f);
            srRt.sizeDelta = new Vector2(0f, 152f);

            // Crisp outlined header text (no bulky card background)
            _chapterHeaderText = CreateOutlinedText(stripRoot.transform, "ChapterHeader", "第 1 关 · " + StageProgressionCatalog.ArenaName(0), _font, 34, Color.white, TextAnchor.MiddleCenter);
            RectTransform chRt = _chapterHeaderText.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0f, 1f);
            chRt.anchorMax = new Vector2(1f, 1f);
            chRt.pivot = new Vector2(0.5f, 1f);
            chRt.anchoredPosition = Vector2.zero;
            chRt.sizeDelta = new Vector2(0f, 44f);

            // Nodes track container
            GameObject track = new GameObject("NodesTrack", typeof(RectTransform));
            track.transform.SetParent(stripRoot.transform, false);
            RectTransform trkRt = track.GetComponent<RectTransform>();
            trkRt.anchorMin = new Vector2(0.04f, 0f);
            trkRt.anchorMax = new Vector2(0.96f, 0f);
            trkRt.pivot = new Vector2(0.5f, 0f);
            trkRt.anchoredPosition = new Vector2(0f, 10f);
            trkRt.sizeDelta = new Vector2(0f, 92f);

            // 4 horizontal connector lines behind the 5 nodes
            _connectorImgs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float x0 = i * 0.25f;
                float x1 = (i + 1) * 0.25f;
                GameObject line = new GameObject("Conn_" + i, typeof(RectTransform), typeof(Image));
                line.transform.SetParent(track.transform, false);
                RectTransform lrt = line.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(x0, 0.5f);
                lrt.anchorMax = new Vector2(x1, 0.5f);
                lrt.offsetMin = new Vector2(28f, -4f);
                lrt.offsetMax = new Vector2(-28f, 4f);
                _connectorImgs[i] = line.GetComponent<Image>();
                _connectorImgs[i].color = new Color(0.22f, 0.28f, 0.40f, 0.85f);
                _connectorImgs[i].raycastTarget = false;
            }

            // 5 compact badge nodes along the track
            _nodeBgs = new Image[5];
            _nodeTexts = new Text[5];
            _nodeRects = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                float ax = i * 0.25f;
                GameObject node = new GameObject("StageNode_" + i, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(track.transform, false);
                RectTransform nrt = node.GetComponent<RectTransform>();
                nrt.anchorMin = new Vector2(ax, 0.5f);
                nrt.anchorMax = new Vector2(ax, 0.5f);
                nrt.pivot = new Vector2(0.5f, 0.5f);
                nrt.anchoredPosition = Vector2.zero;
                nrt.sizeDelta = i == 4 ? new Vector2(88f, 68f) : new Vector2(72f, 58f);

                _nodeRects[i] = nrt;
                _nodeBgs[i] = node.GetComponent<Image>();
                _nodeBgs[i].raycastTarget = false;

                Outline ol = node.AddComponent<Outline>();
                ol.effectColor = new Color(0f, 0f, 0f, 0.55f);
                ol.effectDistance = new Vector2(2f, -2f);

                _nodeTexts[i] = CreateText(node.transform, "Lbl", (i + 1).ToString(), _font, i == 4 ? 22 : 24, Color.white, TextAnchor.MiddleCenter);
                _nodeTexts[i].verticalOverflow = VerticalWrapMode.Overflow;
                StretchFull(_nodeTexts[i].GetComponent<RectTransform>());
            }

            // Reward hook bubble right under Node 5 (Boss skin unlock / reward hook)
            _bossBubbleObj = new GameObject("BossRewardBubble", typeof(RectTransform), typeof(Image));
            _bossBubbleObj.transform.SetParent(track.transform, false);
            RectTransform bbrt = _bossBubbleObj.GetComponent<RectTransform>();
            bbrt.anchorMin = new Vector2(1f, 0f);
            bbrt.anchorMax = new Vector2(1f, 0f);
            bbrt.pivot = new Vector2(0.88f, 1f);
            bbrt.anchoredPosition = new Vector2(10f, -2f);
            bbrt.sizeDelta = new Vector2(210f, 38f);
            Image bbImg = _bossBubbleObj.GetComponent<Image>();
            bbImg.color = new Color(0.95f, 0.64f, 0.08f, 0.96f);
            bbImg.raycastTarget = false;

            _bossBubbleText = CreateText(_bossBubbleObj.transform, "BubbleText", "击败送新角色!", _font, 21, new Color(0.14f, 0.06f, 0.02f, 1f), TextAnchor.MiddleCenter);
            _bossBubbleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _bossBubbleText.verticalOverflow = VerticalWrapMode.Overflow;
            StretchFull(_bossBubbleText.GetComponent<RectTransform>());

            // === 3. BOTTOM PLAY CTA + 4-STAT UPGRADE DECK ===
            GameObject bottomDock = new GameObject("BottomDock", typeof(RectTransform));
            bottomDock.transform.SetParent(transform, false);
            RectTransform bdRt = bottomDock.GetComponent<RectTransform>();
            bdRt.anchorMin = new Vector2(0.04f, 0f);
            bdRt.anchorMax = new Vector2(0.96f, 0f);
            bdRt.pivot = new Vector2(0.5f, 0f);
            bdRt.anchoredPosition = new Vector2(0f, 26f);
            bdRt.sizeDelta = new Vector2(0f, 336f);

            VerticalLayoutGroup bdVlg = bottomDock.AddComponent<VerticalLayoutGroup>();
            bdVlg.spacing = 16f;
            bdVlg.childControlWidth = true;
            bdVlg.childControlHeight = true;
            bdVlg.childForceExpandWidth = true;
            bdVlg.childForceExpandHeight = false;

            _playButton = CreateButton(bottomDock.transform, "PlayStageBtn", "开始第 1 关", _font, 42, new Color(0.14f, 0.72f, 0.38f, 1f), out _playButtonImg);
            AddLayoutHeight(_playButton.gameObject, 106f);
            Outline playOl = _playButton.gameObject.AddComponent<Outline>();
            playOl.effectColor = new Color(0f, 0f, 0f, 0.45f);
            playOl.effectDistance = new Vector2(3f, -3f);
            _playButtonText = _playButton.GetComponentInChildren<Text>();
            _playButton.OnGameClick(() => OnPlayStageClicked?.Invoke());

            // 4-Stat Upgrade Cards Row
            GameObject statRow = new GameObject("StatUpgradeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            statRow.transform.SetParent(bottomDock.transform, false);
            AddLayoutHeight(statRow, 210f);
            HorizontalLayoutGroup shlg = statRow.GetComponent<HorizontalLayoutGroup>();
            shlg.spacing = 12f;
            shlg.childControlWidth = true;
            shlg.childControlHeight = true;
            shlg.childForceExpandWidth = true;
            shlg.childForceExpandHeight = true;

            _statBtns = new Button[4];
            _statCardBgs = new Image[4];
            _statLvTexts = new Text[4];
            _statCostTexts = new Text[4];
            _statCostBgs = new Image[4];

            for (int i = 0; i < 4; i++)
            {
                int statIdx = i;
                GameObject card = new GameObject("StatCard_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                card.transform.SetParent(statRow.transform, false);
                _statCardBgs[i] = card.GetComponent<Image>();
                _statCardBgs[i].color = new Color(0.10f, 0.14f, 0.24f, 0.94f);

                Button btn = card.GetComponent<Button>();
                btn.targetGraphic = _statCardBgs[i];
                _statBtns[i] = btn;
                btn.OnGameClick(() => HandleUpgradeStatClicked(statIdx));

                GameObject bar = new GameObject("Accent", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(card.transform, false);
                RectTransform brt = bar.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 1f);
                brt.anchorMax = new Vector2(1f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.sizeDelta = new Vector2(0f, 10f);
                bar.GetComponent<Image>().color = StatAccent[i];
                bar.GetComponent<Image>().raycastTarget = false;

                VerticalLayoutGroup cvlg = card.AddComponent<VerticalLayoutGroup>();
                cvlg.padding = new RectOffset(8, 8, 18, 12);
                cvlg.spacing = 6f;
                cvlg.childControlWidth = true;
                cvlg.childControlHeight = true;
                cvlg.childForceExpandWidth = true;
                cvlg.childForceExpandHeight = false;

                Text nm = CreateText(card.transform, "Name", StatNames[i], _font, 30, Color.white, TextAnchor.MiddleCenter);
                nm.verticalOverflow = VerticalWrapMode.Overflow;
                AddLayoutHeight(nm.gameObject, 40f);

                Text desc = CreateText(card.transform, "Desc", StatDesc[i], _font, 20, new Color(0.72f, 0.80f, 0.94f, 1f), TextAnchor.MiddleCenter);
                desc.verticalOverflow = VerticalWrapMode.Overflow;
                AddLayoutHeight(desc.gameObject, 28f);

                _statLvTexts[i] = CreateText(card.transform, "Lv", "0级", _font, 28, StatAccent[i], TextAnchor.MiddleCenter);
                _statLvTexts[i].verticalOverflow = VerticalWrapMode.Overflow;
                AddLayoutHeight(_statLvTexts[i].gameObject, 36f);

                GameObject costPill = new GameObject("CostPill", typeof(RectTransform), typeof(Image));
                costPill.transform.SetParent(card.transform, false);
                AddLayoutHeight(costPill, 50f);
                _statCostBgs[i] = costPill.GetComponent<Image>();
                _statCostBgs[i].raycastTarget = false;

                _statCostTexts[i] = CreateText(costPill.transform, "CostText", "1 点", _font, 24, Color.white, TextAnchor.MiddleCenter);
                _statCostTexts[i].verticalOverflow = VerticalWrapMode.Overflow;
                StretchFull(_statCostTexts[i].GetComponent<RectTransform>());
            }

            // First-time upgrade floating pointer above stat bar
            _upgradeGuidePill = new GameObject("FirstUpgradeGuide", typeof(RectTransform), typeof(Image));
            _upgradeGuidePill.transform.SetParent(bottomDock.transform, false);
            _upgradeGuideRt = _upgradeGuidePill.GetComponent<RectTransform>();
            _upgradeGuideRt.anchorMin = new Vector2(0.5f, 0f);
            _upgradeGuideRt.anchorMax = new Vector2(0.5f, 0f);
            _upgradeGuideRt.pivot = new Vector2(0.5f, 0f);
            _upgradeGuideRt.anchoredPosition = new Vector2(0f, 224f);
            _upgradeGuideRt.sizeDelta = new Vector2(410f, 52f);
            LayoutElement ugLe = _upgradeGuidePill.AddComponent<LayoutElement>();
            ugLe.ignoreLayout = true;
            Image ugBg = _upgradeGuidePill.GetComponent<Image>();
            ugBg.color = new Color(0.96f, 0.68f, 0.10f, 0.96f);
            ugBg.raycastTarget = false;

            Text ugTxt = CreateText(_upgradeGuidePill.transform, "Text", "▼ 选择属性，使用技能点升级", _font, 25, new Color(0.14f, 0.06f, 0.02f, 1f), TextAnchor.MiddleCenter);
            ugTxt.verticalOverflow = VerticalWrapMode.Overflow;
            StretchFull(ugTxt.GetComponent<RectTransform>());
            _upgradeGuidePill.SetActive(false);

            // === 4. BUILT-IN SKIN WARDROBE MODAL ===
            BuildSkinWardrobeModal();
        }

        private void BuildSkinWardrobeModal()
        {
            _skinModalRoot = new GameObject("SkinWardrobeModal", typeof(RectTransform), typeof(Image));
            _skinModalRoot.transform.SetParent(transform, false);
            StretchFull(_skinModalRoot.GetComponent<RectTransform>());
            _skinModalRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.76f);

            Button bgClose = _skinModalRoot.AddComponent<Button>();
            bgClose.transition = Selectable.Transition.None;
            bgClose.OnGameClick(() => { _skinModalRoot.SetActive(false); _match.audioManager?.PlayHome(); });

            GameObject card = new GameObject("WardrobeCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_skinModalRoot.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.05f, 0.14f);
            crt.anchorMax = new Vector2(0.95f, 0.86f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.22f, 0.98f);

            GameObject hdr = new GameObject("Header", typeof(RectTransform), typeof(Image));
            hdr.transform.SetParent(card.transform, false);
            RectTransform hrt = hdr.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(0f, 88f);
            hdr.GetComponent<Image>().color = new Color(0.13f, 0.19f, 0.32f, 1f);

            Text title = CreateText(hdr.transform, "Title", "角色衣柜（点击穿戴或金币解锁）", _font, 32, Color.white, TextAnchor.MiddleLeft);
            RectTransform trt = title.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = new Vector2(0.76f, 1f);
            trt.offsetMin = new Vector2(26f, 0f);
            trt.offsetMax = Vector2.zero;

            Button closeBtn = CreateButton(hdr.transform, "CloseBtn", "✕ 关闭", _font, 26, new Color(0.76f, 0.26f, 0.26f, 1f), out _);
            RectTransform clrt = closeBtn.GetComponent<RectTransform>();
            clrt.anchorMin = new Vector2(1f, 0.5f);
            clrt.anchorMax = new Vector2(1f, 0.5f);
            clrt.pivot = new Vector2(1f, 0.5f);
            clrt.anchoredPosition = new Vector2(-18f, 0f);
            clrt.sizeDelta = new Vector2(144f, 56f);
            closeBtn.OnGameClick(() => { _skinModalRoot.SetActive(false); _match.audioManager?.PlayHome(); });

            GameObject body = new GameObject("Body", typeof(RectTransform), typeof(VerticalLayoutGroup));
            body.transform.SetParent(card.transform, false);
            RectTransform brt = body.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(20f, 20f);
            brt.offsetMax = new Vector2(-20f, -104f);

            VerticalLayoutGroup bvlg = body.GetComponent<VerticalLayoutGroup>();
            bvlg.spacing = 12f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = true;
            bvlg.childForceExpandWidth = true;
            bvlg.childForceExpandHeight = true;

            var skins = CharacterSkinCatalog.LocalSkins;
            _wardrobeCardImgs = new Image[skins.Length];
            _wardrobeSubTexts = new Text[skins.Length];
            const int cols = 3;
            int rows = Mathf.CeilToInt((float)skins.Length / cols);

            for (int r = 0; r < rows; r++)
            {
                GameObject row = new GameObject("Row_" + r, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(body.transform, false);
                HorizontalLayoutGroup rhlg = row.GetComponent<HorizontalLayoutGroup>();
                rhlg.spacing = 12f;
                rhlg.childControlWidth = true;
                rhlg.childControlHeight = true;
                rhlg.childForceExpandWidth = true;
                rhlg.childForceExpandHeight = true;

                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx < skins.Length)
                    {
                        var meta = skins[idx];
                        GameObject item = new GameObject("Skin_" + idx, typeof(RectTransform), typeof(Image), typeof(Button));
                        item.transform.SetParent(row.transform, false);
                        _wardrobeCardImgs[idx] = item.GetComponent<Image>();

                        Button b = item.GetComponent<Button>();
                        b.targetGraphic = _wardrobeCardImgs[idx];
                        b.OnGameClick(() =>
                        {
                            if (SaveManager.TryBuyOrEquipSkin(idx))
                            {
                                OnSkinEquipped?.Invoke(idx);
                                RefreshWardrobeUI();
                            }
                        });

                        VerticalLayoutGroup ivlg = item.AddComponent<VerticalLayoutGroup>();
                        ivlg.padding = new RectOffset(8, 8, 12, 10);
                        ivlg.spacing = 4f;
                        ivlg.childControlWidth = true;
                        ivlg.childControlHeight = true;
                        ivlg.childForceExpandWidth = true;
                        ivlg.childForceExpandHeight = true;

                        Text nTxt = CreateText(item.transform, "Name", $"{meta.chineseName}\n({CharacterSkinCatalog.GetRarityLabel(meta.rarity)})", _font, 24, Color.white, TextAnchor.MiddleCenter);
                        nTxt.verticalOverflow = VerticalWrapMode.Overflow;
                        _wardrobeSubTexts[idx] = CreateText(item.transform, "Sub", "可穿戴", _font, 22, new Color(1f, 0.90f, 0.36f, 1f), TextAnchor.MiddleCenter);
                        _wardrobeSubTexts[idx].verticalOverflow = VerticalWrapMode.Overflow;
                    }
                    else
                    {
                        GameObject sp = new GameObject("Spacer", typeof(RectTransform));
                        sp.transform.SetParent(row.transform, false);
                    }
                }
            }

            _skinModalRoot.SetActive(false);
        }

        private void HandleUpgradeStatClicked(int statIdx)
        {
            if (SaveManager.TryUpgradeStat(statIdx))
            {
                _match.audioManager?.Play(GameSound.StatsUpgrade);
                OnStatsUpgraded?.Invoke();
                RefreshUI();
            }
        }

        public void RefreshUI()
        {
            PlayerSaveData d = SaveManager.Data;
            int arenaCount = _match != null && _match.arenas != null && _match.arenas.Length > 0 ? _match.arenas.Length : StageProgressionCatalog.ArenaCount;
            StageConfig st = StageProgressionCatalog.GetStage(d.currentStage, arenaCount);
            StageConfig bossOfChapter = StageProgressionCatalog.GetStage(st.chapterNumber * 5, arenaCount);

            if (_skillsText) _skillsText.text="技能点  "+d.skillPoints;
            if (_coinsText != null)
                _coinsText.text = $"金币  {d.coins}";

            if (_streakPill != null && _streakText != null)
            {
                bool showStreak = d.winStreak >= 2;
                _streakPill.SetActive(showStreak);
                if (showStreak) _streakText.text = $"连胜 ×{d.winStreak}";
            }

            if (_chapterHeaderText != null)
            {
                // Clean short title: "第 1 关 · 校园体育馆" (no redundant parenthetical labels)
                int parenIdx = st.stageTitle.IndexOf('（');
                _chapterHeaderText.text = parenIdx > 0 ? st.stageTitle.Substring(0, parenIdx) : st.stageTitle;
            }

            // Update 5 floating nodes & connector lines
            if (_nodeBgs != null)
            {
                int chapterStart = (st.chapterNumber - 1) * 5 + 1;
                for (int i = 0; i < 5; i++)
                {
                    int nodeStage = chapterStart + i;
                    bool cleared = nodeStage < st.stageNumber;
                    bool current = nodeStage == st.stageNumber;
                    bool isBossNode = i == 4;
                    bool isGoldNode = i == 2;

                    if (current)
                        _nodeBgs[i].color = isBossNode ? new Color(0.92f, 0.24f, 0.18f, 1f) : new Color(0.14f, 0.68f, 0.98f, 1f);
                    else if (cleared)
                        _nodeBgs[i].color = new Color(0.16f, 0.66f, 0.38f, 0.96f);
                    else
                        _nodeBgs[i].color = isBossNode ? new Color(0.56f, 0.18f, 0.20f, 0.92f) : new Color(0.16f, 0.22f, 0.34f, 0.88f);

                    _nodeRects[i].localScale = current ? Vector3.one * 1.18f : Vector3.one;

                    string lbl = cleared ? "✓"
                        : (isBossNode ? "首领" : (isGoldNode ? "金球" : nodeStage.ToString()));
                    _nodeTexts[i].text = lbl;

                    if (i < 4 && _connectorImgs != null)
                    {
                        _connectorImgs[i].color = cleared
                            ? new Color(0.22f, 0.78f, 0.44f, 0.95f)
                            : new Color(0.18f, 0.24f, 0.36f, 0.78f);
                    }
                }
            }

            // Boss reward hook bubble (shows skin unlock reward!)
            if (_bossBubbleObj != null && _bossBubbleText != null)
            {
                if (bossOfChapter.rewardSkinIndex >= 0 &&
                    bossOfChapter.rewardSkinIndex < CharacterSkinCatalog.LocalSkins.Length &&
                    !d.IsSkinUnlocked(bossOfChapter.rewardSkinIndex))
                {
                    string skinZh = CharacterSkinCatalog.LocalSkins[bossOfChapter.rewardSkinIndex].chineseName;
                    _bossBubbleText.text = $"击败送 {skinZh}!";
                    _bossBubbleObj.SetActive(true);
                }
                else
                {
                    _bossBubbleText.text = $"大奖 {bossOfChapter.winCoins} 金币!";
                    _bossBubbleObj.SetActive(true);
                }
            }

            if (_playButtonText != null && _playButtonImg != null)
            {
                _playButtonText.text = st.isBossStage ? $"挑战首领（第 {st.stageNumber} 关）" : $"开始第 {st.stageNumber} 关";
                _playButtonImg.color = st.isBossStage ? new Color(0.88f, 0.28f, 0.16f, 1f) : new Color(0.14f, 0.72f, 0.38f, 1f);
            }

            // Update 4-stat upgrade cards & first-upgrade guide pointer
            bool anyAffordable = false;
            for (int i = 0; i < 4; i++)
            {
                int lv = d.GetStatLevel(i);
                int cost = SaveManager.GetStatUpgradeCost(lv);
                bool isMax = cost < 0;
                bool canAfford = SaveManager.CanUpgradeStat(i);
                _statBtns[i].interactable=canAfford;
                if (canAfford) anyAffordable = true;

                _statLvTexts[i].text = isMax ? "25级 满级" : $"{lv}级";
                _statCostTexts[i].text = isMax ? "已满级" : (canAfford ? $"▲ {cost} 点" : $"需 {cost} 点");
                _statCostBgs[i].color = isMax
                    ? new Color(0.86f, 0.62f, 0.14f, 1f)
                    : (canAfford ? new Color(0.16f, 0.68f, 0.38f, 1f) : new Color(0.24f, 0.28f, 0.38f, 1f));
                _statCardBgs[i].color = canAfford
                    ? new Color(0.13f, 0.20f, 0.32f, 0.96f)
                    : new Color(0.09f, 0.13f, 0.22f, 0.90f);
            }

            if (_upgradeGuidePill != null)
            {
                bool showGuide = !d.ftueUpgradeDone && anyAffordable && d.totalMatchesPlayed >= 1;
                _upgradeGuidePill.SetActive(showGuide);
            }

            if (_skinModalRoot != null && _skinModalRoot.activeSelf)
                RefreshWardrobeUI();
        }

        private void RefreshWardrobeUI()
        {
            PlayerSaveData d = SaveManager.Data;
            var skins = CharacterSkinCatalog.LocalSkins;
            for (int i = 0; i < skins.Length; i++)
            {
                bool equipped = d.equippedSkinIndex == i;
                bool unlocked = d.IsSkinUnlocked(i);
                int cost = SaveManager.GetSkinUnlockCost(i);

                if (equipped)
                {
                    _wardrobeCardImgs[i].color = new Color(0.16f, 0.68f, 0.40f, 1f);
                    _wardrobeSubTexts[i].text = "已穿戴";
                    _wardrobeSubTexts[i].color = Color.white;
                }
                else if (unlocked)
                {
                    _wardrobeCardImgs[i].color = Color.Lerp(new Color(0.20f, 0.26f, 0.38f, 1f), CharacterSkinCatalog.GetRarityColor(skins[i].rarity), 0.38f);
                    _wardrobeSubTexts[i].text = "点击穿戴";
                    _wardrobeSubTexts[i].color = new Color(0.82f, 0.96f, 0.88f, 1f);
                }
                else
                {
                    bool canBuy = d.coins >= cost;
                    _wardrobeCardImgs[i].color = canBuy
                        ? new Color(0.28f, 0.24f, 0.42f, 1f)
                        : new Color(0.14f, 0.17f, 0.25f, 0.95f);
                    _wardrobeSubTexts[i].text = canBuy ? $"解锁 {cost} 金币" : $"需 {cost} 金币";
                    _wardrobeSubTexts[i].color = canBuy ? new Color(1f, 0.88f, 0.32f, 1f) : new Color(0.60f, 0.66f, 0.78f, 1f);
                }
            }
        }

        // ==================== UI Helpers ====================

        private static GameObject CreatePill(Transform parent, string name, Vector2 pos, Vector2 size, Color bg)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bg;
            return go;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, out Image img)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            img = go.GetComponent<Image>();
            img.color = bgColor;
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText(go.transform, "Label", label, font, fontSize, Color.white, TextAnchor.MiddleCenter);
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            StretchFull(txt.GetComponent<RectTransform>());
            return btn;
        }

        private static Text CreateOutlinedText(Transform parent, string name, string content, Font font, int fontSize, Color color, TextAnchor alignment)
        {
            Text txt = CreateText(parent, name, content, font, fontSize, color, alignment);
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            Outline ol = txt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.78f);
            ol.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.text = content;
            txt.raycastTarget = false;
            return txt;
        }

        private static void AddLayoutHeight(GameObject go, float h)
        {
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = h;
            le.preferredHeight = h;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
