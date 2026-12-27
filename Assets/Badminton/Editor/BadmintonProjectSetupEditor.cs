using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Badminton.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Badminton.Editor
{
    public static class BadmintonProjectSetupEditor
    {
        private const string Root = "Assets/Badminton";
        private const string MapPath = "/Users/zyb/work/抖音小游戏/Badminton/Original/Decompiled/material_shader_map.json";

        [MenuItem("Badminton/Run Full Setup Pipeline")]
        public static void RunFullSetupPipeline()
        {
            Debug.Log("[BadmintonSetup] === Starting Full Setup Pipeline ===");
            SetupURP();
            RemapAllMaterials();
            ExtractAllScenePrefabs();
            CleanMissingScriptsInPrefabs();
            PatchAllCharacterPrefabsAvatar();
            BattleConfig cfg = CreateOrUpdateBattleConfig();
            GameObject hudPrefab = CreateBattleHUDPrefab();
            GameObject matchOverPrefab = CreateMatchOverUIPrefab();
            GameObject debugPrefab = CreateDebugPanelPrefab();
            BuildBattleScene(cfg, hudPrefab, matchOverPrefab, debugPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AuditProject();
            Debug.Log("[BadmintonSetup] === Full Setup Pipeline COMPLETE ===");
        }

        [MenuItem("Badminton/1. Setup URP Pipeline")]
        public static void SetupURP()
        {
            const string urpDir = Root + "/Art/Lighting";
            EnsureFolder(urpDir);
            const string rendererPath = urpDir + "/BadmintonURPRenderer.asset";
            const string pipelinePath = urpDir + "/BadmintonURPAsset.asset";

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int prevQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(prevQuality, true);

            EditorUtility.SetDirty(urpAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[BadmintonSetup] URP Pipeline configured and assigned to GraphicsSettings & all Quality levels.");
        }

        [MenuItem("Badminton/2. Remap All Materials To URP")]
        public static void RemapAllMaterials()
        {
            Dictionary<string, string> shaderMap = LoadSimpleStringMap(MapPath);
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { Root + "/Art/Materials" });

            int remapped = 0;
            int fallback = 0;
            Shader urpSimpleLit = Shader.Find("Universal Render Pipeline/Simple Lit");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader urpPartUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader urpPartLit = Shader.Find("Universal Render Pipeline/Particles/Lit");
            Shader uiDefault = Shader.Find("UI/Default");
            Shader tmpDf = Shader.Find("TextMeshPro/Distance Field");
            Shader tmpMobile = Shader.Find("TextMeshPro/Mobile/Distance Field");
            Shader tmpSprite = Shader.Find("TextMeshPro/Sprite");
            Shader targetZone = Shader.Find("Shader Graphs/TargetZoneShader");
            Shader fireUI = Shader.Find("Shader Graphs/Fire shader UI");
            Shader flatKit = Shader.Find("FlatKit/Stylized Surface");
            Shader scrollUI = Shader.Find("Smash/UI/ScrollingImage");

            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                Shader target = null;
                if (shaderMap.TryGetValue(path, out string origName))
                {
                    target = ResolveShader(origName, urpSimpleLit, urpLit, urpUnlit, urpPartUnlit, urpPartLit, uiDefault, tmpDf, tmpMobile, tmpSprite, targetZone, fireUI, flatKit, scrollUI);
                }

                if (target == null && (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader" || mat.shader.name.Contains("Dummy") || !mat.shader.isSupported))
                {
                    string lower = Path.GetFileName(path).ToLowerInvariant();
                    if (lower.Contains("sdf") || lower.Contains("font")) target = tmpMobile ?? tmpDf ?? uiDefault;
                    else if (lower.Contains("ui") || lower.Contains("sprite")) target = uiDefault;
                    else target = urpSimpleLit ?? urpLit ?? uiDefault;
                    fallback++;
                }

                if (target == null && mat.shader != null && mat.shader.name == "Hidden/InternalErrorShader")
                {
                    target = urpSimpleLit ?? uiDefault;
                    fallback++;
                }

                if (target != null && mat.shader != target)
                {
                    // Preserve _MainTex into _BaseMap if URP shader expects _BaseMap
                    Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    Color mainCol = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    bool hadBaseMap = mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null;
                    bool hadBaseCol = mat.HasProperty("_BaseColor");
                    Color baseCol = hadBaseCol ? mat.GetColor("_BaseColor") : mainCol;

                    mat.shader = target;
                    if (!hadBaseMap && mainTex != null && mat.HasProperty("_BaseMap"))
                        mat.SetTexture("_BaseMap", mainTex);
                    if (mat.HasProperty("_BaseColor") && !hadBaseCol)
                        mat.SetColor("_BaseColor", baseCol);

                    EditorUtility.SetDirty(mat);
                    remapped++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[BadmintonSetup] Materials processed: {matGuids.Length}, remapped: {remapped}, fallback-fixed: {fallback}");
        }

        private static Shader ResolveShader(
            string origName,
            Shader urpSimpleLit, Shader urpLit, Shader urpUnlit, Shader urpPartUnlit, Shader urpPartLit,
            Shader uiDefault, Shader tmpDf, Shader tmpMobile, Shader tmpSprite,
            Shader targetZone, Shader fireUI, Shader flatKit, Shader scrollUI)
        {
            if (string.IsNullOrEmpty(origName)) return null;
            if (origName == "Universal Render Pipeline/Simple Lit") return urpSimpleLit;
            if (origName == "Universal Render Pipeline/Lit") return urpLit;
            if (origName == "Universal Render Pipeline/Unlit") return urpUnlit;
            if (origName == "Universal Render Pipeline/Particles/Unlit") return urpPartUnlit ?? urpUnlit;
            if (origName == "Universal Render Pipeline/Particles/Lit") return urpPartLit ?? urpSimpleLit;
            if (origName == "TextMeshPro/Distance Field" || origName == "TextMeshPro/Distance Field SSD") return tmpDf ?? tmpMobile;
            if (origName == "TextMeshPro/Mobile/Distance Field") return tmpMobile ?? tmpDf;
            if (origName == "TextMeshPro/Sprite") return tmpSprite ?? uiDefault;
            if (origName == "Shader Graphs/TargetZoneShader") return targetZone ?? urpUnlit;
            if (origName == "Shader Graphs/Fire shader UI") return fireUI ?? uiDefault;
            if (origName == "FlatKit/Stylized Surface") return flatKit ?? urpSimpleLit;
            if (origName == "Smash/UI/ScrollingImage") return scrollUI ?? uiDefault;
            if (origName.StartsWith("UI/") || origName.StartsWith("UI Extensions/")) return uiDefault;
            return Shader.Find(origName) ?? urpSimpleLit;
        }

        [MenuItem("Badminton/3. Extract All UI, Arena & Gameplay Prefabs")]
        public static void ExtractAllScenePrefabs()
        {
            EnsureFolder(Root + "/Prefabs/Arenas");
            EnsureFolder(Root + "/Prefabs/Gameplay");
            EnsureFolder(Root + "/Prefabs/UI/Battle");
            EnsureFolder(Root + "/Prefabs/UI/Home");

            int extractedCount = 0;

            // 1. Extract from MainScene.unity
            string mainScenePath = Root + "/Scenes/Original/MainScene.unity";
            if (File.Exists(mainScenePath))
            {
                Scene sc = EditorSceneManager.OpenScene(mainScenePath, OpenSceneMode.Single);
                GameObject[] roots = sc.GetRootGameObjects();

                // Arenas
                GameObject terrains = FindRoot(roots, "Terrains");
                if (terrains != null)
                {
                    foreach (Transform child in terrains.transform)
                    {
                        if (SaveCleanPrefab(child.gameObject, $"{Root}/Prefabs/Arenas/{SanitizeFileName(child.name)}.prefab"))
                            extractedCount++;
                    }
                }

                // Core Gameplay Visual Prefabs
                string[] gpNames = { "Shuttlecock", "ShadowShuttleCock", "TargetShuttercock", "InOutIndicator", "CurrentServiceZone", "TapToMoveIndicator", "FeedbackMessage" };
                foreach (string name in gpNames)
                {
                    GameObject go = FindRoot(roots, name);
                    if (go != null && SaveCleanPrefab(go, $"{Root}/Prefabs/Gameplay/{SanitizeFileName(go.name)}.prefab"))
                        extractedCount++;
                }

                // Battle UI Screens (standalone prefabs!)
                GameObject uiRoot = FindRoot(roots, "--- UI ---");
                if (uiRoot != null)
                {
                    foreach (Transform canvasTf in uiRoot.transform)
                    {
                        string cn = canvasTf.name;
                        if (cn.Contains("Admin")) continue;

                        if (cn == "ScreenCanvas" || cn == "TutorialCanvas")
                        {
                            foreach (Transform screenTf in canvasTf)
                            {
                                if (SaveCleanPrefab(screenTf.gameObject, $"{Root}/Prefabs/UI/Battle/{SanitizeFileName(screenTf.name)}.prefab"))
                                    extractedCount++;
                            }
                        }
                        else
                        {
                            if (SaveCleanPrefab(canvasTf.gameObject, $"{Root}/Prefabs/UI/Battle/{SanitizeFileName(cn)}.prefab"))
                                extractedCount++;
                        }
                    }
                }

                GameObject transition = FindRoot(roots, "SceneTransitionBms");
                if (transition != null && SaveCleanPrefab(transition, $"{Root}/Prefabs/UI/Common/SceneTransition.prefab"))
                    extractedCount++;
            }

            // 2. Extract from HomeScene.unity
            string homeScenePath = Root + "/Scenes/Original/HomeScene.unity";
            if (File.Exists(homeScenePath))
            {
                Scene sc = EditorSceneManager.OpenScene(homeScenePath, OpenSceneMode.Single);
                GameObject[] roots = sc.GetRootGameObjects();
                GameObject uiRoot = FindRoot(roots, "--- UI ---");
                if (uiRoot != null)
                {
                    foreach (Transform canvasTf in uiRoot.transform)
                    {
                        string cn = canvasTf.name;
                        if (cn.Contains("Admin")) continue;

                        if (cn == "HomeScreenCanvas")
                        {
                            foreach (Transform screenTf in canvasTf)
                            {
                                if (SaveCleanPrefab(screenTf.gameObject, $"{Root}/Prefabs/UI/Home/{SanitizeFileName(screenTf.name)}.prefab"))
                                    extractedCount++;
                            }
                        }
                        else if (cn == "HomeTabBar")
                        {
                            if (SaveCleanPrefab(canvasTf.gameObject, $"{Root}/Prefabs/UI/Home/HomeTabBar.prefab"))
                                extractedCount++;

                            Transform tabViews = canvasTf.Find("TabViews");
                            if (tabViews != null)
                            {
                                foreach (Transform tab in tabViews)
                                {
                                    if (SaveCleanPrefab(tab.gameObject, $"{Root}/Prefabs/UI/Home/TabView_{SanitizeFileName(tab.name)}.prefab"))
                                        extractedCount++;
                                }
                            }
                        }
                        else
                        {
                            if (SaveCleanPrefab(canvasTf.gameObject, $"{Root}/Prefabs/UI/Home/{SanitizeFileName(cn)}.prefab"))
                                extractedCount++;
                        }
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[BadmintonSetup] Extracted {extractedCount} clean standalone Arena / Gameplay / UI prefabs.");
        }

        private static bool SaveCleanPrefab(GameObject source, string dstPath)
        {
            GameObject clone = UnityEngine.Object.Instantiate(source);
            clone.name = source.name;
            StripMissingScriptsRecursive(clone);
            bool ok;
            PrefabUtility.SaveAsPrefabAsset(clone, dstPath, out ok);
            UnityEngine.Object.DestroyImmediate(clone);
            return ok;
        }

        private static void CleanMissingScriptsInPrefabs()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs" });
            int cleanedPrefabs = 0;
            int totalRemoved = 0;

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try
                {
                    GameObject contents = PrefabUtility.LoadPrefabContents(path);
                    int removed = StripMissingScriptsRecursive(contents);
                    if (removed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(contents, path);
                        cleanedPrefabs++;
                        totalRemoved += removed;
                    }
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BadmintonSetup] Skipped prefab clean {path}: {ex.Message}");
                }
            }

            Debug.Log($"[BadmintonSetup] Cleaned {totalRemoved} missing script refs across {cleanedPrefabs} prefabs.");
        }

        private static int StripMissingScriptsRecursive(GameObject go)
        {
            int count = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            foreach (Transform child in go.transform)
                count += StripMissingScriptsRecursive(child.gameObject);
            return count;
        }

        private static BattleConfig CreateOrUpdateBattleConfig()
        {
            const string path = Root + "/Data/Configs/BattleConfig.asset";
            BattleConfig cfg = AssetDatabase.LoadAssetAtPath<BattleConfig>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<BattleConfig>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        [MenuItem("Badminton/Build BattleScene Only (Fast)")]
        public static void BuildBattleSceneOnlyFast()
        {
            Debug.Log("[BadmintonSetup] === Fast Building Native Avatars, Runtime UI Prefabs & BattleScene ===");
            RemapAllMaterials();
            EnsureFolder(Root + "/Art/Animations/Avatars");
            PatchAllCharacterPrefabsAvatar();
            BattleConfig cfg = CreateOrUpdateBattleConfig();
            GameObject hudPrefab = CreateBattleHUDPrefab();
            GameObject matchOverPrefab = CreateMatchOverUIPrefab();
            GameObject debugPrefab = CreateDebugPanelPrefab();
            BuildBattleScene(cfg, hudPrefab, matchOverPrefab, debugPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AuditProject();
            Debug.Log("[BadmintonSetup] === Fast Build COMPLETE ===");
        }

        private static Avatar BuildNativeHumanoidAvatarForPrefab(GameObject srcPrefab, string savePath)
        {
            if (srcPrefab == null) return null;

            GameObject temp = UnityEngine.Object.Instantiate(srcPrefab);
            temp.name = srcPrefab.name;
            temp.transform.position = Vector3.zero;
            temp.transform.rotation = Quaternion.identity;
            temp.transform.localScale = Vector3.one;

            // Collect all transforms into SkeletonBone[]
            Transform[] allTfs = temp.GetComponentsInChildren<Transform>(true);
            var skelList = new List<SkeletonBone>(allTfs.Length);
            var nameSet = new HashSet<string>();
            foreach (Transform t in allTfs)
            {
                if (!nameSet.Add(t.name)) continue;
                skelList.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                });
            }

            // Standard Blender Auto-Rig Pro (ARP) -> Unity Humanoid mapping
            var bonePairs = new (string humanName, string boneName)[]
            {
                ("Hips", "root.x"),
                ("Spine", "spine_01.x"),
                ("Chest", "spine_02.x"),
                ("UpperChest", "spine_03.x"),
                ("Neck", "neck.x"),
                ("Head", "head.x"),
                ("LeftShoulder", "shoulder.l"),
                ("LeftUpperArm", "arm_stretch.l"),
                ("LeftLowerArm", "forearm_stretch.l"),
                ("LeftHand", "hand.l"),
                ("RightShoulder", "shoulder.r"),
                ("RightUpperArm", "arm_stretch.r"),
                ("RightLowerArm", "forearm_stretch.r"),
                ("RightHand", "hand.r"),
                ("LeftUpperLeg", "thigh_stretch.l"),
                ("LeftLowerLeg", "leg_stretch.l"),
                ("LeftFoot", "foot.l"),
                ("LeftToes", "toes_01.l"),
                ("RightUpperLeg", "thigh_stretch.r"),
                ("RightLowerLeg", "leg_stretch.r"),
                ("RightFoot", "foot.r"),
                ("RightToes", "toes_01.r")
            };

            var humanList = new List<HumanBone>();
            foreach (var pair in bonePairs)
            {
                if (!nameSet.Contains(pair.boneName)) continue;
                humanList.Add(new HumanBone
                {
                    humanName = pair.humanName,
                    boneName = pair.boneName,
                    limit = new HumanLimit { useDefaultValues = true }
                });
            }

            if (humanList.Count < 15)
            {
                UnityEngine.Object.DestroyImmediate(temp);
                return null;
            }

            HumanDescription desc = new HumanDescription
            {
                skeleton = skelList.ToArray(),
                human = humanList.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(temp, desc);
            UnityEngine.Object.DestroyImmediate(temp);

            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"[BadmintonSetup] AvatarBuilder invalid for {srcPrefab.name}; clearing avatar.");
                return null;
            }

            avatar.name = Path.GetFileNameWithoutExtension(savePath);
            Avatar existing = AssetDatabase.LoadAssetAtPath<Avatar>(savePath);
            if (existing != null) AssetDatabase.DeleteAsset(savePath);
            AssetDatabase.CreateAsset(avatar, savePath);
            return AssetDatabase.LoadAssetAtPath<Avatar>(savePath);
        }

        private static void PatchAllCharacterPrefabsAvatar()
        {
            EnsureFolder(Root + "/Art/Animations/Avatars");
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs/Characters" });
            int patched = 0;
            foreach (string g in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                try
                {
                    GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (asset == null || asset.GetComponentInChildren<Animator>(true) == null) continue;

                    string avPath = $"{Root}/Art/Animations/Avatars/{SanitizeFileName(asset.name)}_Avatar.asset";
                    Avatar rebuilt = BuildNativeHumanoidAvatarForPrefab(asset, avPath);

                    GameObject contents = PrefabUtility.LoadPrefabContents(path);
                    foreach (Animator anim in contents.GetComponentsInChildren<Animator>(true))
                    {
                        anim.avatar = rebuilt; // either valid native Avatar or null (never corrupt AssetRipper Avatar!)
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    PrefabUtility.UnloadPrefabContents(contents);
                    patched++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BadmintonSetup] Avatar patch skipped {path}: {ex.Message}");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BadmintonSetup] Rebuilt native Humanoid Avatars & patched {patched} character prefabs.");
        }

        private static Font FindGameFont()
        {
            Font sc = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/NotoSansSC-Black.ttf");
            if (sc != null) return sc;
            Font fredoka = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/FredokaOne-Regular.ttf");
            if (fredoka != null) return fredoka;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Sprite FindSpriteByName(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets(keyword + " t:Sprite", new[] { Root + "/Art/Sprites", Root + "/Art/Textures" });
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }

        private static GameObject CreateBattleHUDPrefab()
        {
            const string path = Root + "/Prefabs/UI/Battle/BattleHUD_Runtime.prefab";
            Font font = FindGameFont();
            Sprite p1Banner = FindSpriteByName("MS_bande_score_player");
            Sprite p2Banner = FindSpriteByName("MS_bande_score_enemy");

            GameObject root = new GameObject("BattleHUD_Runtime", typeof(RectTransform), typeof(BattleHUDController));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            StretchFull(rootRect);

            BattleHUDController hud = root.GetComponent<BattleHUDController>();

            // Top Scoreboard Panel
            GameObject scorePanel = CreatePanel(root.transform, "ScorePanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -85), new Vector2(520, 110), new Color(0.08f, 0.12f, 0.22f, 0.82f));
            if (p1Banner != null)
            {
                GameObject b1 = CreatePanel(scorePanel.transform, "P1Bg", new Vector2(0, 0), new Vector2(0.48f, 1), Vector2.zero, Vector2.zero, Color.white);
                b1.GetComponent<Image>().sprite = p1Banner;
                b1.GetComponent<Image>().preserveAspect = false;
            }
            if (p2Banner != null)
            {
                GameObject b2 = CreatePanel(scorePanel.transform, "P2Bg", new Vector2(0.52f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, Color.white);
                b2.GetComponent<Image>().sprite = p2Banner;
                b2.GetComponent<Image>().preserveAspect = false;
            }

            CreateUIText(scorePanel.transform, "P1Label", "YOU", font, 24, Color.white, new Vector2(-150, 26), new Vector2(180, 36));
            hud.playerOneScoreText = CreateUIText(scorePanel.transform, "P1Score", "0", font, 52, Color.white, new Vector2(-150, -16), new Vector2(120, 66));
            CreateUIText(scorePanel.transform, "Colon", ":", font, 46, Color.white, new Vector2(0, -12), new Vector2(40, 60));
            CreateUIText(scorePanel.transform, "P2Label", "BOT", font, 24, Color.white, new Vector2(150, 26), new Vector2(180, 36));
            hud.playerTwoScoreText = CreateUIText(scorePanel.transform, "P2Score", "0", font, 52, Color.white, new Vector2(150, -16), new Vector2(120, 66));

            // Match Point Badge
            GameObject mpBadge = CreatePanel(scorePanel.transform, "MatchPointBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, -28), new Vector2(220, 38), new Color(0.95f, 0.62f, 0.08f, 0.95f));
            CreateUIText(mpBadge.transform, "Text", "MATCH POINT", font, 22, Color.white, Vector2.zero, new Vector2(210, 34));
            mpBadge.SetActive(false);
            hud.matchPointBadge = mpBadge;

            // Rally Counter
            hud.rallyCountText = CreateUIText(root.transform, "RallyText", "", font, 30, new Color(1f, 0.92f, 0.45f), new Vector2(0, -190), new Vector2(300, 44));
            AnchorTopCenter(hud.rallyCountText.rectTransform, new Vector2(0, -185), new Vector2(300, 44));

            // Energy Bars (P1 bottom, P2 top under score)
            hud.playerOneEnergyFill = CreateEnergyBar(root.transform, "P1EnergyBar", new Vector2(0.5f, 0f), new Vector2(0, 55), new Vector2(380, 24), "STAMINA", font);
            hud.playerTwoEnergyFill = CreateEnergyBar(root.transform, "P2EnergyBar", new Vector2(0.5f, 1f), new Vector2(0, -155), new Vector2(260, 14), "", font);

            // Serve Prompt
            GameObject serveRoot = CreatePanel(root.transform, "ServePrompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(460, 64), new Color(0f, 0f, 0f, 0.55f));
            hud.servePromptRoot = serveRoot;
            hud.servePromptText = CreateUIText(serveRoot.transform, "ServeText", "向上滑动发球", font, 28, Color.white, Vector2.zero, new Vector2(440, 56));

            // Hit Feedback Popup
            hud.feedbackText = CreateUIText(root.transform, "FeedbackText", "PERFECT!", font, 56, Color.yellow, new Vector2(0, 140), new Vector2(640, 96));
            hud.feedbackText.gameObject.SetActive(false);

            // Center Point Banner
            GameObject bannerObj = CreatePanel(root.transform, "CenterBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(760, 130), new Color(0.05f, 0.08f, 0.16f, 0.85f));
            hud.bannerGroup = bannerObj.AddComponent<CanvasGroup>();
            hud.bannerText = CreateUIText(bannerObj.transform, "BannerText", "POINT!", font, 60, Color.white, Vector2.zero, new Vector2(720, 110));
            bannerObj.SetActive(false);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static Image CreateEnergyBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string label, Font font)
        {
            GameObject bg = CreatePanel(parent, name, anchor, anchor, pos, size, new Color(0.1f, 0.12f, 0.18f, 0.85f));
            GameObject fillObj = CreatePanel(bg.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6, -6), new Color(0.24f, 0.88f, 0.44f, 1f));
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            if (!string.IsNullOrEmpty(label))
            {
                CreateUIText(bg.transform, "Label", label, font, 16, Color.white, new Vector2(0, 22), new Vector2(180, 24));
            }
            return fillImg;
        }

        private static GameObject CreateMatchOverUIPrefab()
        {
            const string path = Root + "/Prefabs/UI/Battle/MatchOverUI_Runtime.prefab";
            Font font = FindGameFont();

            GameObject root = new GameObject("MatchOverUI_Runtime", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(MatchOverUIController));
            StretchFull(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.12f, 0.78f);

            MatchOverUIController ctrl = root.GetComponent<MatchOverUIController>();
            ctrl.rootGroup = root.GetComponent<CanvasGroup>();

            GameObject card = CreatePanel(root.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 620), new Color(0.12f, 0.17f, 0.28f, 0.96f));
            ctrl.panelRect = card.GetComponent<RectTransform>();

            ctrl.titleText = CreateUIText(card.transform, "Title", "VICTORY!", font, 68, new Color(1f, 0.84f, 0.18f), new Vector2(0, 200), new Vector2(620, 100));
            ctrl.finalScoreText = CreateUIText(card.transform, "FinalScore", "5  -  2", font, 60, Color.white, new Vector2(0, 90), new Vector2(400, 84));
            ctrl.statsSummaryText = CreateUIText(card.transform, "StatsSummary", "", font, 26, new Color(0.85f, 0.9f, 1f), new Vector2(0, -35), new Vector2(600, 140));

            GameObject btnObj = CreateButton(card.transform, "RematchButton", "再来一局 / REMATCH", font, 32, new Vector2(0, -200), new Vector2(440, 92), new Color(0.18f, 0.76f, 0.36f, 1f));
            ctrl.rematchButton = btnObj.GetComponent<Button>();

            root.SetActive(false);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateDebugPanelPrefab()
        {
            const string path = Root + "/Prefabs/UI/Battle/BattleDebugPanel.prefab";
            Font font = FindGameFont();

            GameObject root = new GameObject("BattleDebugPanel", typeof(RectTransform), typeof(BattleDebugPanel));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-20, -24);
            rt.sizeDelta = new Vector2(260, 260);

            BattleDebugPanel dbg = root.GetComponent<BattleDebugPanel>();

            GameObject toggleBtn = CreateButton(root.transform, "ToggleBtn", "调试", font, 22, new Vector2(-50, -28), new Vector2(100, 48), new Color(0.16f, 0.22f, 0.34f, 0.88f));
            RectTransform tr = toggleBtn.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(1, 1);
            tr.anchorMax = new Vector2(1, 1);
            tr.anchoredPosition = new Vector2(-52, -26);
            dbg.toggleButton = toggleBtn.GetComponent<Button>();

            GameObject panel = CreatePanel(root.transform, "Content", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-130, -165), new Vector2(250, 210), new Color(0.08f, 0.11f, 0.19f, 0.9f));
            dbg.contentRoot = panel;

            GameObject arenaBtn = CreateButton(panel.transform, "ArenaBtn", "球场: New York", font, 22, new Vector2(0, 62), new Vector2(220, 50), new Color(0.22f, 0.45f, 0.78f, 1f));
            dbg.arenaNextButton = arenaBtn.GetComponent<Button>();
            dbg.arenaLabel = arenaBtn.GetComponentInChildren<Text>();

            GameObject diffBtn = CreateButton(panel.transform, "DiffBtn", "AI: Normal", font, 22, new Vector2(0, 0), new Vector2(220, 50), new Color(0.55f, 0.35f, 0.75f, 1f));
            dbg.difficultyNextButton = diffBtn.GetComponent<Button>();
            dbg.difficultyLabel = diffBtn.GetComponentInChildren<Text>();

            GameObject restartBtn = CreateButton(panel.transform, "RestartBtn", "重新开局", font, 22, new Vector2(0, -62), new Vector2(220, 50), new Color(0.82f, 0.32f, 0.26f, 1f));
            dbg.restartButton = restartBtn.GetComponent<Button>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildBattleScene(BattleConfig cfg, GameObject hudPrefab, GameObject matchOverPrefab, GameObject debugPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Directional Light & Ambient
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.97f, 0.92f);
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.78f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.65f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.32f, 0.38f);

            // 2. Main Camera (Exact CM v6 framing)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.16f, 0.28f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            BattleCameraController camCtrl = camGo.AddComponent<BattleCameraController>();
            camGo.transform.position = camCtrl.gameplayBasePosition;
            camGo.transform.rotation = Quaternion.Euler(camCtrl.gameplayBaseEuler);

            // 3. Arenas Container (Aligned at z = 0 so Filet.asset net matches logical net at z = 0)
            GameObject terrainsRoot = new GameObject("Terrains");
            terrainsRoot.transform.position = Vector3.zero;
            string[] arenaPrefabPaths =
            {
                Root + "/Prefabs/Arenas/Deco_Back New York.prefab",
                Root + "/Prefabs/Arenas/Deco_Back Sydney.prefab",
                Root + "/Prefabs/Arenas/Deco_Back Tokyo.prefab"
            };
            List<GameObject> arenaInstances = new List<GameObject>();
            for (int i = 0; i < arenaPrefabPaths.Length; i++)
            {
                GameObject ap = AssetDatabase.LoadAssetAtPath<GameObject>(arenaPrefabPaths[i]);
                if (ap != null)
                {
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(ap);
                    inst.transform.SetParent(terrainsRoot.transform, false);
                    inst.SetActive(i == 0);
                    arenaInstances.Add(inst);
                }
            }

            // 4. Characters (Original Lucas & Eleanor + AnimatorCharacter New.controller)
            RuntimeAnimatorController playerAnimCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "/Art/Animations/AnimatorCharacter New.controller");
            GameObject p1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/Players/Lucas/Lucas_Renderer.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/Players/1_Common/1_Player_Renderer.prefab");
            GameObject p2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/Players/Eleanor/Eleanor_Renderer.prefab")
                ?? p1Prefab;
            GameObject racketPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/Raquettes/DefaultRacket/Raquette base.prefab");

            PlayerController p1 = CreatePlayerEntity("PlayerOne", PlayerType.PlayerOne, new Vector3(0.6f, 0f, -3.0f), p1Prefab, racketPrefab, playerAnimCtrl);
            PlayerController p2 = CreatePlayerEntity("PlayerTwo_AI", PlayerType.PlayerTwo, new Vector3(-0.6f, 0f, 3.0f), p2Prefab, racketPrefab, playerAnimCtrl);
            BadmintonAIController aiCtrl = p2.gameObject.AddComponent<BadmintonAIController>();

            // 5. Shuttlecock + Court Visual Helpers
            GameObject shuttleGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/Shuttlecock.prefab", "Shuttlecock");
            shuttleGo.transform.position = new Vector3(0f, 1.2f, -2.5f);
            ShuttlecockController shuttleCtrl = shuttleGo.AddComponent<ShuttlecockController>();
            shuttleCtrl.config = cfg;
            shuttleCtrl.shuttleVisual = shuttleGo.transform.Find("Volant") ?? shuttleGo.transform;
            Transform hitCircleTf = shuttleGo.transform.Find("HitCircle");
            if (hitCircleTf != null) shuttleCtrl.hitCircleObject = hitCircleTf.gameObject;

            TrailRenderer tr = shuttleGo.GetComponentInChildren<TrailRenderer>();
            if (tr == null)
            {
                tr = shuttleGo.AddComponent<TrailRenderer>();
                tr.time = 0.22f;
                tr.startWidth = 0.09f;
                tr.endWidth = 0.01f;
                Material trailMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                trailMat.color = new Color(1f, 0.96f, 0.8f, 0.7f);
                AssetDatabase.CreateAsset(trailMat, Root + "/Art/Materials/ShuttleTrail_Runtime.mat");
                tr.sharedMaterial = trailMat;
            }
            shuttleCtrl.trailRenderer = tr;

            GameObject shadowGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/ShadowShuttleCock.prefab", "ShadowShuttleCock");
            shuttleCtrl.shadowTransform = shadowGo.transform;

            GameObject targetGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/TargetShuttercock.prefab", "TargetShuttercock");
            shuttleCtrl.targetIndicator = targetGo.transform;

            GameObject inOutGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/InOutIndicator.prefab", "InOutIndicator");
            shuttleCtrl.inOutIndicatorTransform = inOutGo.transform;
            Transform inTf = inOutGo.transform.Find("Root/In");
            Transform outTf = inOutGo.transform.Find("Root/Out");
            if (inTf != null) shuttleCtrl.inIndicatorRoot = inTf.gameObject;
            if (outTf != null) shuttleCtrl.outIndicatorRoot = outTf.gameObject;

            GameObject svcZoneGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/CurrentServiceZone.prefab", "CurrentServiceZone");
            GameObject tapGo = InstantiateOrCreate(Root + "/Prefabs/Gameplay/TapToMoveIndicator.prefab", "TapToMoveIndicator");

            // 6. Audio Manager wired to real extracted .ogg clips
            GameObject audioGo = new GameObject("BattleAudioManager");
            BattleAudioManager audioMgr = audioGo.AddComponent<BattleAudioManager>();
            audioMgr.bgmClip = LoadAudio("Audio/BGM/Main Theme Loop.ogg");
            audioMgr.hitClip = LoadAudio("Audio/SFX/hit_1.ogg");
            audioMgr.hitAltClip = LoadAudio("Audio/SFX/Hit_3_Badminton_Sound.ogg");
            audioMgr.smashClip = LoadAudio("Audio/SFX/smash_hit_1.ogg");
            audioMgr.dropShotClip = LoadAudio("Audio/SFX/Dropshot_2_Badminton_Sound.ogg");
            audioMgr.whooshClip = LoadAudio("Audio/SFX/PSE_ATHM_FX_One_Shot_Badminton_Racket_Whoosh_04.ogg");
            audioMgr.ballDropClip = LoadAudio("Audio/SFX/PSE_ATHM_FX_One_Shot_Badminton_Ball_Drop.ogg");
            audioMgr.introBannerClip = LoadAudio("Audio/SFX/SFX_UI_IntroBanner.ogg");
            audioMgr.scoreBannerClip = LoadAudio("Audio/SFX/SFX_UI_ScoreBanner.ogg");
            audioMgr.matchPointClip = LoadAudio("Audio/SFX/SFX_UI_MatchPointBanner.ogg");
            audioMgr.victoryClip = LoadAudio("Audio/SFX/SFX_UI_Victory.ogg");
            audioMgr.defeatClip = LoadAudio("Audio/SFX/SFX_UI_Defeat.ogg");
            audioMgr.uiClickClip = LoadAudio("Audio/SFX/SFX_UI_Click.ogg");

            // 7. MatchController & SwipeInputController
            GameObject controllerGo = new GameObject("BattleMatchSystem");
            MatchController mc = controllerGo.AddComponent<MatchController>();
            SwipeInputController swipeCtrl = controllerGo.AddComponent<SwipeInputController>();

            mc.config = cfg;
            mc.playerOne = p1;
            mc.playerTwo = p2;
            mc.shuttlecock = shuttleCtrl;
            mc.swipeInput = swipeCtrl;
            mc.aiController = aiCtrl;
            mc.cameraController = camCtrl;
            mc.audioManager = audioMgr;
            mc.arenas = arenaInstances.ToArray();
            mc.currentServiceZoneVisual = svcZoneGo.transform;

            swipeCtrl.config = cfg;
            swipeCtrl.matchController = mc;
            swipeCtrl.humanPlayer = p1;
            swipeCtrl.mainCamera = cam;
            swipeCtrl.tapToMoveIndicator = tapGo.transform;

            // 8. Battle UI Canvas (1080x1920 Portrait) + Standalone UI Prefabs + EventSystem
            GameObject canvasGo = new GameObject("BattleUICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            if (hudPrefab != null)
            {
                GameObject hudInst = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvasGo.transform);
                mc.hudController = hudInst.GetComponent<BattleHUDController>();
            }
            if (matchOverPrefab != null)
            {
                GameObject moInst = (GameObject)PrefabUtility.InstantiatePrefab(matchOverPrefab, canvasGo.transform);
                mc.matchOverUI = moInst.GetComponent<MatchOverUIController>();
            }
            if (debugPrefab != null)
            {
                GameObject dbgInst = (GameObject)PrefabUtility.InstantiatePrefab(debugPrefab, canvasGo.transform);
                BattleDebugPanel dbg = dbgInst.GetComponent<BattleDebugPanel>();
                if (dbg != null) dbg.matchController = mc;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Save BattleScene.unity and set as Build Scene #0
            const string battleScenePath = Root + "/Scenes/BattleScene.unity";
            EditorSceneManager.SaveScene(scene, battleScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(battleScenePath, true) };
            Debug.Log("[BadmintonSetup] Saved playable 1:1 scene -> " + battleScenePath);
        }

        private static PlayerController CreatePlayerEntity(string name, PlayerType type, Vector3 pos, GameObject charPrefab, GameObject racketPrefab, RuntimeAnimatorController animCtrl)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, type == PlayerType.PlayerOne ? 0f : 180f, 0f);
            PlayerController pc = root.AddComponent<PlayerController>();
            pc.playerType = type;

            if (charPrefab != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab, root.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                Animator anim = model.GetComponentInChildren<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                if (animCtrl != null) anim.runtimeAnimatorController = animCtrl;
                anim.applyRootMotion = false;
                pc.animator = anim;

                // Ensure racket is mounted if RacketSlot is empty
                Transform racketSlot = FindChildRecursive(model.transform, "RacketSlot");
                if (racketSlot != null && racketSlot.childCount == 0 && racketPrefab != null)
                {
                    GameObject rInst = (GameObject)PrefabUtility.InstantiatePrefab(racketPrefab, racketSlot);
                    rInst.transform.localPosition = Vector3.zero;
                    rInst.transform.localRotation = Quaternion.identity;
                }
            }
            return pc;
        }

        private static GameObject InstantiateOrCreate(string prefabPath, string fallbackName)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (p != null) return (GameObject)PrefabUtility.InstantiatePrefab(p);
            return new GameObject(fallbackName);
        }

        private static AudioClip LoadAudio(string rel)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/" + rel);
        }

        [MenuItem("Badminton/4. Audit Project Health")]
        public static void AuditProject()
        {
            string[] mats = AssetDatabase.FindAssets("t:Material", new[] { Root + "/Art/Materials" });
            int brokenMats = 0;
            foreach (string g in mats)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m != null && (m.shader == null || m.shader.name == "Hidden/InternalErrorShader"))
                    brokenMats++;
            }

            string[] uiPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs/UI" });
            string[] arenaPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs/Arenas" });
            string[] gpPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs/Gameplay" });

            Scene battleScene = EditorSceneManager.OpenScene(Root + "/Scenes/BattleScene.unity", OpenSceneMode.Single);
            int missingInBattle = 0;
            foreach (GameObject go in battleScene.GetRootGameObjects())
                missingInBattle += CountMissingScriptsRecursive(go);

            Debug.Log($"[BadmintonAudit] Materials={mats.Length} (Broken/Pink={brokenMats}) | UI Prefabs={uiPrefabs.Length} | Arena Prefabs={arenaPrefabs.Length} | Gameplay Prefabs={gpPrefabs.Length} | BattleScene MissingScripts={missingInBattle}");
        }

        private static int CountMissingScriptsRecursive(GameObject go)
        {
            int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            foreach (Transform ch in go.transform)
                c += CountMissingScriptsRecursive(ch.gameObject);
            return c;
        }

        private static GameObject FindRoot(GameObject[] roots, string name)
        {
            foreach (GameObject go in roots)
                if (go.name == name) return go;
            return null;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindChildRecursive(root.GetChild(i), targetName);
                if (f != null) return f;
            }
            return null;
        }

        private static string SanitizeFileName(string raw)
        {
            return Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_\- ]+", "_");
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static Dictionary<string, string> LoadSimpleStringMap(string jsonPath)
        {
            var dict = new Dictionary<string, string>();
            if (!File.Exists(jsonPath)) return dict;
            string txt = File.ReadAllText(jsonPath);
            foreach (Match m in Regex.Matches(txt, "\"([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
                dict[m.Groups[1].Value] = m.Groups[2].Value;
            return dict;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AnchorTopCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color col)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            return go;
        }

        private static Text CreateUIText(Transform parent, string name, string text, Font font, int fontSize, Color col, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text t = go.GetComponent<Text>();
            t.text = text;
            if (font != null) t.font = font;
            t.fontSize = fontSize;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Font font, int fontSize, Vector2 pos, Vector2 size, Color bgCol)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bgCol;
            CreateUIText(go.transform, "Label", label, font, fontSize, Color.white, Vector2.zero, size - new Vector2(12, 8));
            return go;
        }
    }
}
