using UnityEngine;
using UnityEditor;

public static class MissingScriptCleaner
{
    [MenuItem("Tools/Mobile/Clean Missing Scripts")]
    public static void CleanMissingScripts()
    {
        int total = 0;
        var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var go in allObjects)
        {
            if (go.scene.name == null || go.scene.name == "") continue;
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            if (removed > 0)
            {
                total += removed;
                Debug.Log($"[Cleaner] Removed {removed} missing script(s) from: {go.name}");
                EditorUtility.SetDirty(go);
            }
        }
        if (total == 0)
            Debug.Log("[Cleaner] No missing scripts found.");
        else
        {
            Debug.Log($"[Cleaner] TOTAL removed: {total} missing script(s).");
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        }
    }
}
