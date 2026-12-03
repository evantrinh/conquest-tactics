using UnityEditor;
using UnityEngine;

// Turns on Loop Time for the spear idle, which was imported without clip settings.
public static class LoopIdleClips
{
    const string SpearIdle = "Assets/Animations/ArmyAnimations/X Bot@Standing Block Idle.fbx";

    [MenuItem("Tools/Conquest/Loop Spear Idle")]
    static void Run()
    {
        var importer = AssetImporter.GetAtPath(SpearIdle) as ModelImporter;
        if (importer == null) { Debug.LogWarning("No model at " + SpearIdle); return; }

        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        foreach (var clip in clips) clip.loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        Debug.Log("Looping is on for " + SpearIdle);
    }
}
