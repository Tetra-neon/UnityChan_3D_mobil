using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// Pruebas de aislamiento visual para puntos negros/blancos
/// Busca en TODA la escena, no solo en Map_v1
public class IsolationTests
{
    static List<GameObject> s_hidden = new List<GameObject>();

    // ---- PRUEBA 1: ocultar TODOS los arboles de la escena ----
    [MenuItem("Tools/Isolation/P1 Hide All Trees")]
    static void P1HideAllTrees()
    {
        s_hidden.Clear();
        int count = 0;
        var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        foreach (var mr in all)
        {
            string n = mr.gameObject.name.ToLower();
            if (n.Contains("fir") || n.Contains("pine") || n.Contains("tree") || n.Contains("trunk"))
            {
                mr.gameObject.SetActive(false);
                s_hidden.Add(mr.gameObject);
                count++;
                Debug.Log("[ISO] P1 Hidden tree: " + mr.gameObject.name);
            }
        }
        // Tambien buscar por material
        foreach (var mr in all)
        {
            if (!mr.gameObject.activeSelf) continue;
            foreach (var mat in mr.sharedMaterials)
            {
                if (mat == null) continue;
                string mn = mat.name.ToLower();
                if ((mn.Contains("fir") || mn.Contains("pine") || mn.Contains("bark") || mn.Contains("trunk")) && !s_hidden.Contains(mr.gameObject))
                {
                    mr.gameObject.SetActive(false);
                    s_hidden.Add(mr.gameObject);
                    count++;
                    Debug.Log("[ISO] P1 Hidden (by mat): " + mr.gameObject.name + " mat=" + mat.name);
                }
            }
        }
        Debug.Log("[ISO] P1 DONE — hidden " + count + " tree objects. Verifica Game View ahora.");
    }

    // ---- PRUEBA 2: ocultar TODO el pasto/foliaje ----
    [MenuItem("Tools/Isolation/P2 Hide All Grass Foliage")]
    static void P2HideAllGrassFoliage()
    {
        s_hidden.Clear();
        int count = 0;
        var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        foreach (var mr in all)
        {
            string n = mr.gameObject.name.ToLower();
            if (n.Contains("grass") || n.Contains("flower") || n.Contains("foliage") || n.Contains("bush") || n.Contains("plant") || n.Contains("weed"))
            {
                mr.gameObject.SetActive(false);
                s_hidden.Add(mr.gameObject);
                count++;
                Debug.Log("[ISO] P2 Hidden foliage: " + mr.gameObject.name);
            }
        }
        // Por material con _ALPHATEST_ON
        foreach (var mr in all)
        {
            if (!mr.gameObject.activeSelf) continue;
            foreach (var mat in mr.sharedMaterials)
            {
                if (mat == null) continue;
                string mn = mat.name.ToLower();
                if ((mn.Contains("grass") || mn.Contains("flower") || mn.Contains("foliage")) && !s_hidden.Contains(mr.gameObject))
                {
                    mr.gameObject.SetActive(false);
                    s_hidden.Add(mr.gameObject);
                    count++;
                    Debug.Log("[ISO] P2 Hidden (by mat): " + mr.gameObject.name + " mat=" + mat.name);
                }
            }
        }
        Debug.Log("[ISO] P2 DONE — hidden " + count + " grass/foliage objects. Verifica Game View ahora.");
    }

    // ---- PRUEBA 3: ocultar SOLO Map_v1 (mesh del suelo) ----
    [MenuItem("Tools/Isolation/P3 Hide Map_v1")]
    static void P3HideMap()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogError("[ISO] Map_v1 not found"); return; }
        map.SetActive(false);
        Debug.Log("[ISO] P3 Map_v1 hidden. Verifica Game View ahora.");
    }

    // ---- PRUEBA 4: buscar Particle Systems, Decals, Renderer Features ----
    [MenuItem("Tools/Isolation/P4 Search Particles Decals")]
    static void P4SearchParticlesDecals()
    {
        // Particle Systems
        var particles = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        Debug.Log("[ISO] P4 ParticleSystems en escena: " + particles.Length);
        foreach (var p in particles)
            Debug.Log("[ISO]   PS: " + p.gameObject.name + " active=" + p.gameObject.activeSelf);

        // Decal Projectors (URP)
        var decals = Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsSortMode.None);
        Debug.Log("[ISO] P4 DecalProjectors: " + decals.Length);
        foreach (var d in decals)
            Debug.Log("[ISO]   Decal: " + d.gameObject.name);

        // Todos los MeshRenderers con materiales NULL o con shaders raros
        var all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int nullMat = 0, nonSimpleLit = 0;
        foreach (var mr in all)
            foreach (var mat in mr.sharedMaterials)
            {
                if (mat == null) { nullMat++; Debug.Log("[ISO] NULL mat on: " + mr.gameObject.name); }
                else if (mat.shader != null && !mat.shader.name.Contains("Simple Lit"))
                { nonSimpleLit++; Debug.Log("[ISO] NON-SimpleLit: " + mr.gameObject.name + " shader=" + mat.shader.name + " mat=" + mat.name); }
            }
        Debug.Log("[ISO] P4 DONE — nullMats=" + nullMat + " nonSimpleLit=" + nonSimpleLit);

        // URP Renderer Features
        var urpAsset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (urpAsset != null)
        {
            var rendererDataList = typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)
                .GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(urpAsset) as UnityEngine.Rendering.Universal.ScriptableRendererData[];
            if (rendererDataList != null)
                foreach (var rd in rendererDataList)
                    if (rd != null)
                        foreach (var feat in rd.rendererFeatures)
                            Debug.Log("[ISO] RendererFeature: " + feat?.name + " active=" + feat?.isActive);
        }
    }

    // ---- RESTAURAR TODO ----
    [MenuItem("Tools/Isolation/Restore All")]
    static void RestoreAll()
    {
        // Restaurar lista de ocultos
        foreach (var go in s_hidden)
            if (go != null) go.SetActive(true);
        s_hidden.Clear();

        // Restaurar Map_v1
        var map = GameObject.Find("Map_v1");
        if (map != null) map.SetActive(true);

        // Restaurar TODOS los hijos de Map_v1/Models
        var mapRoot = map;
        if (mapRoot != null && mapRoot.transform.childCount > 0)
        {
            foreach (Transform child in mapRoot.transform.GetChild(0))
                child.gameObject.SetActive(true);
        }
        Debug.Log("[ISO] Restore All — todo visible de nuevo");
    }
}
