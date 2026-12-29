using System;
using System.Linq;
using Badminton.Battle;
using UnityEditor;
using UnityEngine;

public static class BadmintonAudioBuild
{
    const string Path = "Assets/Badminton/Resources/GameAudioBank.asset";
    // Sample counts and frequencies of the embedded Android AudioClips, in GameSound order.
    static readonly int[] Samples = { 54144, 62208, 89856, 71424, 4412160, 12672, 122112, 1325952, 218880, 105984, 48384, 99072, 32256, 226944, 10368, 134784, 122112, 182016, 167040, 96768, 12672, 167040, 124416, 224640, 14976, 127872, 16128, 67968, 4412160, 65664, 102528, 118656, 14976, 49533, 35712, 24192, 15104, 40320, 26624, 33408, 64512, 2003328, 18432 };
    static readonly int[] Rates = { 44100, 48000, 44100, 44100, 48000, 44100, 48000, 44100, 48000, 48000, 48000, 48000, 48000, 48000, 44100, 44100, 48000, 44100, 44100, 44100, 44100, 44100, 48000, 48000, 44100, 48000, 44100, 44100, 48000, 44100, 44100, 48000, 44100, 44100, 44100, 44100, 48000, 44100, 48000, 44100, 44100, 48000, 44100 };
    static readonly int[] Channels = { 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 2, 1, 2, 2, 2, 2 };

    [MenuItem("Badminton/Refresh original audio")]
    public static void Refresh()
    {
        var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Badminton/Audio"})
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        var all=paths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        var names=GameAudioBank.Names;
        if(names.Length != Enum.GetValues(typeof(GameSound)).Length) throw new Exception("Audio cue table mismatch");
        var clips=names.Select(key=>all.Single(clip=>clip && clip.name==key))
            .Concat(all.Where(c=>c.name.EndsWith("_0") && names.Contains(c.name.Substring(0,c.name.Length-2)))).ToArray();
        if(clips.Length!=50) throw new Exception("Audio bank incomplete "+clips.Length);
        for(int i=0;i<clips.Length;i++)
        {
            var clip=clips[i];
            int index=i<names.Length ? i : Array.IndexOf(names,clip.name.Substring(0,clip.name.Length-2));
            if(clip.frequency!=Rates[index] || clip.channels!=Channels[index] || clip.samples!=Samples[index])
                throw new Exception($"Audio format mismatch {clip.name} {clip.frequency}Hz {clip.channels}ch {clip.samples} vs {Samples[index]}");
        }
        var bank=AssetDatabase.LoadAssetAtPath<GameAudioBank>(Path);
        if(!bank) {bank=ScriptableObject.CreateInstance<GameAudioBank>();AssetDatabase.CreateAsset(bank,Path);}
        bank.clips=clips;
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssetIfDirty(bank);
        Debug.Log($"[Audio] PASS {clips.Length} local clips, {names.Length} distinct recordings, checked sample counts, rates and channels");
    }
}
