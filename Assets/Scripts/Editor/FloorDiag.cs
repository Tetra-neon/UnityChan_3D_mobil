using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class FloorDiag
{
    // Oculta todos los Floor_Grass duplicados (mantiene solo el primero)
    [MenuItem("Tools/Audit/Hide Floor Duplicates")]
    static void HideFloorDuplicates()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }

        var child = map.transform.GetChild(0); // "Models"
        var floorObjects = new List<Transform>();
        foreach (Transform t in child)
            if (t.name.StartsWith("Floor_Grass"))
                floorObjects.Add(t);

        Debug.Log("[FLOOR] Floor_Grass objects found: " + floorObjects.Count);
        // Reportar posiciones Y de todos para confirmar z-fighting
        foreach (var t in floorObjects)
            Debug.Log("[FLOOR]   " + t.name + " worldY=" + t.position.y.ToString("F4") + " localY=" + t.localPosition.y.ToString("F4"));

        // Ocultar todos excepto el primero para diagnóstico visual
        for (int i = 1; i < floorObjects.Count; i++)
        {
            floorObjects[i].gameObject.SetActive(false);
            Debug.Log("[FLOOR]   Hidden: " + floorObjects[i].name);
        }
        Debug.Log("[FLOOR] Kept visible: " + floorObjects[0].name + " — verifica si desaparecen los puntos");
    }

    // Restaura todos los Floor_Grass
    [MenuItem("Tools/Audit/Restore Floor Objects")]
    static void RestoreFloorObjects()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }
        var child = map.transform.GetChild(0);
        foreach (Transform t in child)
            if (t.name.StartsWith("Floor_Grass"))
            {
                t.gameObject.SetActive(true);
                Debug.Log("[FLOOR] Restored: " + t.name);
            }
    }

    // Oculta SOLO los objetos de hierba (Grass_v1_*, Grass_v2_*)
    [MenuItem("Tools/Audit/Hide Grass Objects")]
    static void HideGrass()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }
        var child = map.transform.GetChild(0);
        foreach (Transform t in child)
            if (t.name.StartsWith("Grass_"))
            {
                t.gameObject.SetActive(false);
                Debug.Log("[FLOOR] Hidden grass: " + t.name);
            }
        Debug.Log("[FLOOR] Grass oculto — verifica si desaparecen los puntos");
    }

    // Oculta arboles (Fir, Pine)
    [MenuItem("Tools/Audit/Hide Trees")]
    static void HideTrees()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }
        var child = map.transform.GetChild(0);
        foreach (Transform t in child)
            if (t.name.StartsWith("Fir_") || t.name.StartsWith("Pine_"))
            {
                t.gameObject.SetActive(false);
                Debug.Log("[FLOOR] Hidden tree: " + t.name);
            }
        Debug.Log("[FLOOR] Arboles ocultos — verifica si desaparecen los puntos");
    }

    // Restaura todo
    [MenuItem("Tools/Audit/Restore All Map Children")]
    static void RestoreAll()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }
        var child = map.transform.GetChild(0);
        foreach (Transform t in child)
        {
            t.gameObject.SetActive(true);
            Debug.Log("[FLOOR] Restored: " + t.name);
        }
        Debug.Log("[FLOOR] Todo restaurado");
    }

    // Reporta material de Map_v1 y si tiene NULL
    [MenuItem("Tools/Audit/Check Map_v1 Material")]
    static void CheckMapMaterial()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[FLOOR] Map_v1 not found"); return; }
        var mr = map.GetComponent<MeshRenderer>();
        if (mr == null) { Debug.Log("[FLOOR] Map_v1 no tiene MeshRenderer"); return; }
        Debug.Log("[FLOOR] Map_v1 MeshRenderer mats=" + mr.sharedMaterials.Length);
        for (int i = 0; i < mr.sharedMaterials.Length; i++)
        {
            var m = mr.sharedMaterials[i];
            if (m == null)
                Debug.LogWarning("[FLOOR]   mat[" + i + "] = NULL — el mesh principal no tiene material asignado");
            else
                Debug.Log("[FLOOR]   mat[" + i + "] = " + m.name + " shader=" + m.shader?.name + " renderQ=" + m.renderQueue);
        }
    }
}
