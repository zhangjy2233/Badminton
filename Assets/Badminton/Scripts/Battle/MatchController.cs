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
        public string[] arenaNames = new[] { "New York", "Sydney", "Tokyo" };
        public Transform currentServiceZoneVisual;

        [Header("Character Skins (11 Local Original Skins)")]
        public GameObject[] characterSkinPrefabs;
        public GameObject defaultRacketPrefab;

        [Header("UI Controllers")]
        public BattleHUDController hudController;
        public MatchOverUIController matchOverUI;
        public GadgetFeedbackUI gadgetFeedbackUI;

        public MatchPhase CurrentPhase { get; private set; } = MatchPhase.NotStarted;
        public PlayerType CurrentServer { get; private set; } = PlayerType.PlayerOne;
        public int CurrentServeSideSign => (Score.GetPlayerScore(CurrentServer) % 2 == 0) ? 1 : -1;
        public ScoreController Score { get; private set; }
        public int CurrentArenaIndex { get; private set; }
        public int PlayerOneSkinIndex { get; private set; } = 0; // Lucas
        public int PlayerTwoSkinIndex { get; private set; } = 1; // Eleanor
        public float ServeTimeRemaining { get; private set; }
        public GadgetRuntimeSystem Gadgets { get; } = new GadgetRuntimeSystem();

        private int _currentRallyShots;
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
#if UNITY_EDITOR
            int expected = CharacterSkinCatalog.LocalSkins.Length;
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
            // Ensure 3D arena root sits at z=0 so visual net (Filet) aligns 1:1 with logical net (z=0)
            if (arenas != null && arenas.Length > 0 && arenas[0] != null && arenas[0].transform.parent != null)
            {
                arenas[0].transform.parent.position = Vector3.zero;
            }
            InitializeSystems();
            SetArena(0);
            StartNewMatch();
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
                playerTwo.OnPlayerFeedback += HandlePlayerFeedback;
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
                cameraController.Initialize(playerOne != null ? playerOne.transform : null, shuttlecock != null ? shuttlecock.transform : null);
            }

            if (matchOverUI != null)
            {
                matchOverUI.OnRematchClicked += StartNewMatch;
                matchOverUI.Hide();
            }

            if (gadgetFeedbackUI == null && hudController != null)
            {
                GameObject gfObj = new GameObject("GadgetFeedbackUI", typeof(RectTransform));
                gfObj.transform.SetParent(hudController.transform, false);
                gadgetFeedbackUI = gfObj.AddComponent<GadgetFeedbackUI>();
                Font hudFont = hudController.rallyCountText != null ? hudController.rallyCountText.font
                    : (hudController.playerOneScoreText != null ? hudController.playerOneScoreText.font : null);
                gadgetFeedbackUI.Initialize(this, hudFont);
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
                playerTwo.OnPlayerFeedback -= HandlePlayerFeedback;
            }
        }

        public void StartNewMatch()
        {
            if (_phaseCoroutine != null) StopCoroutine(_phaseCoroutine);

            _stats = default;
            _currentRallyShots = 0;
            CurrentServer = PlayerType.PlayerOne;
            Score.Reset(config.matchPointsToWin);
            playerOne?.ResetFullEnergy();
            playerTwo?.ResetFullEnergy();
            Gadgets.OnMatchStart(playerOne, playerTwo);
            shuttlecock?.HideInOutIndicator();

            matchOverUI?.Hide();
            hudController?.Show();
            hudController?.SetScore(0, 0, false);
            hudController?.SetRallyCount(0);
            cameraController?.SetGameplayView();
            audioManager?.PlayMatchBGM();

            _phaseCoroutine = StartCoroutine(PresentationRoutine());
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

        public int GetPlayerSkinIndex(PlayerType side)
        {
            return side == PlayerType.PlayerOne ? PlayerOneSkinIndex : PlayerTwoSkinIndex;
        }

        public void SetGadgetSlot(PlayerType side, GadgetCategory category, string gadgetId)
        {
            Gadgets.SetSlot(side, category, gadgetId);
            Gadgets.OnMatchStart(playerOne, playerTwo);
        }

        public void SetGadgetLevel(PlayerType side, int level)
        {
            Gadgets.SetLevel(side, level);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
        }

        public void ClearGadgets(PlayerType side)
        {
            Gadgets.ClearLoadout(side);
            Gadgets.ReevaluateAll(playerOne, playerTwo);
        }

        private IEnumerator PresentationRoutine()
        {
            CurrentPhase = MatchPhase.Presentation;
            if (swipeInput != null) swipeInput.InputEnabled = false;

            PlacePlayersForServe();
            hudController?.ShowBanner("READY!", new Color(1f, 0.85f, 0.2f), 0.7f);
            audioManager?.PlayIntroBanner();

            yield return new WaitForSeconds(config.presentationDelay);
            EnterWaitingForServe();
        }

        private void EnterWaitingForServe()
        {
            CurrentPhase = MatchPhase.WaitingForServe;
            _currentRallyShots = 0;
            hudController?.SetRallyCount(0);
            PlacePlayersForServe();
            UpdateServiceZoneVisual(true);

            ServeTimeRemaining = config.serveMaxDuration;
            Gadgets.OnNewPointStart(playerOne, playerTwo);
            if (swipeInput != null) swipeInput.InputEnabled = true;

            hudController?.SetServePrompt(CurrentServer == PlayerType.PlayerOne, ServeTimeRemaining);
            aiController?.OnWaitingForServe(CurrentServer);
        }

        private void PlacePlayersForServe()
        {
            int sideSign = CurrentServeSideSign; // +1 right of P1, -1 left of P1
            Vector3 off = config.defaultServeOffset; // (0.6, 0, 3.0)

            // Server & Receiver stand diagonally opposite in badminton!
            Vector3 p1Pos = new Vector3(off.x * sideSign, 0f, -off.z);
            Vector3 p2Pos = new Vector3(-off.x * sideSign, 0f, off.z);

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
            currentServiceZoneVisual.position = new Vector3(svc.center.x, 0.025f, svc.center.z);
            currentServiceZoneVisual.localScale = new Vector3(svc.size.x, 1f, svc.size.z);
        }

        public bool RequestPlayerShoot(PlayerController shooter, ShouldShootDetails request)
        {
            if (shooter == null) return false;

            if (CurrentPhase == MatchPhase.WaitingForServe)
            {
                if (shooter.playerType != CurrentServer) return false;
                request.isServe = true;
                int targetSideSign = CurrentServer == PlayerType.PlayerOne ? -CurrentServeSideSign : CurrentServeSideSign;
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

            if (details.shooter == PlayerType.PlayerOne)
            {
                if ((details.shotType & ShotType.Smash) != 0) _stats.playerSmashes++;
                if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0) _stats.playerDropshots++;
                if (details.feedback == FeedbackMessage.Perfect || details.feedback == FeedbackMessage.Super) _stats.playerPerfects++;

                aiController?.OnOpponentHitShuttle(details);
            }

            // Audio + Camera Juice
            audioManager?.PlayShotSound(details.shotType);
            if ((details.shotType & ShotType.Smash) != 0)
            {
                cameraController?.PunchSmash(details.isSuper ? 0.35f : 0.2f);
            }
        }

        private void HandlePlayerFeedback(FeedbackMessage feedback, Vector3 worldPos)
        {
            hudController?.ShowFeedback(feedback);
        }

        private void HandleShuttleHitFloor(bool isOut, Vector3 impactPos, PlayerType lastShooter)
        {
            if (CurrentPhase != MatchPhase.Playing) return;
            CurrentPhase = MatchPhase.PointEnded;
            if (swipeInput != null) swipeInput.InputEnabled = false;

            _stats.totalRallies++;
            audioManager?.PlayShuttleDrop();

            // If shuttle landed OUT, the opponent of lastShooter wins the point; if IN, lastShooter wins!
            PlayerType pointWinner = isOut
                ? (lastShooter == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne)
                : lastShooter;

            CurrentServer = pointWinner;
            Score.IncrementScore(pointWinner);
            Gadgets.OnPointEnded(pointWinner, playerOne, playerTwo);

            playerOne?.SetState(PlayerStateKind.PointEnded);
            playerTwo?.SetState(PlayerStateKind.PointEnded);

            _phaseCoroutine = StartCoroutine(PointEndedRoutine(pointWinner, isOut));
        }

        private IEnumerator PointEndedRoutine(PlayerType pointWinner, bool isOut)
        {
            hudController?.ShowFeedback(isOut ? FeedbackMessage.Out : FeedbackMessage.In);
            yield return new WaitForSeconds(config.lookInOutDuration);

            if (Score.IsMatchOver())
            {
                EnterMatchOver();
                yield break;
            }

            string msg = pointWinner == PlayerType.PlayerOne ? "POINT!" : "OPPONENT POINT";
            Color col = pointWinner == PlayerType.PlayerOne ? new Color(0.25f, 0.95f, 0.45f) : new Color(1f, 0.38f, 0.32f);
            if (Score.IsMatchPoint())
            {
                msg = "MATCH POINT!";
                col = new Color(1f, 0.78f, 0.12f);
                audioManager?.PlayMatchPointBanner();
            }
            else
            {
                audioManager?.PlayScoreBanner();
            }

            hudController?.ShowBanner(msg, col, config.scoreDuration * 0.85f);
            yield return new WaitForSeconds(config.scoreDuration);

            CurrentPhase = MatchPhase.PrepareNextPoint;
            shuttlecock?.HideInOutIndicator();
            EnterWaitingForServe();
        }

        private void EnterMatchOver()
        {
            CurrentPhase = MatchPhase.MatchOver;
            if (swipeInput != null) swipeInput.InputEnabled = false;

            bool p1Won = Score.Winner == PlayerType.PlayerOne;
            playerOne?.PlayMatchResultAnim(p1Won);
            playerTwo?.PlayMatchResultAnim(!p1Won);

            cameraController?.SetEndCameraView();
            audioManager?.PlayMatchResult(p1Won);

            _stats.playerOneScore = Score.PlayerOneScore;
            _stats.playerTwoScore = Score.PlayerTwoScore;
            _stats.winner = Score.Winner;

            matchOverUI?.Show(_stats);
        }
    }
}
