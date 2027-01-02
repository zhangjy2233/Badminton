using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Badminton.Battle
{
    /// <summary>
    /// Phase 1 Character Shard Growth Screen (18 live base characters, excludes Marvin/Kareen):
    /// - Hides all legacy Top/Bottom/Racket/Head/Back/Alt-Variant wardrobe tabs &amp; +1% clothing bonus.
    /// - Displays live 3D character showcase (360° drag rotate) over current arena lighting.
    /// - 4-stat large numbers (strict linear ×100: 移速/体力/攻击/控球) + Power &amp; next-level Δ preview + top-2 ★ signature badges.
    /// - Fixed sorting (PRD 5.4) &amp; 4-state unified bottom action bar.
    /// </summary>
    public class Phase1CharacterUIController : MonoBehaviour
    {
        public event Action OnClosed;
        public event Action OnNavigateToTrophyRoad;
        public event Action OnNavigateToShop;

        public bool IsOpen { get; private set; }

        private MatchController _match;
        private Font _font;
        private OriginalBattleUIRegistry _reg;
        private GameObject _canvasRoot;

        private Text _coinsTxt;
        private Text _charNameTxt;
        private Text _rarityTagTxt;
        private Text _powerTxt;
        private Text _shardBarTxt;
        private Image _shardBarFill;

        private readonly Text[] _statLabelTxts = new Text[4];
        private readonly Text[] _statValTxts = new Text[4];
        private readonly Text[] _statDeltaTxts = new Text[4];
        private readonly Image[] _statFillImgs = new Image[4];

        private Transform _gridContent;
        private Button _leftActionBtn;
        private Image _leftActionBg;
        private Text _leftActionTxt;
        private Button _rightActionBtn;
        private Image _rightActionBg;
        private Text _rightActionTxt;
        private Button _singleActionBtn;
        private Image _singleActionBg;
        private Text _singleActionTxt;

        private string _selectedCharId = "character_lucas";
        private float _previewYaw = -169.513f;
        private static readonly Vector3 ShowcasePos = new Vector3(0.135f, 0f, -4.357f);
        private static readonly string[] StatNames = { "移速", "体力", "攻击", "控球" };

        public void Initialize(MatchController match, Font font)
        {
            _match = match;
            _font = Phase1UIHelper.ResolveChineseFont(font);
            _reg = OriginalBattleUIRegistry.Load();
            BuildUI();
            _canvasRoot.SetActive(false);
            SaveManager.OnSaveChanged += RefreshIfOpen;
        }

        private void OnDestroy()
        {
            SaveManager.OnSaveChanged -= RefreshIfOpen;
            if (_canvasRoot != null) Destroy(_canvasRoot);
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        public void Open(string focusCharId = null)
        {
            if (_canvasRoot == null || _match == null) return;
            IsOpen = true;
            _selectedCharId = !string.IsNullOrEmpty(focusCharId) ? focusCharId : SaveManager.Data.equippedCharacterId;
            if (RankConfigDatabase.GetCharacter(_selectedCharId) == null)
                _selectedCharId = "character_lucas";

            _previewYaw = -169.513f;
            _canvasRoot.SetActive(true);
            _match.audioManager?.PlayStore();
            _match.cameraController?.SetWardrobeShowcaseView(true);
            PreviewSelected3DCharacter();
            RefreshUI();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (_canvasRoot != null) _canvasRoot.SetActive(false);

            // Restore equipped character 3D model and home showcase camera
            if (_match != null)
            {
                _match.ApplySavedPlayerProfile();
                _match.playerOne?.SetHomeShowcasePose(ShowcasePos, -169.513f);
                _match.cameraController?.SetHomeShowcaseView();
            }
            OnClosed?.Invoke();
        }

        private void RefreshIfOpen()
        {
            if (IsOpen) RefreshUI();
        }

        private void PreviewSelected3DCharacter()
        {
            if (_match == null) return;
            int skinIdx = RankConfigDatabase.GetCharacterSkinIndex(_selectedCharId);
            _match.SetPlayerSkin(PlayerType.PlayerOne, skinIdx);
            _match.playerOne?.SetHomeShowcasePose(ShowcasePos, _previewYaw);
        }

        private void OnDragRotate(float deltaX)
        {
            _previewYaw -= deltaX * 0.45f;
            _match?.playerOne?.SetHomeShowcasePose(ShowcasePos, _previewYaw);
        }

        private void RefreshUI()
        {
            var d = SaveManager.Data;
            _coinsTxt.text = $"金币 {Phase1UIHelper.FormatNumber(d.coins)}";

            var cfg = RankConfigDatabase.GetCharacter(_selectedCharId);
            var prog = SaveManager.GetCharacterProgress(_selectedCharId);
            if (cfg == null || prog == null) return;

            bool unlocked = prog.unlocked;
            int lv = unlocked ? Mathf.Clamp(prog.level, 1, 5) : 1;
            Color rCol = CharacterSkinCatalog.GetRarityColor(cfg.RarityEnum);

            _charNameTxt.text = unlocked ? $"{cfg.chineseName}  Lv.{lv}" : $"{cfg.chineseName}（未解锁）";
            _rarityTagTxt.text = $"{cfg.rarityLabel} · {cfg.archetype}";
            _rarityTagTxt.color = rCol;

            RankProgressionService.GetCharacterDisplayStats(cfg, lv, out int mv, out int st, out int atk, out int ctl, out int curPower);
            int[] curVals = { mv, st, atk, ctl };
            int[] nextVals = curVals;
            int deltaPower = 0;
            if (lv < 5)
            {
                RankProgressionService.GetCharacterDisplayStats(cfg, lv + 1, out int nm, out int ns, out int na, out int nc, out int nextPower);
                nextVals = new[] { nm, ns, na, nc };
                deltaPower = nextPower - curPower;
                _powerTxt.text = $"战力 {curPower}  →  {nextPower} (+{deltaPower})";
            }
            else
            {
                _powerTxt.text = $"战力 {curPower}（已满级）";
            }

            cfg.GetTopTwoGrowthStats(out int top1, out int top2);
            for (int i = 0; i < 4; i++)
            {
                bool isStar = (i == top1 || i == top2);
                _statLabelTxts[i].text = isStar ? $"★ {StatNames[i]}" : StatNames[i];
                _statLabelTxts[i].color = isStar ? Phase1UIHelper.ColGold : Color.white;
                _statValTxts[i].text = curVals[i].ToString();
                int dStat = nextVals[i] - curVals[i];
                _statDeltaTxts[i].text = (lv < 5 && dStat > 0) ? $"+{dStat}" : "";
                _statFillImgs[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(curVals[i] / 2500f), 1f);
                _statFillImgs[i].color = isStar ? Phase1UIHelper.ColGold : Phase1UIHelper.ColCyan;
            }

            // Shard bar
            if (unlocked && lv >= 5)
            {
                _shardBarTxt.text = "已满 5 级（溢出碎片将自动折算金币）";
                _shardBarFill.rectTransform.anchorMax = new Vector2(1f, 1f);
                _shardBarFill.color = Phase1UIHelper.ColGold;
            }
            else
            {
                int need = unlocked ? cfg.GetUpgradeShardsNeeded(lv) : cfg.unlockShards;
                float ratio = need > 0 ? Mathf.Clamp01((float)prog.shards / need) : 1f;
                _shardBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                _shardBarFill.color = prog.shards >= need ? Phase1UIHelper.ColGreen : Phase1UIHelper.ColBlue;
                _shardBarTxt.text = unlocked
                    ? $"升级碎片：{prog.shards} / {need}"
                    : $"解锁碎片：{prog.shards} / {need}";
            }

            RefreshBottomActionBar(cfg, prog, d.coins);
            RebuildCharacterGrid();
        }

        private void RefreshBottomActionBar(CharacterGrowthConfig cfg, CharacterProgressEntry prog, int coins)
        {
            bool unlocked = prog.unlocked;
            bool isEquipped = SaveManager.Data.equippedCharacterId == cfg.id;

            if (unlocked)
            {
                _singleActionBtn.gameObject.SetActive(false);
                _leftActionBtn.gameObject.SetActive(true);
                _rightActionBtn.gameObject.SetActive(true);

                // Left: Equipped / Equip
                if (isEquipped)
                {
                    _leftActionTxt.text = "出战中 ✓";
                    _leftActionBg.color = Phase1UIHelper.ColDisabled;
                    _leftActionBtn.interactable = false;
                }
                else
                {
                    _leftActionTxt.text = "设为出战";
                    _leftActionBg.color = Phase1UIHelper.ColBlue;
                    _leftActionBtn.interactable = true;
                }

                // Right: Upgrade Lv.X+1 / Maxed / Shortage
                if (prog.level >= 5)
                {
                    _rightActionTxt.text = "已满级";
                    _rightActionBg.color = Phase1UIHelper.ColDisabled;
                    _rightActionBtn.interactable = false;
                }
                else
                {
                    int sNeed = cfg.GetUpgradeShardsNeeded(prog.level);
                    int cNeed = cfg.GetUpgradeCoinsNeeded(prog.level);
                    bool canUp = prog.shards >= sNeed && coins >= cNeed;
                    if (canUp)
                    {
                        _rightActionTxt.text = $"升级 Lv.{prog.level + 1}（{Phase1UIHelper.FormatNumber(cNeed)} 金币）";
                        _rightActionBg.color = Phase1UIHelper.ColGreen;
                    }
                    else if (prog.shards < sNeed)
                    {
                        _rightActionTxt.text = $"碎片不足（缺 {sNeed - prog.shards} 片）";
                        _rightActionBg.color = Phase1UIHelper.ColDisabled;
                    }
                    else
                    {
                        _rightActionTxt.text = $"金币不足（需 {Phase1UIHelper.FormatNumber(cNeed)}）";
                        _rightActionBg.color = Phase1UIHelper.ColDisabled;
                    }
                    _rightActionBtn.interactable = canUp;
                }
            }
            else
            {
                _leftActionBtn.gameObject.SetActive(false);
                _rightActionBtn.gameObject.SetActive(false);
                _singleActionBtn.gameObject.SetActive(true);
                _singleActionBtn.interactable = true;

                if (RankProgressionService.CanCharacterUnlockByShards(prog, cfg))
                {
                    _singleActionTxt.text = $"立即解锁（消耗 {cfg.unlockShards} 碎片 · 免费）";
                    _singleActionBg.color = Phase1UIHelper.ColGreen;
                }
                else
                {
                    var ms = RankConfigDatabase.GetMilestoneForCharacterUnlock(cfg.id);
                    if (ms != null)
                    {
                        _singleActionTxt.text = $"前往球星之路（{Phase1UIHelper.FormatNumber(ms.requiredTrophy)} 杯直解）";
                        _singleActionBg.color = Phase1UIHelper.ColBlue;
                    }
                    else
                    {
                        _singleActionTxt.text = "前往商城 / 开礼盒获取碎片";
                        _singleActionBg.color = Phase1UIHelper.ColPurple;
                    }
                }
            }
        }

        private void HandleLeftAction()
        {
            if (RankProgressionService.TryEquipCharacter(_selectedCharId))
            {
                _match?.ApplySavedPlayerProfile();
                PreviewSelected3DCharacter();
                RefreshUI();
            }
        }

        private void HandleRightAction()
        {
            if (RankProgressionService.TryUpgradeCharacter(_selectedCharId, out _))
            {
                _match?.audioManager?.Play(GameSound.StatsUpgrade);
                _match?.ApplySavedPlayerProfile();
                RefreshUI();
            }
        }

        private void HandleSingleAction()
        {
            var cfg = RankConfigDatabase.GetCharacter(_selectedCharId);
            var prog = SaveManager.GetCharacterProgress(_selectedCharId);
            if (cfg == null || prog == null) return;

            if (RankProgressionService.CanCharacterUnlockByShards(prog, cfg))
            {
                if (RankProgressionService.TryUnlockCharacterWithShards(_selectedCharId))
                {
                    _match?.audioManager?.Play(GameSound.StatsUpgrade);
                    RefreshUI();
                }
                return;
            }

            var ms = RankConfigDatabase.GetMilestoneForCharacterUnlock(cfg.id);
            Close();
            if (ms != null) OnNavigateToTrophyRoad?.Invoke();
            else OnNavigateToShop?.Invoke();
        }

        private void RebuildCharacterGrid()
        {
            for (int i = _gridContent.childCount - 1; i >= 0; i--)
                Destroy(_gridContent.GetChild(i).gameObject);

            var d = SaveManager.Data;
            var sorted = RankProgressionService.GetSortedCharacters();
            for (int i = 0; i < sorted.Count; i++)
            {
                var c = sorted[i];
                var p = SaveManager.GetCharacterProgress(c.id);
                bool unlocked = p != null && p.unlocked;
                bool selected = c.id == _selectedCharId;
                bool equipped = c.id == d.equippedCharacterId;
                bool actionable = RankProgressionService.CanCharacterUnlockByShards(p, c) || RankProgressionService.CanCharacterUpgrade(p, c, d.coins);
                Color rCol = CharacterSkinCatalog.GetRarityColor(c.RarityEnum);

                var cardGo = new GameObject("Char_" + c.id, typeof(RectTransform), typeof(Image), typeof(Button));
                cardGo.transform.SetParent(_gridContent, false);
                var bg = cardGo.GetComponent<Image>();
                bg.color = selected ? new Color(0.18f, 0.34f, 0.56f, 0.98f) : (unlocked ? Phase1UIHelper.ColCardSurface : new Color(0.08f, 0.11f, 0.18f, 0.94f));
                var ol = cardGo.AddComponent<Outline>();
                ol.effectColor = selected ? Phase1UIHelper.ColGold : (actionable ? Phase1UIHelper.ColGreen : rCol);
                ol.effectDistance = selected ? new Vector2(4f, -4f) : new Vector2(2f, -2f);

                string captureId = c.id;
                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = bg;
                btn.OnGameClick(() =>
                {
                    _selectedCharId = captureId;
                    PreviewSelected3DCharacter();
                    RefreshUI();
                });

                var icoGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                icoGo.transform.SetParent(cardGo.transform, false);
                var ico = icoGo.GetComponent<Image>();
                ico.sprite = _reg?.GetCharacterIconById(c.id);
                ico.preserveAspect = true;
                ico.raycastTarget = false;
                if (!unlocked) ico.color = new Color(0.45f, 0.50f, 0.60f, 0.85f);
                ico.rectTransform.anchorMin = new Vector2(0.14f, 0.36f);
                ico.rectTransform.anchorMax = new Vector2(0.86f, 0.90f);
                ico.rectTransform.offsetMin = ico.rectTransform.offsetMax = Vector2.zero;

                var nm = Phase1UIHelper.CreateText(cardGo.transform, "Name", c.chineseName, _font, 24, Color.white, TextAnchor.MiddleCenter, true);
                nm.rectTransform.anchorMin = new Vector2(0.04f, 0.18f);
                nm.rectTransform.anchorMax = new Vector2(0.96f, 0.35f);
                nm.rectTransform.offsetMin = nm.rectTransform.offsetMax = Vector2.zero;

                string sub;
                Color subCol;
                if (unlocked)
                {
                    int pw = c.GetPowerAtLevel(p.level);
                    sub = $"Lv.{p.level} · 战力{pw}";
                    subCol = Phase1UIHelper.ColCyan;
                }
                else
                {
                    sub = $"{p?.shards ?? 0}/{c.unlockShards} 碎片";
                    subCol = actionable ? Phase1UIHelper.ColGreen : Phase1UIHelper.ColMuted;
                }
                var subTxt = Phase1UIHelper.CreateText(cardGo.transform, "Sub", sub, _font, 20, subCol, TextAnchor.MiddleCenter);
                subTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.03f);
                subTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.18f);
                subTxt.rectTransform.offsetMin = subTxt.rectTransform.offsetMax = Vector2.zero;

                if (equipped || actionable)
                {
                    var badge = Phase1UIHelper.CreatePanel(cardGo.transform, "Tag", equipped ? Phase1UIHelper.ColBlue : Phase1UIHelper.ColGreen);
                    badge.rectTransform.anchorMin = new Vector2(0.45f, 0.82f);
                    badge.rectTransform.anchorMax = new Vector2(0.97f, 0.97f);
                    badge.rectTransform.offsetMin = badge.rectTransform.offsetMax = Vector2.zero;
                    var bt = Phase1UIHelper.CreateText(badge.transform, "T", equipped ? "出战" : (unlocked ? "可升" : "解锁"), _font, 19, Color.white, TextAnchor.MiddleCenter, true);
                    Phase1UIHelper.StretchFull(bt.rectTransform);
                }
            }
        }

        private void BuildUI()
        {
            _canvasRoot = Phase1UIHelper.CreateOverlayCanvas("Phase1CharacterCanvas", 42, out _);

            // Top bar
            var header = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "Header", new Color(0.05f, 0.10f, 0.20f, 0.90f));
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(0f, 128f);

            var backBtn = Phase1UIHelper.CreateButton(header.transform, "BackBtn", "← 返回", _font, 32, Phase1UIHelper.ColBlue, out _, out _, Close);
            var brt = (RectTransform)backBtn.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(24f, 0f);
            brt.sizeDelta = new Vector2(168f, 76f);

            var title = Phase1UIHelper.CreateText(header.transform, "Title", "角色养成（18位）", _font, 40, Color.white, TextAnchor.MiddleLeft, true);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.65f, 1f);
            title.rectTransform.offsetMin = new Vector2(212f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;

            _coinsTxt = Phase1UIHelper.CreateText(header.transform, "Coins", "金币 120", _font, 30, Phase1UIHelper.ColGold, TextAnchor.MiddleRight, true);
            _coinsTxt.rectTransform.anchorMin = new Vector2(0.58f, 0f);
            _coinsTxt.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            _coinsTxt.rectTransform.offsetMin = _coinsTxt.rectTransform.offsetMax = Vector2.zero;

            // Left transparent 3D drag area (shows live 3D hero!)
            var dragArea = new GameObject("Drag3DArea", typeof(RectTransform), typeof(Image), typeof(WardrobeDragRotator));
            dragArea.transform.SetParent(_canvasRoot.transform, false);
            var dart = dragArea.GetComponent<RectTransform>();
            dart.anchorMin = new Vector2(0f, 0.48f);
            dart.anchorMax = new Vector2(0.48f, 0.92f);
            dart.offsetMin = dart.offsetMax = Vector2.zero;
            dragArea.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            dragArea.GetComponent<WardrobeDragRotator>().OnHorizontalDrag = OnDragRotate;

            // Right compact stats card (0.48 .. 0.98)
            var statCard = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "StatCard", new Color(0.06f, 0.11f, 0.22f, 0.90f));
            var scrt = statCard.rectTransform;
            scrt.anchorMin = new Vector2(0.48f, 0.49f);
            scrt.anchorMax = new Vector2(0.98f, 0.91f);
            scrt.offsetMin = scrt.offsetMax = Vector2.zero;
            statCard.gameObject.AddComponent<Outline>().effectColor = Phase1UIHelper.ColCyan;

            _charNameTxt = Phase1UIHelper.CreateText(statCard.transform, "CharName", "卢卡斯 Lv.1", _font, 34, Color.white, TextAnchor.MiddleLeft, true);
            _charNameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            _charNameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            _charNameTxt.rectTransform.offsetMin = _charNameTxt.rectTransform.offsetMax = Vector2.zero;

            _rarityTagTxt = Phase1UIHelper.CreateText(statCard.transform, "RarityTag", "普通 · 全能均衡", _font, 24, Phase1UIHelper.ColCyan, TextAnchor.MiddleLeft);
            _rarityTagTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.74f);
            _rarityTagTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.84f);
            _rarityTagTxt.rectTransform.offsetMin = _rarityTagTxt.rectTransform.offsetMax = Vector2.zero;

            _powerTxt = Phase1UIHelper.CreateText(statCard.transform, "Power", "战力 400 → 600 (+200)", _font, 26, Phase1UIHelper.ColGold, TextAnchor.MiddleLeft, true);
            _powerTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.62f);
            _powerTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.73f);
            _powerTxt.rectTransform.offsetMin = _powerTxt.rectTransform.offsetMax = Vector2.zero;

            // 4-Stat Bars
            for (int i = 0; i < 4; i++)
            {
                float yTop = 0.60f - i * 0.115f;
                float yBot = yTop - 0.10f;
                var row = new GameObject("Stat_" + i, typeof(RectTransform));
                row.transform.SetParent(statCard.transform, false);
                var rrt = row.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.05f, yBot);
                rrt.anchorMax = new Vector2(0.95f, yTop);
                rrt.offsetMin = rrt.offsetMax = Vector2.zero;

                _statLabelTxts[i] = Phase1UIHelper.CreateText(row.transform, "Lbl", StatNames[i], _font, 23, Color.white, TextAnchor.MiddleLeft, true);
                _statLabelTxts[i].rectTransform.anchorMin = new Vector2(0f, 0.35f);
                _statLabelTxts[i].rectTransform.anchorMax = new Vector2(0.36f, 1f);
                _statLabelTxts[i].rectTransform.offsetMin = _statLabelTxts[i].rectTransform.offsetMax = Vector2.zero;

                _statValTxts[i] = Phase1UIHelper.CreateText(row.transform, "Val", "100", _font, 25, Color.white, TextAnchor.MiddleRight, true);
                _statValTxts[i].rectTransform.anchorMin = new Vector2(0.36f, 0.35f);
                _statValTxts[i].rectTransform.anchorMax = new Vector2(0.72f, 1f);
                _statValTxts[i].rectTransform.offsetMin = _statValTxts[i].rectTransform.offsetMax = Vector2.zero;

                _statDeltaTxts[i] = Phase1UIHelper.CreateText(row.transform, "Delta", "+50", _font, 22, Phase1UIHelper.ColGreen, TextAnchor.MiddleRight, true);
                _statDeltaTxts[i].rectTransform.anchorMin = new Vector2(0.72f, 0.35f);
                _statDeltaTxts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _statDeltaTxts[i].rectTransform.offsetMin = _statDeltaTxts[i].rectTransform.offsetMax = Vector2.zero;

                var track = Phase1UIHelper.CreatePanel(row.transform, "Track", new Color(0.14f, 0.18f, 0.28f, 1f));
                track.rectTransform.anchorMin = new Vector2(0f, 0.04f);
                track.rectTransform.anchorMax = new Vector2(1f, 0.28f);
                track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;

                _statFillImgs[i] = Phase1UIHelper.CreatePanel(track.transform, "Fill", Phase1UIHelper.ColCyan);
                _statFillImgs[i].rectTransform.anchorMin = Vector2.zero;
                _statFillImgs[i].rectTransform.anchorMax = new Vector2(0.1f, 1f);
                _statFillImgs[i].rectTransform.offsetMin = _statFillImgs[i].rectTransform.offsetMax = Vector2.zero;
            }

            // Shard bar at bottom of stat card
            var sTrack = Phase1UIHelper.CreatePanel(statCard.transform, "ShardTrack", new Color(0.12f, 0.16f, 0.26f, 1f));
            sTrack.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            sTrack.rectTransform.anchorMax = new Vector2(0.95f, 0.13f);
            sTrack.rectTransform.offsetMin = sTrack.rectTransform.offsetMax = Vector2.zero;
            _shardBarFill = Phase1UIHelper.CreatePanel(sTrack.transform, "Fill", Phase1UIHelper.ColGreen);
            _shardBarFill.rectTransform.anchorMin = Vector2.zero;
            _shardBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _shardBarFill.rectTransform.offsetMin = _shardBarFill.rectTransform.offsetMax = Vector2.zero;
            _shardBarTxt = Phase1UIHelper.CreateText(sTrack.transform, "ShardTxt", "升级碎片 0/4", _font, 23, Color.white, TextAnchor.MiddleCenter, true);
            Phase1UIHelper.StretchFull(_shardBarTxt.rectTransform);

            // Lower half: 18-character scrollable 3-column grid
            var gridPanel = Phase1UIHelper.CreatePanel(_canvasRoot.transform, "GridPanel", new Color(0.05f, 0.09f, 0.17f, 0.96f));
            var gprt = gridPanel.rectTransform;
            gprt.anchorMin = new Vector2(0f, 0f);
            gprt.anchorMax = new Vector2(1f, 0.47f);
            gprt.offsetMin = gprt.offsetMax = Vector2.zero;

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(gridPanel.transform, false);
            var srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(0f, 148f);
            srt.offsetMax = new Vector2(0f, -14f);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 36f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = Vector2.zero;

            var glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.padding = new RectOffset(28, 28, 12, 24);
            glg.spacing = new Vector2(18f, 18f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.cellSize = new Vector2(328f, 224f);

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = srt;
            sr.content = crt;
            _gridContent = crt;

            // Bottom Unified 4-State Action Bar (148px)
            var bottomBar = Phase1UIHelper.CreatePanel(gridPanel.transform, "BottomBar", new Color(0.04f, 0.08f, 0.16f, 0.98f));
            var bbrt = bottomBar.rectTransform;
            bbrt.anchorMin = new Vector2(0f, 0f);
            bbrt.anchorMax = new Vector2(1f, 0f);
            bbrt.pivot = new Vector2(0.5f, 0f);
            bbrt.sizeDelta = new Vector2(0f, 148f);

            _leftActionBtn = Phase1UIHelper.CreateButton(bottomBar.transform, "LeftBtn", "出战中 ✓", _font, 32, Phase1UIHelper.ColBlue, out _leftActionBg, out _leftActionTxt, HandleLeftAction);
            var lrt = (RectTransform)_leftActionBtn.transform;
            lrt.anchorMin = new Vector2(0.04f, 0.18f);
            lrt.anchorMax = new Vector2(0.42f, 0.84f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;

            _rightActionBtn = Phase1UIHelper.CreateButton(bottomBar.transform, "RightBtn", "升级", _font, 30, Phase1UIHelper.ColGreen, out _rightActionBg, out _rightActionTxt, HandleRightAction);
            var rrt2 = (RectTransform)_rightActionBtn.transform;
            rrt2.anchorMin = new Vector2(0.46f, 0.18f);
            rrt2.anchorMax = new Vector2(0.96f, 0.84f);
            rrt2.offsetMin = rrt2.offsetMax = Vector2.zero;

            _singleActionBtn = Phase1UIHelper.CreateButton(bottomBar.transform, "SingleBtn", "立即解锁", _font, 32, Phase1UIHelper.ColGreen, out _singleActionBg, out _singleActionTxt, HandleSingleAction);
            var sbrt = (RectTransform)_singleActionBtn.transform;
            sbrt.anchorMin = new Vector2(0.04f, 0.18f);
            sbrt.anchorMax = new Vector2(0.96f, 0.84f);
            sbrt.offsetMin = sbrt.offsetMax = Vector2.zero;
        }
    }
}
