using UnityEngine;
using UnityEditor;

public class DotsDeepDiag
{
    [MenuItem("Tools/Audit/Deep Dots Diag")]
    static void Run()
    {
        // --- Map_v1 y sus hijos: materiales, shaders, keywords ---
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[DEEP] Map_v1 NOT FOUND"); return; }

        void InspectRenderer(GameObject go, string indent)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Debug.Log(indent + "[MAT] " + go.name + " castShadows=" + mr.shadowCastingMode + " receiveShadows=" + mr.receiveShadows + " mats=" + mr.sharedMaterials.Length);
                foreach (var mat in mr.sharedMaterials)
                {
                    if (mat == null) { Debug.Log(indent + "  mat=NULL"); continue; }
                    string kws = string.Join(",", mat.shaderKeywords);
                    Debug.Log(indent + "  mat=" + mat.name + " shader=" + mat.shader?.name + " renderQ=" + mat.renderQueue + " keywords=[" + kws + "]");
                    // Alpha Clipping
                    if (mat.HasProperty("_AlphaClip")) Debug.Log(indent + "  _AlphaClip=" + mat.GetFloat("_AlphaClip"));
                    if (mat.HasProperty("_Cutoff"))    Debug.Log(indent + "  _Cutoff=" + mat.GetFloat("_Cutoff"));
                    if (mat.HasProperty("_Surface"))   Debug.Log(indent + "  _Surface=" + mat.GetFloat("_Surface"));
                    // Tiling
                    if (mat.HasProperty("_BaseMap"))
                    {
                        var st = mat.GetTextureScale("_BaseMap");
                        Debug.Log(indent + "  _BaseMap tiling=" + st);
                    }
                }
            }
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                Debug.Log(indent + "[MESH] " + go.name + " verts=" + mf.sharedMesh.vertexCount + " tris=" + (mf.sharedMesh.triangles.Length/3));
        }

        Debug.Log("[DEEP] === Map_v1 ===");
        InspectRenderer(map, "");
        foreach (Transform child in map.transform)
        {
            Debug.Log("[DEEP] child: " + child.name + " layer=" + child.gameObject.layer + " pos=" + child.position.y.ToString("F3"));
            InspectRenderer(child.gameObject, "  ");
            foreach (Transform gc in child)
            {
                Debug.Log("[DEEP]   grandchild: " + gc.name);
                InspectRenderer(gc.gameObject, "    ");
            }
        }

        // --- Buscar SkinnedMeshRenderer también (árboles animados) ---
        var skins = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None);
        Debug.Log("[DEEP] SkinnedMeshRenderers: " + skins.Length);
        foreach (var s in skins)
            Debug.Log("[DEEP]   SMR: " + s.name + " mats=" + s.sharedMaterials.Length);

        // --- Buscar cualquier objeto con shader no-Simple Lit ---
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        foreach (var r in renderers)
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null) continue;
                string sn = mat.shader?.name ?? "NULL";
                if (!sn.Contains("Simple Lit"))
                    Debug.Log("[DEEP] NON-SimpleLit: " + r.name + " shader=" + sn + " mat=" + mat.name);
            }

        // --- Z-fighting check: objetos cuyo Y local está muy cerca del suelo ---
        Debug.Log("[DEEP] === FIN ===");
    }

    [MenuItem("Tools/Audit/Toggle Map_v1")]
    static void ToggleMap()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[DEEP] Map_v1 NOT FOUND"); return; }
        map.SetActive(!map.activeSelf);
        Debug.Log("[DEEP] Map_v1 active=" + map.activeSelf);
    }

    [MenuItem("Tools/Audit/Toggle Directional Shadows")]
    static void ToggleShadows()
    {
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type != LightType.Directional) continue;
            l.shadows = (l.shadows == LightShadows.None) ? LightShadows.Soft : LightShadows.None;
            Debug.Log("[DEEP] DirectionalLight shadows=" + l.shadows);
        }
    }
}
