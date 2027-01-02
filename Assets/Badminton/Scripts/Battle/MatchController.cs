using System;
using System.Collections;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of MatchController + all 7 MatchStates
    /// (Presentation -> WaitingForServe -> Playing -> PointEnded -> PrepareNextPoint -> MatchOver).
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        [Header("Configuration")]
        public BattleConfig config;

        [Header("Core Entities")]
        public PlayerController playerOne;
        public PlayerController playerTwo;
        public ShuttlecockController shuttlecock;
        public SwipeInputController swipeInput;
        public BadmintonAIController aiController;
        public BattleCameraController cameraController;
        public BattleAudioManager audioManager;

        [Header("Arena Visuals (Switchable via Debug Panel)")]
        public GameObject[] arenas;
        public Transform currentServiceZoneVisual;

        [Header("Character Skins (11 Local Original Skins)")]
        public GameObject[] characterSkinPrefabs;
        public GameObject defaultRacketPrefab;

        [Header("UI Controllers")]
        public BattleHUDController hudController;
        public MatchOverUIController matchOverUI;
        public GadgetFeedbackUI gadgetFeedbackUI;
        public HomeUIController homeUI;
        public BattleTutorialOverlay tutorialOverlay;

        [Header("Progression (P0 Douyin Loop)")]
        public bool startAtHomeMenu = true;

        public MatchPhase CurrentPhase { get; private set; } = MatchPhase.NotStarted;
        public PlayerType CurrentServer { get; private set; } = PlayerType.PlayerOne;
        public int CurrentServeSideSign => (Score.GetPlayerScore(CurrentServer) % 2 == 0) ? 1 : -1;
        public ScoreController Score { get; private set; }
        public int CurrentArenaIndex { get; private set; }
        public int PlayerOneSkinIndex { get; private set; } = 0; // Lucas
        public int PlayerTwoSkinIndex { get; private set; } = 1; // Eleanor
        public float ServeTimeRemaining { get; private set; }
        public GadgetRuntimeSystem Gadgets { get; } = new GadgetRuntimeSystem();
        public StageConfig CurrentStage { get; private set; }
        public RankMatchSetup CurrentRankMatch { get; private set; }
        public bool IsInHomeMenu { get; private set; }
        public bool IsCurrentPointGolden { get; private set; }

        private bool _isRankMatchActive;
        private float _matchStartRealtime;
        private int _currentRallyShots;
        private int _goldenBonusCoinsEarned;
        private bool _goldenAppearedThisMatch;
        private MatchSummaryStats _stats;
        private Coroutine _phaseCoroutine;

        private void Awake()
        {
            if (config == null)
                config = ScriptableObject.CreateInstance<BattleConfig>();

            Score = new ScoreController(config.matchPointsToWin);
            EnsureSkinPrefabsLoaded();
        }

        public void EnsureSkinPrefabsLoaded()
        {
            int expected = CharacterSkinCatalog.LocalSkins.Length;

            // Load from OriginalBattleUIRegistry first (works cleanly in BOTH Unity Editor AND WebGL / Douyin builds!)
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg != null && reg.characterSkinPrefabs != null && reg.characterSkinPrefabs.Length >= expected)
            {
                bool allPresent = true;
                for (int i = 0; i < expected; i++)
                {
                    if (reg.characterSkinPrefabs[i] == null) { allPresent = false; break; }
                }
                if (allPresent)
                {
                    characterSkinPrefabs = reg.characterSkinPrefabs;
                }
            }

#if UNITY_EDITOR
            bool needLoad = characterSkinPrefabs == null || characterSkinPrefabs.Length < expected;
            if (!needLoad)
            {
                for (int i = 0; i < expected; i++)
                {
                    if (characterSkinPrefabs[i] == null) { needLoad = true; break; }
                }
            }

            if (needLoad)
            {
                characterSkinPrefabs = new GameObject[expected];
                for (int i = 0; i < expected; i++)
                {
                    if (reg != null && reg.characterSkinPrefabs != null && i < reg.characterSkinPrefabs.Length && reg.characterSkinPrefabs[i] != null)
                    {
                        characterSkinPrefabs[i] = reg.characterSkinPrefabs[i];
                        continue;
                    }
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(CharacterSkinCatalog.LocalSkins[i].prefabGuid);
                    if (!string.IsNullOrEmpty(path))
                        characterSkinPrefabs[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }

            if (defaultRacketPrefab == null)
            {
                string rPath = UnityEditor.AssetDatabase.GUIDToAssetPath("89c15deadf0c9cd40aa2f2abc46ec5a4");
                if (!string.IsNullOrEmpty(rPath))
                    defaultRacketPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(rPath);
            }
#endif
        }

        private void Start()
        {
            // The shared net and the simulation both use z = 0.
            if (arenas != null && arenas.Length > 0 && arenas[0] != null && arenas[0].transform.parent != null)
            {
                arenas[0].transform.parent.position = Vector3.zero;
            }
            InitializeSystems();
            SaveManager.Load();
            audioManager?.UpdateMute();
            ApplySavedPlayerProfile();

            // Cold-start abandon detection: unsettled match (force-kill after 0.8s lock) -> silent defeat settlement
            if (RankProgressionService.ResolveAbandonedMatchIfAny(out var abandoned))
            {
                string lossText = abandoned.newbieProtected ? "新手保护 0 杯"
                    : (abandoned.floorProtected ? "大段保底 0 杯" : $"{abandoned.trophyDelta} 杯");
                homeUI?.QueueAbandonNotice($"检测到上次对局异常中断，已按败局结算（奖杯 {lossText}，不退门票）");
            }

            // Brand-new player (0 matches & FTUE not completed) enters 3-step Tutorial directly (compatible with -verifyTutorial)
            bool isFreshFtue = !SaveManager.Data.ftueBattleDone && SaveManager.Data.totalMatchesPlayed == 0;
            if (startAtHomeMenu && !isFreshFtue)
            {
                EnterHomeMenu();
            }
            else
            {
                StartTutorialOpeningMatch();
            }
        }

        private void InitializeSystems()
        {
            if (shuttlecock != null)
            {
                shuttlecock.Initialize(config);
                shuttlecock.OnShuttleHitFloor += HandleShuttleHitFloor;
            }

            if (playerOne != null)
            {
                playerOne.Initialize(PlayerType.PlayerOne, config, shuttlecock);
                playerOne.OnPlayerHitShuttle += HandleAnyPlayerHit;
                playerOne.OnPlayerFeedback += HandlePlayerFeedback;
                playerOne.OnEnergyChanged += e => hudController?.SetPlayerOneEnergy(e);
            }

            if (playerTwo != null)
            {
                playerTwo.Initialize(PlayerType.PlayerTwo, config, shuttlecock);
                playerTwo.OnPlayerHitShuttle += HandleAnyPlayerHit;
                playerTwo.OnPlayerFeedback += HandleOpponentFeedback;
                playerTwo.OnEnergyChanged += e => hudController?.SetPlayerTwoEnergy(e);
            }

            if (swipeInput != null)
            {
                swipeInput.config = config;
                swipeInput.matchController = this;
                swipeInput.humanPlayer = playerOne;
            }

            if (aiController != null)
            {
                aiController.Initialize(config, this, playerTwo, playerOne, shuttlecock);
            }

            if (cameraController != null)
            {
                cameraController.Initialize(
                    playerOne != null ? playerOne.transform : null,
                    shuttlecock != null ? shuttlecock.transform : null,
                    playerTwo != null ? playerTwo.transform : null);
            }

            if (matchOverUI != null)
            {
                matchOverUI.OnRematchClicked += HandleMatchOverPrimaryClicked;
                matchOverUI.OnHomeClicked += EnterHomeMenu;
                matchOverUI.OnCompareStatsClicked += (setup, summary) => homeUI?.PromoAndCompare?.ShowCompareStats(setup, summary);
                matchOverUI.OnPostMatchPromotionsReady += HandlePostMatchPromotions;
                matchOverUI.Hide();
            }

            Font hudFont = hudController != null
                ? (hudController.rallyCountText != null ? hudController.rallyCountText.font
                    : (hudController.playerOneScoreText != null ? hudController.playerOneScoreText.font : null))
                : null;

            if (hudController != null)
            {
                hudController.EnsureOriginalHUD(this, hudFont, HandleInMatchAbortToHome);
            }

            if (gadgetFeedbackUI == null && hudController != null)
            {
                GameObject gfObj = new GameObject("GadgetFeedbackUI", typeof(RectTransform));
                gfObj.transform.SetParent(hudController.transform, false);
                gadgetFeedbackUI = gfObj.AddComponent<GadgetFeedbackUI>();
                gadgetFeedbackUI.Initialize(this, hudFont);
            }

            if (hudController != null)
            {
                if (hudController.IsUsingOriginalUI)
                {
                    gadgetFeedbackUI?.SetCornerStripsVisible(false);
                }

                if (tutorialOverlay == null)
                {
                    GameObject tutObj = new GameObject("BattleTutorialOverlay", typeof(RectTransform));
                    tutObj.transform.SetParent(hudController.transform, false);
                    tutorialOverlay = tutObj.AddComponent<BattleTutorialOverlay>();
                    tutorialOverlay.Initialize(this, hudFont);
                    tutorialOverlay.OnStepStarted += BeginTutorialWaitingForServe;
                    tutorialOverlay.OnEnterStepPresentation += EnterTutorialPresentation;
                    tutorialOverlay.OnTutorialCompleted += () =>
                    {
                        if (aiController != null) aiController.IsTutorialTrainerMode = false;
                        if (shuttlecock != null)
                        {
                            shuttlecock.SetTutorialPaused(false);
                            shuttlecock.SuppressTargetIndicator = false;
                        }
                        // Confirmed Phase 1 FTUE rule: tutorial finishes -> auto enter 1.5s match for R00 (3-point)
                        BeginRankedMatchFlow();
                    };
                    tutorialOverlay.OnTutorialSkippedToHome += EnterHomeMenu;
                }
            }

            if (homeUI == null && hudController != null && hudController.transform.parent != null)
            {
                GameObject homeObj = new GameObject("HomeUI", typeof(RectTransform));
                homeObj.transform.SetParent(hudController.transform.parent, false);
                // Place HomeUI right after HUD so BattleDebugPanel (GM button) stays rendered on top!
                homeObj.transform.SetSiblingIndex(hudController.transform.GetSiblingIndex() + 1);
                homeUI = homeObj.AddComponent<HomeUIController>();
                homeUI.Initialize(this, hudFont);
                homeUI.OnPlayStageClicked += BeginRankedMatchFlow;
                homeUI.OnSkinEquipped += idx => SetPlayerSkin(PlayerType.PlayerOne, idx);
                homeUI.OnStatsUpgraded += ApplySavedPlayerProfile;
            }

            Score.OnScoreChanged += (p1, p2) => hudController?.SetScore(p1, p2, Score.IsMatchPoint());
        }

        private void OnDestroy()
        {
            if (shuttlecock != null) shuttlecock.OnShuttleHitFloor -= HandleShuttleHitFloor;
            if (playerOne != null)
            {
                playerOne.OnPlayerHitShuttle -= HandleAnyPlayerHit;
                playerOne.OnPlayerFeedback -= HandlePlayerFeedback;
            }
            if (playerTwo != null)
            {
                playerTwo.OnPlayerHitShuttle -= HandleAnyPlayerHit;
                playerTwo.OnPlayerFeedback -= HandleOpponentFeedback;
            }
        }

        public void ApplySavedPlayerProfile()
        {
            PlayerSaveData d = SaveManager.Data;
            // Phase 1: 100% driven by equipped character's Lv.1..5 float stats via WithLevelDeltas (zero change to PlayerStatsProfile)
            if (playerOne != null)
            {
                playerOne.stats = RankProgressionService.GetEquippedPlayerStatsProfile();
            }
            int targetSkin = RankConfigDatabase.GetCharacterSkinIndex(d.equippedCharacterId);
            d.equippedSkinIndex = targetSkin;
            if (targetSkin != PlayerOneSkinIndex)
            {
                SetPlayerSkin(PlayerType.PlayerOne, targetSkin);
            }
            // Phase 1: Disable legacy 34 gadgets & clothing overrides in active matches (code/assets kept intact for Phase 2)
            Gadgets.ClearLoadout(PlayerType.PlayerOne);
            Gadgets.ClearLoadout(PlayerType.PlayerTwo);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
            hudController?.RefreshGadgetMiniRacks();
        }

        public void EnterHomeMenu()
        {
            if (_phaseCoroutine != null) StopCoroutine(_phaseCoroutine);
            tutorialOverlay?.AbortAndRestoreTimeScale();
            if (aiController != null) aiController.IsTutorialTrainerMode = false;
            shuttlecock?.SetTutorialPaused(false);
            hudController?.SetTopScoreboardVisible(true);

            _isRankMatchActive = false;
            IsInHomeMenu = true;
            audioManager?.PlayHome();
            IsCurrentPointGolden = false;
            _goldenAppearedThisMatch = false;
            CurrentPhase = MatchPhase.NotStarted;
            if (swipeInput != null) swipeInput.InputEnabled = false;

            // Phase 1 Option A: Home 3D stage background maps silently to current major tier's YM arena (never regresses due to trophy gate)
            var curRank = RankProgressionService.GetCurrentRank();
            int arenaIdx = curRank != null ? curRank.arenaIndex : 0;
            SetArena(arenaIdx);
            ApplySavedPlayerProfile();

            // Showcase our hero at exact 1:1 HomeScene.unity PlayerRoot (0.135, 0, -4.357), yaw -169.513°; hide opponent!
            playerOne?.SetRacketTrailEnabled(false);
            playerTwo?.SetRacketTrailEnabled(false);
            playerOne?.SetHomeShowcasePose(new Vector3(0.135f, 0f, -4.357f), -169.513f);
            if (playerTwo != null)
            {
                playerTwo.gameObject.SetActive(false);
            }
            shuttlecock?.SetGoldenVisual(false);
            shuttlecock?.HideInOutIndicator();
            hudController?.SetGoldenRound(false);
            if (shuttlecock != null)
            {
                shuttlecock.gameObject.SetActive(false);
                if (shuttlecock.shadowTransform != null)
                    shuttlecock.shadowTransform.gameObject.SetActive(false);
            }
            UpdateServiceZoneVisual(false);

            homeUI?.SearchingMatchUI?.ForceClose();
            matchOverUI?.Hide();
            hudController?.Hide();
            homeUI?.Show();
            cameraController?.SetHomeShowcaseView();
        }

        private void StartTutorialOpeningMatch()
        {
            IsInHomeMenu = false;
            _isRankMatchActive = false;
            var r00 = RankConfigDatabase.GetRankById("R00");
            CurrentStage = new StageConfig
            {
                stageNumber = 1,
                chapterNumber = 1,
                stageInChapter = 1,
                kind = StageKind.QuickMatch,
                isBossStage = false,
                hasGoldenShuttle = false,
                stageTitle = "新秀教学 · 校园体育馆",
                opponentName = "教学教练",
                arenaIndex = r00 != null ? r00.arenaIndex : 0,
                pointsToWin = r00 != null ? r00.pointsToWin : 3,
                botTier = BotTier.Bot_0,
                botStatLevel = 0,
                opponentSkinIndex = 1,
                botGadgets = GadgetLoadout.Empty,
                rewardSkinIndex = -1
            };
            SetArena(CurrentStage.arenaIndex);
            ApplySavedPlayerProfile();
            SetBotTier(BotTier.Bot_0);
            SetBotStatLevel(0);
            if (playerTwo != null && !playerTwo.gameObject.activeSelf)
                playerTwo.gameObject.SetActive(true);
            SetPlayerSkin(PlayerType.PlayerTwo, 1);
            playerOne?.SetRacketTrailEnabled(true);
            playerTwo?.SetRacketTrailEnabled(true);
            homeUI?.Hide();
            StartNewMatchInternal(CurrentStage.pointsToWin, false);
        }

        public void BeginRankedMatchFlow()
        {
            if (homeUI == null || homeUI.SearchingMatchUI == null)
            {
                var fallbackSetup = RankProgressionService.PrepareMatch();
                RankProgressionService.CommitMatchLock(fallbackSetup);
                LaunchLockedRankMatch(fallbackSetup);
                return;
            }

            IsInHomeMenu = false;
            homeUI.Hide();
            matchOverUI?.Hide();
            hudController?.Hide();

            RankMatchSetup setup = RankProgressionService.PrepareMatch();
            homeUI.SearchingMatchUI.BeginSearch(
                setup,
                onLocked: () => RankProgressionService.CommitMatchLock(setup),
                onLaunchMatch: () => LaunchLockedRankMatch(setup),
                onCancelled: EnterHomeMenu);
        }

        public void LaunchLockedRankMatch(RankMatchSetup setup)
        {
            CurrentRankMatch = setup;
            _isRankMatchActive = true;
            _matchStartRealtime = Time.realtimeSinceStartup;
            IsInHomeMenu = false;

            var rank = setup.rank ?? RankProgressionService.GetCurrentRank();
            CurrentStage = new StageConfig
            {
                stageNumber = 1,
                chapterNumber = rank.majorTierIndex + 1,
                stageInChapter = 1,
                kind = StageKind.QuickMatch,
                isBossStage = false,
                hasGoldenShuttle = false, // Phase 1 disables Golden Shuttle rounds
                stageTitle = $"{rank.displayName} · {rank.arenaName}",
                opponentName = setup.opponentName,
                arenaIndex = rank.arenaIndex,
                pointsToWin = rank.pointsToWin,
                winCoins = setup.playerWinCoinsPreview,
                botTier = setup.botTier,
                botStatLevel = setup.botAvgStatLv,
                opponentSkinIndex = setup.opponentSkinIndex,
                botGadgets = GadgetLoadout.Empty,
                rewardSkinIndex = -1
            };

            SetArena(rank.arenaIndex);
            ApplySavedPlayerProfile();

            SetBotTier(setup.botTier);
            if (playerTwo != null)
            {
                playerTwo.stats = setup.botStats;
                if (!playerTwo.gameObject.activeSelf) playerTwo.gameObject.SetActive(true);
            }
            SetPlayerSkin(PlayerType.PlayerTwo, setup.opponentSkinIndex);
            Gadgets.ClearLoadout(PlayerType.PlayerTwo);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
            playerOne?.SetRacketTrailEnabled(true);
            playerTwo?.SetRacketTrailEnabled(true);

            homeUI?.Hide();
            StartNewMatchInternal(rank.pointsToWin, false);
        }

        private void HandleInMatchAbortToHome()
        {
            bool inTutorial = tutorialOverlay != null && tutorialOverlay.IsTutorialRunning;
            if (!inTutorial && _isRankMatchActive && CurrentPhase != MatchPhase.MatchOver &&
                SaveManager.Data.inProgressMatch != null && SaveManager.Data.inProgressMatch.active)
            {
                float dur = Mathf.Max(0f, Time.realtimeSinceStartup - _matchStartRealtime);
                var settlement = RankProgressionService.SettleMatch(CurrentRankMatch, false, dur, isAbandon: true);
                string lossText = settlement.newbieProtected ? "新手保护 0 杯"
                    : (settlement.floorProtected ? "大段保底 0 杯" : $"{settlement.trophyDelta} 杯");
                homeUI?.QueueAbandonNotice($"中途退出比赛已按败局结算（奖杯 {lossText}，不退门票）");
            }
            EnterHomeMenu();
        }

        private void HandlePostMatchPromotions(RankMatchSettlement settlement)
        {
            ShowNextPostMatchPromotion();
        }

        private void ShowNextPostMatchPromotion()
        {
            var d = SaveManager.Data;
            if (d.pendingPromotions == null || d.pendingPromotions.Count == 0) return;
            if (homeUI == null || homeUI.PromoAndCompare == null) return;
            // If player jumped to Character page or returned Home mid-queue, Home will replay remaining promotions
            if (IsInHomeMenu || (homeUI.CharacterUI != null && homeUI.CharacterUI.IsOpen)) return;

            var next = d.pendingPromotions[0];
            homeUI.PromoAndCompare.ShowPromotion(
                next,
                homeUI.HandleOpenMilestoneChestFromPromo,
                ShowNextPostMatchPromotion);
        }

        public void StartStageMatch(int stageNumber)
        {
            BeginRankedMatchFlow();
        }

        private void HandleMatchOverPrimaryClicked()
        {
            BeginRankedMatchFlow();
        }

        public void StartNewMatch()
        {
            IsInHomeMenu = false;
            homeUI?.Hide();
            int pts = CurrentStage.stageNumber > 0 ? CurrentStage.pointsToWin : config.matchPointsToWin;
            StartNewMatchInternal(pts, false);
        }

        private void StartNewMatchInternal(int pointsToWin, bool announceStage)
        {
            if (_phaseCoroutine != null) StopCoroutine(_phaseCoroutine);

            _stats = default;
            _currentRallyShots = 0;
            _goldenBonusCoinsEarned = 0;
            _goldenAppearedThisMatch = false;
            IsCurrentPointGolden = false;
            CurrentServer = PlayerType.PlayerOne;
            matchOverUI?.Hide();
            hudController?.Show();

            Score.Reset(pointsToWin);
            if (playerTwo != null && !playerTwo.gameObject.activeSelf)
                playerTwo.gameObject.SetActive(true);
            playerOne?.ResetFullEnergy();
            playerTwo?.ResetFullEnergy();
            Gadgets.OnMatchStart(playerOne, playerTwo);
            if (shuttlecock != null)
            {
                shuttlecock.gameObject.SetActive(true);
                if (shuttlecock.shadowTransform != null)
                    shuttlecock.shadowTransform.gameObject.SetActive(true);
            }
            shuttlecock?.SetGoldenVisual(false);
            shuttlecock?.HideInOutIndicator();
            hudController?.SetGoldenRound(false);

            hudController?.SetScore(0, 0, false);
            hudController?.SetRallyCount(0);
            string p1Name = (PlayerOneSkinIndex >= 0 && PlayerOneSkinIndex < CharacterSkinCatalog.LocalSkins.Length)
                ? CharacterSkinCatalog.LocalSkins[PlayerOneSkinIndex].chineseName
                : "玩家";
            string p2Name = !string.IsNullOrEmpty(CurrentStage.opponentName) ? CurrentStage.opponentName : "对手";
            hudController?.OnMatchStarted(
                p1Name,
                p2Name,
                CurrentStage.stageNumber,
                CurrentStage.isBossStage,
                SaveManager.Data.currentStage,
                CurrentStage.botStatLevel);
            hudController?.SetStageInfo(
                CurrentStage.stageNumber > 0 ? $"第 {CurrentStage.stageNumber} 关 · {CurrentStage.opponentName}" : "自由练习赛",
                CurrentStage.isBossStage);
            tutorialOverlay?.BeginForMatch(CurrentStage.stageNumber);
            bool inTutorial = tutorialOverlay != null && tutorialOverlay.IsTutorialRunning;
            if (aiController != null) aiController.IsTutorialTrainerMode = inTutorial;
            if (shuttlecock != null)
            {
                shuttlecock.SetTutorialPaused(false);
                shuttlecock.SuppressTargetIndicator = inTutorial;
            }
            if (inTutorial) CurrentServer = PlayerType.PlayerTwo; // Original WaitingForServeTutorial: Trainer serves!
            hudController?.SetTopScoreboardVisible(!inTutorial);
            cameraController?.SetGameplayView();
            audioManager?.PlayMatchBGM();

            _phaseCoroutine = StartCoroutine(PresentationRoutine(announceStage));
        }

        public void SetArena(int index)
        {
            if (arenas == null || arenas.Length == 0) return;
            CurrentArenaIndex = ((index % arenas.Length) + arenas.Length) % arenas.Length;
            for (int i = 0; i < arenas.Length; i++)
            {
                if (arenas[i] != null) arenas[i].SetActive(i == CurrentArenaIndex);
            }
        }

        public void SetBotTier(BotTier tier)
        {
            if (aiController != null) aiController.SetBotTier(tier);
        }

        public BotTier GetBotTier()
        {
            return aiController != null ? aiController.botTier : BotTier.Bot_3;
        }

        public void SetBotStatLevel(int level)
        {
            if (playerTwo != null)
            {
                playerTwo.stats = PlayerStatsProfile.CreateUniform(level);
                Gadgets.ReevaluateAll(playerOne, playerTwo);
            }
        }

        public int GetBotStatLevel()
        {
            return playerTwo != null ? playerTwo.stats.AverageLevel : 0;
        }

        public void SetPlayerStatLevel(int level)
        {
            if (playerOne != null)
            {
                playerOne.stats = PlayerStatsProfile.CreateUniform(level);
                Gadgets.ReevaluateAll(playerOne, playerTwo);
            }
        }

        public int GetPlayerStatLevel()
        {
            return playerOne != null ? playerOne.stats.AverageLevel : 0;
        }

        public void SetPlayerSkin(PlayerType side, int skinIndex)
        {
            EnsureSkinPrefabsLoaded();
            if (characterSkinPrefabs == null || characterSkinPrefabs.Length == 0)
            {
                Debug.LogWarning("[BadmintonSkin] characterSkinPrefabs is empty! Please reload BattleScene.unity.");
                return;
            }
            int clamped = ((skinIndex % characterSkinPrefabs.Length) + characterSkinPrefabs.Length) % characterSkinPrefabs.Length;
            GameObject prefab = characterSkinPrefabs[clamped];
            if (prefab == null)
            {
                Debug.LogWarning($"[BadmintonSkin] Skin prefab at index {clamped} is null.");
                return;
            }

            PlayerController target = side == PlayerType.PlayerOne ? playerOne : playerTwo;
            if (side == PlayerType.PlayerOne) PlayerOneSkinIndex = clamped;
            else PlayerTwoSkinIndex = clamped;

            if (target != null)
            {
                target.SwapCharacterSkin(prefab, defaultRacketPrefab);
                // Re-attach shuttlecock if this player is currently holding it to serve
                if (CurrentPhase == MatchPhase.WaitingForServe && CurrentServer == side && shuttlecock != null)
                {
                    shuttlecock.AttachToPlayerHand(target.serveHandTransform, side);
                }
            }
        }

        public void ApplySavedPlayerClothing()
        {
            if (playerOne == null) return;
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;
            Material topMat = reg.FindTopMaterial(SaveManager.Data.equippedTopId);
            Material botMat = reg.FindBottomMaterial(SaveManager.Data.equippedBottomId);
            playerOne.ApplyClothingMaterials(topMat, botMat);
        }

        public void ApplySavedPlayerGear()
        {
            if (playerOne == null) return;
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;
            PlayerSaveData d = SaveManager.Data;

            GameObject racketPrefab = defaultRacketPrefab;
            if (reg.TryFindRacket(d.equippedRacketId, out GearEquipmentEntry rEntry))
            {
                if (rEntry.prefab != null) racketPrefab = rEntry.prefab;
            }
            GameObject headPrefab = reg.TryFindHead(d.equippedHeadId, out GearEquipmentEntry hEntry) ? hEntry.prefab : null;
            GameObject backPrefab = reg.TryFindBack(d.equippedBackId, out GearEquipmentEntry bEntry) ? bEntry.prefab : null;

            playerOne.ApplyEquippedGear(racketPrefab, headPrefab, backPrefab);
        }

        private void ApplyOpponentGearFromLoadout(GadgetLoadout botLoadout)
        {
            if (playerTwo == null) return;
            OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
            if (reg == null) return;

            GameObject racketPrefab = defaultRacketPrefab;
            if (!string.IsNullOrEmpty(botLoadout.stringsId) &&
                reg.TryFindGearByGadgetId(botLoadout.stringsId, GadgetCategory.Strings, out GearEquipmentEntry rEntry) &&
                rEntry.prefab != null)
            {
                racketPrefab = rEntry.prefab;
            }
            GameObject headPrefab = (!string.IsNullOrEmpty(botLoadout.drinkId) &&
                reg.TryFindGearByGadgetId(botLoadout.drinkId, GadgetCategory.Drinks, out GearEquipmentEntry hEntry))
                ? hEntry.prefab : null;
            GameObject backPrefab = (!string.IsNullOrEmpty(botLoadout.shoesId) &&
                reg.TryFindGearByGadgetId(botLoadout.shoesId, GadgetCategory.Shoes, out GearEquipmentEntry bEntry))
                ? bEntry.prefab : null;

            playerTwo.ApplyEquippedGear(racketPrefab, headPrefab, backPrefab);
        }

        public int GetPlayerSkinIndex(PlayerType side)
        {
            return side == PlayerType.PlayerOne ? PlayerOneSkinIndex : PlayerTwoSkinIndex;
        }

        public void SetGadgetSlot(PlayerType side, GadgetCategory category, string gadgetId)
        {
            Gadgets.SetSlot(side, category, gadgetId);
            Gadgets.OnMatchStart(playerOne, playerTwo);
            hudController?.RefreshGadgetMiniRacks();
        }

        public void SetGadgetLevel(PlayerType side, int level)
        {
            Gadgets.SetLevel(side, level);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
            hudController?.RefreshGadgetMiniRacks();
        }

        public void ClearGadgets(PlayerType side)
        {
            Gadgets.ClearLoadout(side);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
            hudController?.RefreshGadgetMiniRacks();
        }

        private IEnumerator PresentationRoutine(bool announceStage)
        {
            CurrentPhase = MatchPhase.Presentation;
            if (swipeInput != null) swipeInput.InputEnabled = false;

            PlacePlayersForServe();
            cameraController?.SetGameplayView();
            if (tutorialOverlay != null && tutorialOverlay.IsTutorialRunning)
            {
                // Original PresentationTutorial: stay in Presentation while current step modal is shown;
                // clicking OkButton invokes OnStepStarted -> BeginTutorialWaitingForServe().
                yield break;
            }
            yield return new WaitForSeconds(config.presentationDelay);
            if (announceStage && CurrentStage.isBossStage)
            {
                string bossDesc = CurrentStage.rewardSkinIndex >= 0 && CurrentStage.rewardSkinIndex < CharacterSkinCatalog.LocalSkins.Length
                    ? $"击败首领解锁新角色：{CharacterSkinCatalog.LocalSkins[CurrentStage.rewardSkinIndex].chineseName}！"
                    : $"击败首领赢取 {CurrentStage.winCoins} 金币大奖！";
                hudController?.ShowBossIntroBanner(CurrentStage.opponentName, bossDesc, 1.55f);
                hudController?.ShowBanner(CurrentStage.opponentName, new Color(1f, 0.34f, 0.20f), 1.15f);
                audioManager?.PlayIntroBanner();
                yield return new WaitForSeconds(1.55f);
            }
            else
            {
                hudController?.ShowPointsToWinBanner(Score.MatchPointsToWin, 1.05f);
                string readyMsg = CurrentStage.stageNumber > 0 ? $"第 {CurrentStage.stageNumber} 关 · 准备开球！" : "准备开球！";
                hudController?.ShowBanner(readyMsg, new Color(1f, 0.85f, 0.2f), 0.7f);
                audioManager?.PlayIntroBanner();
                yield return new WaitForSeconds(1.68f);
            }

            EnterWaitingForServe();
        }

        public void BeginTutorialWaitingForServe()
        {
            if (_phaseCoroutine != null) StopCoroutine(_phaseCoroutine);
            CurrentServer = PlayerType.PlayerTwo; // Original WaitingForServeTutorial: Trainer always serves!
            shuttlecock?.HideInOutIndicator();
            EnterWaitingForServe();
        }

        public void EnterTutorialPresentation()
        {
            if (_phaseCoroutine != null) StopCoroutine(_phaseCoroutine);
            CurrentPhase = MatchPhase.Presentation;
            if (swipeInput != null) swipeInput.InputEnabled = false;
            shuttlecock?.SetTutorialPaused(false);
            shuttlecock?.HideInOutIndicator();
            CurrentServer = PlayerType.PlayerTwo;
            PlacePlayersForServe();
            cameraController?.SetGameplayView();
        }

        public void NotifyTutorialFirstSwipeTriggered()
        {
            tutorialOverlay?.OnFirstSwipeTriggered();
        }

        private void EnterWaitingForServe()
        {
            CurrentPhase = MatchPhase.WaitingForServe;
            _currentRallyShots = 0;
            hudController?.SetRallyCount(0);

            bool inTutorial = tutorialOverlay != null && tutorialOverlay.IsTutorialRunning;

            // Phase 1 disables Golden Shuttle rounds (reserved for Phase 2/3)
            IsCurrentPointGolden = false;
            shuttlecock?.SetGoldenVisual(false);
            hudController?.SetGoldenRound(false);

            PlacePlayersForServe();
            UpdateServiceZoneVisual(!inTutorial);

            ServeTimeRemaining = config.serveMaxDuration;
            Gadgets.OnNewPointStart(playerOne, playerTwo);
            if (swipeInput != null) swipeInput.InputEnabled = !(tutorialOverlay != null && tutorialOverlay.IsModalOpen);

            if (inTutorial)
                hudController?.HideServePrompt();
            else
                hudController?.SetServePrompt(CurrentServer == PlayerType.PlayerOne, ServeTimeRemaining);
            aiController?.OnWaitingForServe(CurrentServer);
            tutorialOverlay?.OnWaitingForServe(CurrentServer);
        }

        private void PlacePlayersForServe()
        {
            bool inTutorial = tutorialOverlay != null && tutorialOverlay.IsTutorialRunning;
            Vector3 p1Pos;
            Vector3 p2Pos;
            if (inTutorial)
            {
                // Original WaitingForServeTutorial: center both players cleanly so Trainer feeds straight to PlayerOne
                CurrentServer = PlayerType.PlayerTwo;
                p1Pos = new Vector3(0f, 0f, -3.0f);
                p2Pos = new Vector3(0f, 0f, 3.0f);
            }
            else
            {
                int sideSign = CurrentServeSideSign; // +1 right of P1, -1 left of P1
                Vector3 off = config.defaultServeOffset; // (0.6, 0, 3.0)
                // Server & Receiver stand diagonally opposite in badminton!
                p1Pos = new Vector3(off.x * sideSign, 0f, -off.z);
                p2Pos = new Vector3(-off.x * sideSign, 0f, off.z);
            }

            playerOne?.ResetForPoint(p1Pos, CurrentServer == PlayerType.PlayerOne);
            playerTwo?.ResetForPoint(p2Pos, CurrentServer == PlayerType.PlayerTwo);

            PlayerController server = CurrentServer == PlayerType.PlayerOne ? playerOne : playerTwo;
            if (shuttlecock != null && server != null)
            {
                shuttlecock.AttachToPlayerHand(server.serveHandTransform, CurrentServer);
            }
        }

        private void UpdateServiceZoneVisual(bool show)
        {
            if (currentServiceZoneVisual == null) return;
            currentServiceZoneVisual.gameObject.SetActive(show);
            if (!show) return;

            PlayerType targetSide = CurrentServer == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne;
            int targetSideSign = CurrentServer == PlayerType.PlayerOne ? -CurrentServeSideSign : CurrentServeSideSign;
            Bounds svc = config.GetServiceZoneBounds(targetSide, targetSideSign);
            // The original world-space canvas is authored in centimetres and lies along Z, X.
            currentServiceZoneVisual.position=new Vector3(0f,.02f,0f);
            currentServiceZoneVisual.localScale=Vector3.one;
            var root=currentServiceZoneVisual.Find("Root");
            if (!root) return;
            root.localPosition=new Vector3(svc.center.x,0f,svc.center.z);
            root.gameObject.SetActive(true);
        }

        public bool RequestPlayerShoot(PlayerController shooter, ShouldShootDetails request)
        {
            if (shooter == null) return false;

            if (CurrentPhase == MatchPhase.WaitingForServe)
            {
                if (shooter.playerType != CurrentServer) return false;
                request.isServe = true;
                bool inTutorial = tutorialOverlay != null && tutorialOverlay.IsTutorialRunning;
                int targetSideSign = inTutorial ? 0 : (CurrentServer == PlayerType.PlayerOne ? -CurrentServeSideSign : CurrentServeSideSign);
                bool ok = shooter.TryShoot(request, targetSideSign);
                if (ok)
                {
                    CurrentPhase = MatchPhase.Playing;
                    UpdateServiceZoneVisual(false);
                    hudController?.HideServePrompt();

                    // Immediately wake receiver out of ReceivingService into MovingToShuttlecock
                    PlayerController receiver = shooter == playerOne ? playerTwo : playerOne;
                    if (receiver != null && receiver.CurrentState == PlayerStateKind.ReceivingService)
                        receiver.SetState(PlayerStateKind.MovingToShuttlecock);
                }
                return ok;
            }

            if (CurrentPhase == MatchPhase.Playing)
            {
                request.isServe = false;
                return shooter.TryShoot(request, 1);
            }

            return false;
        }

        private void Update()
        {
            Gadgets.Tick(Time.deltaTime, playerOne, playerTwo, CurrentPhase == MatchPhase.Playing);

            if (CurrentPhase == MatchPhase.WaitingForServe)
            {
                bool pauseServeClock = tutorialOverlay != null && tutorialOverlay.IsServeGuideActive;
                if (!pauseServeClock)
                    ServeTimeRemaining -= Time.deltaTime;
                hudController?.SetServePrompt(CurrentServer == PlayerType.PlayerOne, Mathf.Max(0f, ServeTimeRemaining));

                if (ServeTimeRemaining <= 0f)
                {
                    // Auto-serve when serve clock hits 0 so match never stalls
                    PlayerController server = CurrentServer == PlayerType.PlayerOne ? playerOne : playerTwo;
                    float zDir = CurrentServer == PlayerType.PlayerOne ? 1f : -1f;
                    RequestPlayerShoot(server, new ShouldShootDetails
                    {
                        swipeDirection = new Vector3(0f, 0f, zDir),
                        normalizedSpeed = 0.5f,
                        isServe = true
                    });
                }
            }
        }

        private void HandleAnyPlayerHit(ShootDetails details)
        {
            _currentRallyShots++;
            if (_currentRallyShots > _stats.longestRally) _stats.longestRally = _currentRallyShots;
            hudController?.SetRallyCount(_currentRallyShots);

            Gadgets.OnPlayerHit(details.shooter, details, playerOne, playerTwo);
            tutorialOverlay?.OnPlayerHit(details);

            if (details.shooter == PlayerType.PlayerOne)
            {
                if ((details.shotType & ShotType.Smash) != 0) _stats.playerSmashes++;
                if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0) _stats.playerDropshots++;
                if (details.feedback == FeedbackMessage.Perfect || details.feedback == FeedbackMessage.Super) _stats.playerPerfects++;

                aiController?.OnOpponentHitShuttle(details);
            }

            // Audio + Camera Juice
            audioManager?.PlayShotSound(details,config.dropShotDistanceNet);
            if ((details.shotType & ShotType.Smash) != 0)
            {
                cameraController?.PunchSmash(details.isSuper ? 0.35f : 0.2f);
            }
        }

        // Opponent misses are audible, but only the local player receives a timing prompt.
        private void HandleOpponentFeedback(FeedbackMessage feedback, Vector3 worldPos)
        {
            if (feedback == FeedbackMessage.TooEarly) audioManager?.PlayMiss();
        }

        private void HandlePlayerFeedback(FeedbackMessage feedback, Vector3 worldPos)
        {
            if(feedback==FeedbackMessage.TooEarly) audioManager?.PlayMiss();
            hudController?.ShowFeedbackAtWorldPos(feedback, worldPos);
        }

        private void HandleShuttleHitFloor(bool isOut, Vector3 impactPos, PlayerType lastShooter)
        {
            if (CurrentPhase != MatchPhase.Playing) return;
            CurrentPhase = MatchPhase.PointEnded;
            tutorialOverlay?.OnPointEnded();
            if (swipeInput != null) swipeInput.InputEnabled = false;

            _stats.totalRallies++;
            audioManager?.PlayShuttleDrop();

            // Exact 1:1 original PlayingTutorialState.ShuttlecockHitFloor (verified from libil2cpp.so 0x4af8b40):
            // Judge on actual floor impact (Target.ContainsTarget or InOpponentCourt), then:
            // - If step finished -> wait 2.0s (_GoPresentation) -> NextStep() -> Presentation modal
            // - Else -> wait 1.0s (GoToStateDelayed) -> WaitingForServeTutorial (Trainer serves again)
            if (tutorialOverlay != null && tutorialOverlay.IsTutorialRunning)
            {
                CurrentServer = PlayerType.PlayerTwo;
                playerOne?.SetState(PlayerStateKind.PointEnded);
                playerTwo?.SetState(PlayerStateKind.PointEnded);
                bool stepFinished = tutorialOverlay.OnShuttleHitFloor(isOut, impactPos, lastShooter);
                if (!stepFinished)
                {
                    _phaseCoroutine = StartCoroutine(TutorialResetRallyRoutine(1.0f));
                }
                return;
            }

            // If shuttle landed OUT, the opponent of lastShooter wins the point; if IN, lastShooter wins!
            PlayerType pointWinner = isOut
                ? (lastShooter == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne)
                : lastShooter;

            CurrentServer = pointWinner;
            int prevP1 = Score.PlayerOneScore;
            int prevP2 = Score.PlayerTwoScore;
            int pointValue = 1;
            int goldenReward = (IsCurrentPointGolden && pointWinner == PlayerType.PlayerOne)
                ? GetGoldenShuttleCoinReward()
                : 0;
            if (goldenReward > 0)
            {
                _goldenBonusCoinsEarned += goldenReward;
            }
            Score.IncrementScore(pointWinner, pointValue);
            Gadgets.OnPointEnded(pointWinner, playerOne, playerTwo, isOut ? float.PositiveInfinity : Mathf.Abs(impactPos.z));

            playerOne?.SetState(PlayerStateKind.PointEnded);
            playerTwo?.SetState(PlayerStateKind.PointEnded);

            _phaseCoroutine = StartCoroutine(PointEndedRoutine(pointWinner, isOut, prevP1, prevP2, goldenReward));
        }

        private int GetGoldenShuttleCoinReward()
        {
            int chapter = CurrentStage.chapterNumber > 0 ? CurrentStage.chapterNumber : 1;
            return 60 + (chapter - 1) * 15;
        }

        private IEnumerator TutorialResetRallyRoutine(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);
            shuttlecock?.HideInOutIndicator();
            if (tutorialOverlay != null && tutorialOverlay.IsTutorialRunning && !tutorialOverlay.IsModalOpen)
            {
                tutorialOverlay.OnPrepareNextTutorialServe();
                EnterWaitingForServe();
            }
        }

        private IEnumerator PointEndedRoutine(PlayerType pointWinner, bool isOut, int prevP1, int prevP2, int goldenCoinsThisPoint)
        {
            hudController?.ShowFeedback(isOut ? FeedbackMessage.Out : FeedbackMessage.In);
            yield return new WaitForSeconds(config.lookInOutDuration);

            if (Score.IsMatchOver())
            {
                EnterMatchOver();
                yield break;
            }

            bool p1Scored = pointWinner == PlayerType.PlayerOne;

            // Exact 1:1 original PointEnded.GoToNextPoint() logic (verified from PointEnded.c lines 80-110):
            // - If Match Point: ONLY show MessageScreen -> MatchPoint (NEVER show ScoreScreen!)
            // - Else: ONLY show ScoreScreen (ShowScore 1.95s anim, flipping prev -> new score at 0.55s)
            if (Score.IsMatchPoint())
            {
                hudController?.ShowMatchPointBanner(1.25f);
                if (goldenCoinsThisPoint > 0)
                    hudController?.ShowGoldenShuttleCollectedBanner(goldenCoinsThisPoint);
                hudController?.ShowBanner("赛点时刻！", new Color(1f, 0.78f, 0.12f), config.scoreDuration * 0.85f);
                audioManager?.PlayMatchPointBanner();
                yield return new WaitForSeconds(config.scoreDuration);
            }
            else
            {
                hudController?.ShowPointScoreAnimation(prevP1, prevP2, Score.PlayerOneScore, Score.PlayerTwoScore, p1Scored, IsCurrentPointGolden, goldenCoinsThisPoint);
                string msg = p1Scored ? "我方得分！" : "对手得分";
                Color col = p1Scored ? new Color(0.25f, 0.95f, 0.45f) : new Color(1f, 0.38f, 0.32f);
                hudController?.ShowBanner(msg, col, config.scoreDuration * 0.85f);
                audioManager?.PlayScoreBanner();
                yield return new WaitForSeconds(config.scoreDuration);
            }

            CurrentPhase = MatchPhase.PrepareNextPoint;
            shuttlecock?.HideInOutIndicator();
            EnterWaitingForServe();
        }

        private void EnterMatchOver()
        {
            CurrentPhase = MatchPhase.MatchOver;
            _isRankMatchActive = false;
            tutorialOverlay?.OnMatchOver();
            if (swipeInput != null) swipeInput.InputEnabled = false;

            bool p1Won = Score.Winner == PlayerType.PlayerOne;
            playerOne?.PlayMatchResultAnim(p1Won);
            playerTwo?.PlayMatchResultAnim(!p1Won);

            cameraController?.SetEndCameraView();
            audioManager?.PlayMatchResult(p1Won);

            _stats.playerOneScore = Score.PlayerOneScore;
            _stats.playerTwoScore = Score.PlayerTwoScore;
            _stats.winner = Score.Winner;

            float durationSec = Mathf.Max(0f, Time.realtimeSinceStartup - _matchStartRealtime);
            RankMatchSetup setup = CurrentRankMatch.rank != null ? CurrentRankMatch : RankProgressionService.PrepareMatch();
            RankMatchSettlement settlement = RankProgressionService.SettleMatch(setup, p1Won, durationSec, isAbandon: false);
            matchOverUI?.ShowWithRankResult(_stats, settlement, setup);
        }
    }
}
