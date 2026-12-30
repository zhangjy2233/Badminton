using System;
using System.Collections.Generic;
using System.IO;
using Badminton.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Bake the unmarked 9:16 artwork onto the floor and back wall. All venues share
// the same playing surface mesh, analytic white lines and physical net.
public static class YMArenaBuilder
{
    const string BattleScene = "Assets/Badminton/Scenes/BattleScene.unity";
    const string CourtPath = "Assets/YM_Common/CourtLines/YM_CourtLines.prefab";
    const string NetPath = "Assets/YM_Common/Net/";
    const string NetPrefab = NetPath + "YM_Net.prefab";
    const string ArenaRoot = "Assets/YM_Scene/";

    // Place the fold where the floor in the approved artwork meets the scenery.
    // Values are in meters from the net. Streets and plazas can extend farther back.
    static readonly float[] Depths = { 8.3f, 9.4f, 12.8f, 10.2f, 9.1f, 10.8f, 10.4f, 13.5f, 12.8f, 8.4f, 9.3f };
    static string Id(int index) => $"YM_Scene_{index + 1:00}";
    static string Folder(int index) => ArenaRoot + Id(index) + "/";
    static string PathOf(int index) => Folder(index) + Id(index) + ".prefab";

    static T Require<T>(string path) where T : Object
    {
        var data = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!data) throw new InvalidOperationException("Missing arena asset: " + path);
        return data;
    }

    static Texture2D ImportPlate(int index)
    {
        string path = Folder(index) + "Tex/" + Id(index) + "_Tex_001.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new FileNotFoundException(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.wrapMode = TextureWrapMode.Mirror;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return Require<Texture2D>(path);
    }

    static Material MaterialAt(string path, Shader shader, Texture plate = null)
    {
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Invalid arena shader for " + path);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        if (plate) mat.SetTexture("_BaseMap", plate);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Part(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        if (!prefab) throw new InvalidOperationException("Could not save " + path);
        return prefab;
    }

    static GameObject MakeNet(Scene scene)
    {
        var root = new GameObject("YM_Net");
        SceneManager.MoveGameObjectToScene(root, scene);
        for (int n = 1; n <= 2; n++)
        {
            var mesh = Require<Mesh>(NetPath + $"MD/YM_Net_MD_{n:000}.asset");
            var shader = Require<Shader>(NetPath + $"YM_Net_Shader_{n:000}.shader");
            var material = MaterialAt(NetPath + $"Mat/YM_Net_Mat_{n:000}.mat", shader);
            Part(root.transform, n == 1 ? "Posts and tape" : "Net", mesh, material);
        }
        return SavePrefab(root, NetPrefab);
    }

    static Mesh MakeSurround(int index, Bounds court)
    {
        string name = Id(index) + "_MD_001";
        string path = Folder(index) + "MD/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        else mesh.Clear(false);

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        void Strip(float x0, float x1, float z0, float z1, float height = 0)
        {
            int k = vertices.Count;
            vertices.Add(new Vector3(x0, 0, z0));
            vertices.Add(new Vector3(x0, height, z1));
            vertices.Add(new Vector3(x1, height, z1));
            vertices.Add(new Vector3(x1, 0, z0));
            triangles.AddRange(new[] { k, k+1, k+2, k, k+2, k+3 });
        }

        // Meet the bounds of the shared court, never layer two floors at y=0.
        float back = Depths[index];
        const float width = 64;
        Strip(-width, court.min.x, court.min.z, court.max.z);
        Strip(court.max.x, width, court.min.z, court.max.z);
        Strip(-width, width, -24, court.min.z);
        Strip(-width, width, court.max.z, back);
        Strip(-width, width, back, back, 36);
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.uv = new Vector2[vertices.Count];
        mesh.RecalculateNormals();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void Bake(Scene scene, int i, GameObject court, GameObject net, Shader shader)
    {
        var mat = MaterialAt(Folder(i) + "Mat/" + Id(i) + "_Mat_001.mat", shader, ImportPlate(i));
        var root = new GameObject(Id(i));
        SceneManager.MoveGameObjectToScene(root, scene);
        var surface = (GameObject)PrefabUtility.InstantiatePrefab(court, root.transform);
        var renderer = surface.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        var floor = surface.GetComponent<MeshFilter>().sharedMesh;
        Part(root.transform, "Surround", MakeSurround(i, floor.bounds), mat);
        PrefabUtility.InstantiatePrefab(net, root.transform);
        SavePrefab(root, PathOf(i));
    }

    public static GameObject[] InstantiateArenas(Transform parent)
    {
        var arenas = new GameObject[StageProgressionCatalog.ArenaCount];
        for (int i = 0; i < arenas.Length; i++)
        {
            var asset = Require<GameObject>(PathOf(i));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.SetActive(i == 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            arenas[i] = instance;
        }
        return arenas;
    }

    [MenuItem("Badminton/Art/Rebuild YM Arenas")]
    public static void Rebuild()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var court = Require<GameObject>(CourtPath);
        var shader = Require<Shader>("Assets/YM_Common/CourtLines/YM_CourtLines.shader");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var net = MakeNet(scene);
            for (int i = 0; i < StageProgressionCatalog.ArenaCount; i++)
                Bake(scene, i, court, net, shader);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        var battle = EditorSceneManager.OpenScene(BattleScene);
        var match = Object.FindObjectOfType<MatchController>();
        var parent = GameObject.Find("Terrains").transform;
        // Rebaking the artwork should not change scene file IDs or reset
        // references to an existing lineup of connected prefab instances.
        bool connected = match.arenas != null && match.arenas.Length == StageProgressionCatalog.ArenaCount;
        for (int i = 0; connected && i < match.arenas.Length; ++i)
        {
            var arena = match.arenas[i];
            connected = arena && arena.transform.parent == parent
                && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(arena) == PathOf(i);
        }
        if (connected)
        {
            Validate();
            return;
        }
        foreach (var old in match.arenas ?? Array.Empty<GameObject>())
        {
            if (old && old.transform.parent == parent) Object.DestroyImmediate(old);
        }
        match.arenas = InstantiateArenas(parent);
        EditorUtility.SetDirty(match);
        EditorSceneManager.MarkSceneDirty(battle);
        if (!EditorSceneManager.SaveScene(battle)) throw new InvalidOperationException(BattleScene);
        Debug.Log("[YM] Saved " + match.arenas.Length + " arena instances");
        Validate();
    }

    [MenuItem("Badminton/Art/Validate YM Arenas")]
    public static void Validate()
    {
        var scene = SceneManager.GetSceneByPath(BattleScene);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(BattleScene, OpenSceneMode.Additive);
        try
        {
            MatchController match = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.TryGetComponent(out match)) break;
            if (!match || match.arenas == null || match.arenas.Length != StageProgressionCatalog.ArenaCount)
                throw new InvalidOperationException("Missing YM arenas in BattleScene");
            var court = Require<GameObject>(CourtPath).GetComponent<MeshFilter>().sharedMesh;
            var netPrefab = Require<GameObject>(NetPrefab);
            for (int n = 1; n <= 2; ++n)
            {
                var part = netPrefab.transform.GetChild(n - 1);
                var mat = Require<Material>(NetPath + $"Mat/YM_Net_Mat_{n:000}.mat");
                if (part.GetComponent<MeshFilter>().sharedMesh != Require<Mesh>(NetPath + $"MD/YM_Net_MD_{n:000}.asset")
                    || part.GetComponent<MeshRenderer>().sharedMaterial != mat
                    || mat.shader != Require<Shader>(NetPath + $"YM_Net_Shader_{n:000}.shader"))
                    throw new InvalidOperationException("Invalid shared net part " + n);
            }
            var deps = new HashSet<string>();
            for (int i = 0; i < match.arenas.Length; i++)
            {
                var arena = match.arenas[i];
                if (!arena || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(arena) != PathOf(i)
                    || arena.name != Id(i) || arena.activeSelf != (i == 0) || arena.transform.position != Vector3.zero
                    || arena.transform.rotation != Quaternion.identity || arena.transform.lossyScale != Vector3.one)
                    throw new InvalidOperationException("Invalid arena slot " + Id(i));
                var surface = arena.transform.Find("YM_CourtLines");
                var net = arena.transform.Find("YM_Net");
                var surround = arena.transform.Find("Surround");
                if (!net || !surface || !surround || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(net.gameObject) != NetPrefab
                    || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(surface.gameObject) != CourtPath
                    || !court || surface.GetComponent<MeshFilter>().sharedMesh != court
                    || surround.GetComponent<MeshFilter>().sharedMesh != Require<Mesh>(Folder(i) + "MD/" + Id(i) + "_MD_001.asset"))
                    throw new InvalidOperationException("Missing shared court or net on " + Id(i));
                var mat = surface.GetComponent<MeshRenderer>().sharedMaterial;
                if (mat != Require<Material>(Folder(i) + "Mat/" + Id(i) + "_Mat_001.mat")
                    || !mat.shader || mat.shader.name != "YM/CourtLines" || mat != surround.GetComponent<MeshRenderer>().sharedMaterial
                    || mat.GetTexture("_BaseMap") != Require<Texture2D>(Folder(i) + "Tex/" + Id(i) + "_Tex_001.png"))
                    throw new InvalidOperationException("Invalid projected artwork on " + Id(i));
                foreach (var path in AssetDatabase.GetDependencies(PathOf(i)))
                {
                    if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                    if (!path.StartsWith(Folder(i), StringComparison.Ordinal) && !path.StartsWith("Assets/YM_Common/", StringComparison.Ordinal))
                        throw new InvalidOperationException(Id(i) + " references an external asset " + path);
                    deps.Add(path);
                }
            }
            for (int n = 1; n <= 100; n++)
            {
                var stage = StageProgressionCatalog.GetStage(n, match.arenas.Length);
                int chapter = ((n - 1) % 50) / 5;
                int expected = n % 5 == 0 ? 9 : (chapter == 9 ? 10 : chapter);
                if (stage.arenaIndex != expected || !stage.stageTitle.Contains(StageProgressionCatalog.ArenaName(expected)))
                    throw new InvalidOperationException("Wrong arena or name at stage " + n);
            }
            Debug.Log($"[YM] PASS: 11 prefabs, {deps.Count} local dependencies, common geometry, artwork, stage routing 1-100");
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
