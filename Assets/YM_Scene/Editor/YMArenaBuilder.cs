using System;
using System.Collections.Generic;
using System.Linq;
using Badminton.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Assemble the 11 imported 3D environments with the shared court and net.
// Reuse existing prefab GUIDs so stage routing and scene overrides survive a rebuild.
public static class YMArenaBuilder
{
    const string BattleScene = "Assets/Badminton/Scenes/BattleScene.unity";
    const string CourtPath = "Assets/YM_Common/CourtLines/YM_CourtLines.prefab";
    const string NetPath = "Assets/YM_Common/Net/";
    const string NetPrefab = NetPath + "YM_Net.prefab";
    const string ArenaRoot = "Assets/YM_Scene/";

    // Physical ground limits. The canal and river start beyond the stone or steel rail.
    static readonly float[] Depths = { 14, 18, 82, 9.6f, 15, 34, 70, 72, 14, 16, 56 };
    static readonly int[] Floors = { 0xEDAE63,0x8E9EAE,0xD8BC9E,0xA9B3B4,0xF6A95B,0x70B98C,
                                     0x745872,0xCFAD92,0x60739C,0x5059AA,0x91B7D9 };

    static Color RGB(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static string Model(int i) => Folder(i)+"MD/"+Id(i)+".ymvenue";
    static string Id(int index) => $"YM_Scene_{index + 1:00}";
    static string Folder(int index) => ArenaRoot + Id(index) + "/";
    static string PathOf(int index) => Folder(index) + Id(index) + ".prefab";

    static T Require<T>(string path) where T : Object
    {
        var data = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!data) throw new InvalidOperationException("Missing arena asset: " + path);
        return data;
    }

    static Material MaterialAt(string path, Shader shader, Texture illumination = null)
    {
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Invalid arena shader for " + path + " " +
                (shader ? string.Join(", ", ShaderUtil.GetShaderMessages(shader).Select(m=>m.message)) : "missing"));
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        if (illumination) mat.SetTexture("_BaseMap", illumination);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Transform Part(Transform parent, string name, Mesh mesh, Material mat)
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
        return go.transform;
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        if (!prefab) throw new InvalidOperationException("Could not save " + path);
        return prefab;
    }

    const string WaterMat="Assets/YM_Common/YM_Water.mat";
    const string ReflectedMat="Assets/YM_Common/YM_Reflection.mat";

    const string SkyFolder = "Assets/YM_Common/Sky/";
    // Each venue frames the painting around its own landmarks. The two
    // enclosed halls deliberately clear the previous camera override.
    static readonly (string art, float angle, float horizon, float pitch)[] Skies =
    {
        ("Clear",     -8, .130f, 1.29f), // gym windows
        ("Clear",    -16, .094f, 1.18f),
        ("Autumn",    19, .148f, 1.27f),
        ("Clear",     23, .107f, 1.16f),
        (null,         0, 0,     0),
        ("Clear",    -19, .081f, 1.12f),
        ("Twilight",-4.8f,.210f, 1.29f),
        ("Autumn",    -7, .122f, 1.18f),
        ("Clear",    -12, .119f, 1.29f),
        (null,         0, 0,     0),
        ("Frost",     15, .088f, 1.14f)
    };

    static string Painting(int i) => SkyFolder+"YM_Sky_"+Skies[i].art+".png";
    static string SkyMat(int i) => Folder(i)+"Mat/"+Id(i)+"_Sky.mat";

    static Material PrepareSky(int i)
    {
        var setting=Skies[i];
        if (setting.art == null) return null;
        var mat=MaterialAt(SkyMat(i),Require<Shader>(SkyFolder+"YM_PaintedSky.shader"));
        mat.SetTexture("_MainTex", Require<Texture2D>(Painting(i)));
        float a=setting.angle*Mathf.Deg2Rad;
        mat.SetVector("_Heading",new Vector4(Mathf.Cos(a),Mathf.Sin(a),0,0));
        mat.SetFloat("_Horizon",setting.horizon);
        mat.SetFloat("_PitchScale",setting.pitch);
        return mat;
    }

    static void CheckSky(GameObject arena, int i)
    {
        var sky=arena.GetComponent<YMArenaSky>();
        bool outside=Skies[i].art!=null;
        if (!sky || !sky.enabled || (bool)sky.picture != outside)
            throw new InvalidOperationException("Missing or unexpected arena sky on "+Id(i));
        if (!outside) return;
        var art=Require<Texture2D>(Painting(i));
        if (sky.picture!=Require<Material>(SkyMat(i)) || !sky.picture.shader
            || sky.picture.shader.name!="YM/PaintedSky" || ShaderUtil.ShaderHasError(sky.picture.shader)
            || sky.picture.GetTexture("_MainTex")!=art || art.wrapMode!=TextureWrapMode.Clamp
            || art.width<1024 || art.isReadable || art.mipmapCount<2)
            throw new InvalidOperationException("Invalid painted sky on "+Id(i));
    }

    static void PrepareWater()
    {
        Shader shader=Require<Shader>("Assets/YM_Common/YM_Water.shader");
        var mirror=MaterialAt(ReflectedMat,shader);
        mirror.SetFloat("_Reflection",1);
        mirror.renderQueue=(int)RenderQueue.Geometry;
        // Draw the water after all opaque scenery, before particles and HUD.
        var water=MaterialAt(WaterMat,shader);
        water.SetFloat("_Reflection",0);
        water.renderQueue=(int)RenderQueue.Transparent-150;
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
        void Strip(float x0, float x1, float z0, float z1)
        {
            int k = vertices.Count;
            vertices.Add(new Vector3(x0, 0, z0));
            vertices.Add(new Vector3(x0, 0, z1));
            vertices.Add(new Vector3(x1, 0, z1));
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
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.uv = new Vector2[vertices.Count];
        mesh.RecalculateNormals();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void Bake(Scene scene, int i, GameObject court, GameObject net, Shader shader)
    {
        Object[] parts = AssetDatabase.LoadAllAssetsAtPath(Model(i));
        Texture2D light = parts.OfType<Texture2D>().Single();
        string folder = Folder(i) + "Mat/" + Id(i);
        var mat = MaterialAt(folder + "_Mat_001.mat", shader, light);
        mat.SetColor("_Floor", RGB(Floors[i]));
        mat.SetFloat("_Venue", i+1);
        var finish = MaterialAt(folder + "_Venue.mat", Require<Shader>("Assets/YM_Common/YM_Venue.shader"));
        bool night = i==6 || i==9;
        finish.SetTexture("_BakedLight", light);
        finish.SetFloat("_Venue", i+1);
        finish.SetColor("_Horizon", RGB(i==6 ? 0x9D739C : i==9 ? 0x6963A0 : i==10 ? 0xE4F5FF : 0xC5E7FC));
        finish.SetFloat("_Evening",night ? 1 : 0);
        finish.SetFloat("_Mist",night ? .8f : i==10 ? 1.05f : i==8 ? .60f : .84f);
        var root = new GameObject(Id(i));
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<YMArenaSky>().picture=PrepareSky(i);
        var surface = (GameObject)PrefabUtility.InstantiatePrefab(court, root.transform);
        var renderer = surface.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        var floor = surface.GetComponent<MeshFilter>().sharedMesh;
        Part(root.transform, "Surround", MakeSurround(i, floor.bounds), mat);
        var netInstance = (GameObject)PrefabUtility.InstantiatePrefab(net, root.transform);
        AssignPosts(netInstance.transform, parts.OfType<Mesh>());
        var scenery = new GameObject("Venue3D");
        scenery.transform.SetParent(root.transform, false);
        foreach (var geometry in parts.OfType<Mesh>().Where(m=>m.name!=YMVenue.PostMeshName).OrderBy(m=>m.name,StringComparer.Ordinal))
        {
            var material=geometry.name==YMVenue.SurfaceName?Require<Material>(WaterMat):finish;
            var group=Part(scenery.transform, geometry.name, geometry, material);
            if (!YMVenue.Reflected(geometry.name)) continue;
            // Reflect only the landmark meshes. MeshFilter shares the same asset.
            // SaveAsPrefabAsset matches existing children by name across the
            // entire prefab. Duplicate names used to reshuffle IDs on rebuild.
            var mirror=Part(group, "Reflection - "+geometry.name, geometry, Require<Material>(ReflectedMat));
            mirror.localPosition=Vector3.up*(2*YMVenue.Level(i+1));
            mirror.localScale=new Vector3(1,-1,1);
        }
        SavePrefab(root, PathOf(i));
    }

    static void AssignPosts(Transform net, IEnumerable<Mesh> meshes)
    {
        var filter = net.Find(YMVenue.PostMeshName).GetComponent<MeshFilter>();
        filter.sharedMesh = meshes.Single(m=>m.name==YMVenue.PostMeshName);
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
    }

    // Only override the combined opaque mesh on each nested net instance.
    // Preserve the net fabric, renderer settings and all other venue edits.
    [MenuItem("Badminton/Art/Refresh Net Posts")]
    public static void RefreshPosts()
    {
        for (int i=0; i<StageProgressionCatalog.ArenaCount; ++i)
        {
            AssetDatabase.ImportAsset(Model(i),ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(PathOf(i)))
                AssignPosts(scope.prefabContentsRoot.transform.Find("YM_Net"),
                    AssetDatabase.LoadAllAssetsAtPath(Model(i)).OfType<Mesh>());
        }
        Validate();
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
        // A script and the dependent recipe can both change in one refresh.
        // Tuanjie may first import the recipe with the previous editor assembly.
        // A manual rebuild must always bake the currently compiled geometry.
        for (int i=0;i<StageProgressionCatalog.ArenaCount;i++)
            AssetDatabase.ImportAsset(Model(i), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var court = Require<GameObject>(CourtPath);
        var shader = Require<Shader>("Assets/YM_Common/CourtLines/YM_CourtLines.shader");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var net = Require<GameObject>(NetPrefab);
            PrepareWater();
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

    // Compare the actual world-space triangles with the camera's travel
    // (9.5 m dolly, 8–20 degree pitch, jump and smash offset), the playable
    // floor and the high clear path. This also catches manually moved groups.
    static void CheckClearance(Transform group, Mesh mesh)
    {
        var vertices=mesh.vertices;
        var triangles=mesh.triangles;
        var pose=group.localToWorldMatrix;
        for(int j=0;j<vertices.Length;j++)
            vertices[j]=pose.MultiplyPoint3x4(vertices[j]);
        for(int j=0;j<triangles.Length;j+=3)
        {
            Vector3 a=vertices[triangles[j]],b=vertices[triangles[j+1]],c=vertices[triangles[j+2]];
            Vector3 lo=Vector3.Min(a,Vector3.Min(b,c)), hi=Vector3.Max(a,Vector3.Max(b,c));
            if (lo.x>=3.95f || hi.x<=-3.95f || lo.y>=8.62f || hi.y<=.05f || lo.z>=7.2f || hi.z<=-16.74f) continue;
            bool camera=hi.z>-16.74f && lo.z< -4.8f && hi.y>1.69f && lo.y<6.27f;
            bool court=hi.z>-7.2f && lo.x<3.55f && hi.x> -3.55f && lo.y<6.36f;
            bool lob=hi.z>-6.7f && lo.z<6.7f && lo.x<3.17f && hi.x> -3.17f && hi.y>6.3f;
            if (camera || court || lob)
                throw new InvalidOperationException($"Obstructed {(camera?"camera":court?"court":"lob")} near {group.name}: {lo} to {hi}");
        }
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
            var water = Require<Material>(WaterMat);
            var mirror = Require<Material>(ReflectedMat);
            if (!water.shader || water.shader.name!="YM/Water" || ShaderUtil.ShaderHasError(water.shader)
                || mirror.shader!=water.shader || mirror.GetFloat("_Reflection")!=1 || water.GetFloat("_Reflection")!=0
                || water.renderQueue<=2500 || mirror.renderQueue>2500)
                throw new InvalidOperationException("Invalid water or reflection material");
            var deps = new HashSet<string>();
            for (int i = 0; i < match.arenas.Length; i++)
            {
                var arena = match.arenas[i];
                if (!arena || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(arena) != PathOf(i)
                    || arena.name != Id(i) || arena.activeSelf != (i == 0) || arena.transform.position != Vector3.zero
                    || arena.transform.rotation != Quaternion.identity || arena.transform.lossyScale != Vector3.one)
                    throw new InvalidOperationException("Invalid arena slot " + Id(i));
                CheckSky(arena, i);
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
                    || mat.GetTexture("_BaseMap") != Require<Texture2D>(Model(i))
                    || mat.GetFloat("_Venue") != i+1)
                    throw new InvalidOperationException("Invalid 3D court material on " + Id(i));
                if (surround.GetComponent<MeshFilter>().sharedMesh.bounds.size.y > .001f)
                    throw new InvalidOperationException("The court still has an upright image wall: " + Id(i));
                var sc = arena.transform.Find("Venue3D");
                if (!sc || !sc.gameObject.activeSelf || sc.childCount < 4 || sc.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("Invalid environment on " + Id(i));
                var finish = Require<Material>(Folder(i) + "Mat/" + Id(i) + "_Venue.mat");
                if (finish.GetFloat("_Venue")!=i+1 || finish.GetTexture("_BakedLight") != mat.GetTexture("_BaseMap") ||
                    finish.shader.name!="YM/Venue" || ShaderUtil.ShaderHasError(finish.shader) || ShaderUtil.ShaderHasError(mat.shader))
                    throw new InvalidOperationException("Invalid scene shader for " + Id(i));
                var imported = new HashSet<Mesh>(AssetDatabase.LoadAllAssetsAtPath(Model(i)).OfType<Mesh>());
                var posts = net.Find(YMVenue.PostMeshName);
                var mesh = posts.GetComponent<MeshFilter>().sharedMesh;
                var fabric = net.Find("Net");
                if (!mesh || mesh.name!=YMVenue.PostMeshName || !imported.Remove(mesh) ||
                    net.localToWorldMatrix!=Matrix4x4.identity || posts.localToWorldMatrix!=Matrix4x4.identity ||
                    fabric.localToWorldMatrix!=Matrix4x4.identity || net.GetComponentInChildren<Collider>(true) ||
                    posts.GetComponent<MeshRenderer>().sharedMaterial!=netPrefab.transform.Find(YMVenue.PostMeshName).GetComponent<MeshRenderer>().sharedMaterial ||
                    fabric.GetComponent<MeshFilter>().sharedMesh!=netPrefab.transform.Find("Net").GetComponent<MeshFilter>().sharedMesh ||
                    fabric.GetComponent<MeshRenderer>().sharedMaterial!=netPrefab.transform.Find("Net").GetComponent<MeshRenderer>().sharedMaterial ||
                    Mathf.Abs(mesh.bounds.min.y)>.0001f || Mathf.Abs(mesh.bounds.max.y-1.695f)>.0001f ||
                    Mathf.Abs(mesh.bounds.center.x)>.0001f)
                    throw new InvalidOperationException("Invalid posts or shared net on "+Id(i));
                long tris = 0;
                int vertices = 0, largest = 0;
                int volumes = 0, reflections = 0;
                bool hasSurface = false;
                foreach (Transform group in sc)
                {
                    if (group.name=="Sky dome" || group.name=="Cumulus banks" || group.name=="Moon and stars")
                        throw new InvalidOperationException("Legacy sky mesh on "+Id(i));
                    var geo = group.GetComponent<MeshFilter>().sharedMesh;
                    bool isWater=group.name==YMVenue.SurfaceName;
                    if (!geo || geo.name!=group.name || !imported.Remove(geo) || !group.GetComponent<MeshRenderer>().enabled ||
                        group.GetComponent<MeshRenderer>().sharedMaterial!=(isWater?water:finish) || !group.gameObject.activeSelf)
                        throw new InvalidOperationException("Missing generated section "+Id(i)+"/"+group.name);
                    if (isWater)
                    {
                        hasSurface=true;
                        if (Mathf.Abs(geo.bounds.center.y-YMVenue.Level(i+1))>.001f || geo.bounds.size.y>.001f)
                            throw new InvalidOperationException("Water height mismatch for "+Id(i));
                    }
                    if (YMVenue.Reflected(group.name))
                    {
                        var copy=group.Find("Reflection - "+group.name);
                        if (!copy || !copy.gameObject.activeSelf || copy.GetComponent<MeshFilter>().sharedMesh!=geo
                            || copy.GetComponent<MeshRenderer>().sharedMaterial!=mirror
                            || copy.localScale!=new Vector3(1,-1,1) || copy.localPosition!=Vector3.up*(2*YMVenue.Level(i+1)))
                            throw new InvalidOperationException("Reflection mismatch on "+group.name);
                        reflections++;
                    }
                    CheckClearance(group,geo);
                    Vector3 size=geo.bounds.size;
                    if (size.x>.25f && size.z>.25f && size.y>.25f) volumes++;
                    tris+=geo.GetIndexCount(0)/3;
                    vertices+=geo.vertexCount;
                    largest=Mathf.Max(largest,geo.vertexCount);
                }
                if (hasSurface!=(i==3 || i==8) || reflections!=(i==3?2:i==8?3:0))
                    throw new InvalidOperationException("Water group mismatch on "+Id(i));
                if (imported.Count!=0 || volumes<4 || tris<1200) throw new InvalidOperationException("Incomplete scene "+Id(i));
                Debug.Log($"[YM3D] {Id(i)} groups={sc.childCount} solidGroups={volumes} triangles={tris} reflections={reflections} vertices={vertices} maxGroupVertices={largest}");
                foreach (var path in AssetDatabase.GetDependencies(PathOf(i)))
                {
                    if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                    if (path.EndsWith("_Tex_001.png",StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Legacy illustration linked to " + Id(i) + ": " + path);
                    if (path.StartsWith("Assets/YM_Scene/Editor/",StringComparison.Ordinal)) continue;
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
            Debug.Log($"[YM] PASS: 11 prefabs, {deps.Count} local dependencies, 3D environments, 9 painted skies, 2 indoor halls, no image walls, stage routing 1-100");
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
