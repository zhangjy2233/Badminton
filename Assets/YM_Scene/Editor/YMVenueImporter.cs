using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// Each small source file builds editable, named mesh sub-assets in the editor.
// The GUID and stable section keys keep prefab links intact on reimport.
[ScriptedImporter(10, "ymvenue")]
public sealed class YMVenueImporter : ScriptedImporter
{
    [Serializable]
    sealed class Recipe { public int number=1; public int seed=1; public int layoutOffset=0; }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        string[] sources = { "YMVenue", "YMFinish", "YMBakedLight", "YMPlayLight", "YMOutdoors", "YMArchitecture",
                             "YMInteriors", "YMTowns", "YMGardens", "YMWaterfront", "YMNetPosts" };
        foreach (string file in sources) ctx.DependsOnSourceAsset("Assets/YM_Scene/Editor/"+file+".cs");
        var recipe=JsonUtility.FromJson<Recipe>(File.ReadAllText(ctx.assetPath));
        if (recipe == null || !ctx.assetPath.Contains($"YM_Scene_{recipe.number:00}/MD/"))
            throw new InvalidDataException(ctx.assetPath);
        var venue=new YMVenue(recipe.number, recipe.seed, recipe.layoutOffset);
        venue.Construct();
        foreach (Mesh mesh in venue.Meshes) ctx.AddObjectToAsset(mesh.name,mesh);
        ctx.DependsOnArtifact(YMVenue.BindingSource);
        var bindings=AssetDatabase.LoadAssetAtPath<Mesh>(YMVenue.BindingSource);
        ctx.AddObjectToAsset(YMVenue.PostMeshName,venue.BuildPosts(bindings));
        var illumination = venue.PlayLight;
        ctx.AddObjectToAsset("PlayLight",illumination);
        ctx.SetMainObject(illumination);
    }
}

