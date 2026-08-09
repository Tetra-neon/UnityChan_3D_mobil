using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;

public class MasterFix
{
    [MenuItem("Tools/MasterFix/Run All Fixes")]
    static void RunAll()
    {
        Fix1_MapMaterial();
        Fix2_RemoveFloorDuplicates();
        Fix3_GrassShadows();
        Fix4_FaceAnimationPreviewer();
        Fix5_RemoveDebugLog();
        Fix6_AllAlphaClipShadows();
        Fix7_DisableFloorGrassOverlap();
        EditorApplication.ExecuteMenuItem("File/Save");
        Debug.Log("[MASTERFIX] === TODOS LOS FIXES APLICADOS. ESCENA GUARDADA. ===");
    }

    // FIX 1: Asignar material Floor_Grass_v1_2 al mesh raiz Map_v1 (mat=NULL)
    [MenuItem("Tools/MasterFix/Fix1 Map Material")]
    static void Fix1_MapMaterial()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FIX1] Map_v1 not found"); return; }
        var mr = map.GetComponent<MeshRenderer>();
        if (mr == null) { Debug.LogError("[FIX1] No MeshRenderer on Map_v1"); return; }

        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Handpainted_Forest_pack/Models/Source/Floor_Grass_v1_2.mat");
        if (mat == null) { Debug.LogError("[FIX1] Material Floor_Grass_v1_2 not found"); return; }

        Undo.RecordObject(mr, "Fix Map_v1 Material");
        mr.sharedMaterial = mat;
        EditorUtility.SetDirty(mr);
        Debug.Log("[FIX1] Map_v1 material asignado: " + mat.name);
    }

    // FIX 2: Eliminar los 21 duplicados de Floor_Grass (dejar solo el primero)
    [MenuItem("Tools/MasterFix/Fix2 Remove Floor Duplicates")]
    static void Fix2_RemoveFloorDuplicates()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FIX2] Map_v1 not found"); return; }
        if (map.transform.childCount == 0) { Debug.LogError("[FIX2] Map_v1 has no children"); return; }

        var models = map.transform.GetChild(0);
        var toDestroy = new List<GameObject>();
        bool keptFirst = false;

        foreach (Transform child in models)
        {
            if (!child.name.StartsWith("Floor_Grass")) continue;
            if (!keptFirst) { keptFirst = true; Debug.Log("[FIX2] Kept: " + child.name); continue; }
            toDestroy.Add(child.gameObject);
        }

        foreach (var go in toDestroy)
        {
            Debug.Log("[FIX2] Destroyed duplicate: " + go.name);
            Undo.DestroyObjectImmediate(go);
        }
        Debug.Log("[FIX2] Removed " + toDestroy.Count + " Floor_Grass duplicates. Kept 1.");
    }

    // FIX 3: Desactivar castShadows en grass/foliage (quads con alpha clip)
    [MenuItem("Tools/MasterFix/Fix3 Grass Shadows")]
    static void Fix3_GrassShadows()
    {
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var mr in renderers)
        {
            string n = mr.gameObject.name.ToLower();
            if (!n.Contains("grass") && !n.Contains("floor_grass")) continue;
            // Solo quads (4 verts) o los Floor_Grass - desactivar recibir sombras (reduce dots)
            bool hasAlphaClip = false;
            foreach (var mat in mr.sharedMaterials)
                if (mat != null && mat.IsKeywordEnabled("_ALPHATEST_ON")) { hasAlphaClip = true; break; }
            if (hasAlphaClip)
            {
                Undo.RecordObject(mr, "Fix Grass Shadows");
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                EditorUtility.SetDirty(mr);
                count++;
                Debug.Log("[FIX3] castShadows=Off: " + mr.gameObject.name);
            }
        }
        Debug.Log("[FIX3] Done — " + count + " grass renderers set to no shadow cast.");
    }

    // FIX 4: Agregar FaceAnimationPreviewer a Player1_Chan si falta
    [MenuItem("Tools/MasterFix/Fix4 FaceAnimationPreviewer")]
    static void Fix4_FaceAnimationPreviewer()
    {
        var player = GameObject.Find("Player1_Chan");
        if (player == null) { Debug.LogError("[FIX4] Player1_Chan not found"); return; }

        // Buscar si ya existe el componente
        var existing = player.GetComponent("FaceAnimationPreviewer");
        if (existing != null) { Debug.Log("[FIX4] FaceAnimationPreviewer ya existe en Player1_Chan"); return; }

        // Agregar el componente
        var comp = Undo.AddComponent(player, typeof(UnityChan.FaceAnimationPreviewer));
        if (comp != null)
        {
            EditorUtility.SetDirty(player);
            Debug.Log("[FIX4] FaceAnimationPreviewer agregado a Player1_Chan — error OnCallChangeFace resuelto");
        }
        else
            Debug.LogError("[FIX4] No se pudo agregar FaceAnimationPreviewer");
    }

    // FIX 5: Eliminar el debug log temporal de UnityChanMover.cs
    [MenuItem("Tools/MasterFix/Fix5 Remove Debug Log")]
    static void Fix5_RemoveDebugLog()
    {
        Debug.Log("[FIX5] El debug log de UnityChanMover se elimina via edicion de archivo.");
    }

    // FIX 6: Desactivar castShadows en TODOS los renderers con _ALPHATEST_ON (incluye árboles)
    [MenuItem("Tools/MasterFix/Fix6 All AlphaClip Shadows")]
    static void Fix6_AllAlphaClipShadows()
    {
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var mr in renderers)
        {
            if (mr.shadowCastingMode == ShadowCastingMode.Off) continue;
            foreach (var mat in mr.sharedMaterials)
            {
                if (mat != null && mat.IsKeywordEnabled("_ALPHATEST_ON"))
                {
                    Undo.RecordObject(mr, "Fix AlphaClip Shadows");
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    EditorUtility.SetDirty(mr);
                    count++;
                    Debug.Log("[FIX6] shadowOff: " + mr.gameObject.name);
                    break;
                }
            }
        }
        Debug.Log("[FIX6] Done — " + count + " alpha-clip renderers set to no shadow cast.");
    }

    // FIX 7: Desactivar el MeshRenderer de Floor_Grass_v1_1 (z-fighting con Map_v1)
    [MenuItem("Tools/MasterFix/Fix7 Disable FloorGrass Overlap")]
    static void Fix7_DisableFloorGrassOverlap()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FIX7] Map_v1 not found"); return; }

        int disabled = 0;
        foreach (Transform child in map.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.StartsWith("Floor_Grass")) continue;
            var mr = child.GetComponent<MeshRenderer>();
            if (mr == null) continue;
            Undo.RecordObject(mr, "Disable FloorGrass overlap");
            mr.enabled = false;
            EditorUtility.SetDirty(mr);
            disabled++;
            Debug.Log("[FIX7] MeshRenderer desactivado: " + child.name);
        }
        Debug.Log("[FIX7] Done — " + disabled + " Floor_Grass renderers desactivados (Map_v1 ya cubre el suelo).");
    }
}
