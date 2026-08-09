using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class GameFixer : MonoBehaviour
{
    const string SIMPLE_LIT_NAME = "Universal Render Pipeline/Simple Lit";

    [Header("Prueba visual terreno")]
    [Tooltip("TRUE = todos los tiles del mapa usan Floor_Grass_v1_1 (prueba de parches). FALSE = comportamiento original.")]
    public bool unificarMaterialTiles = true;

    void Awake()
    {
        FixAllForestMaterialsToUnlit();
        FixDragonSpecular();
        FixAlphaClipShadows();
        FixFloorGrassOverlap();
        if (unificarMaterialTiles) UnifyFloorTiles();
        FixTerrainCollision();
        StartCoroutine(FixDragonDelayed());
    }

    System.Collections.IEnumerator FixDragonDelayed()
    {
        yield return new UnityEngine.WaitForSeconds(0.5f);
        FixDragonSpecular();
    }

    // Cambia TODOS los materiales que usan URP/Simple Lit a URP/Unlit
    // Causa raiz de los dots: Simple Lit calcula iluminacion per-vertex sobre
    // las normales anguladas de la malla, creando zonas oscuras que se ven como puntos.
    // Los assets handpainted tienen iluminacion bakeada en la textura — Unlit es correcto.
    void FixAllForestMaterialsToUnlit()
    {
        var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) { Debug.LogError("[GameFixer] URP/Unlit no encontrado!"); return; }

        var matCache = new Dictionary<Material, Material>();
        int renderers = 0;

        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            bool changed = false;
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;
                if (src.shader == null || src.shader.name != SIMPLE_LIT_NAME) continue;

                // Reutilizar material convertido si ya existe
                if (!matCache.TryGetValue(src, out var dst))
                {
                    dst = new Material(unlitShader);
                    dst.name = src.name;
                    Texture tex = null;
                    Vector2 scale = Vector2.one, offset = Vector2.zero;
                    if (src.HasTexture("_BaseMap")) { tex = src.GetTexture("_BaseMap"); scale = src.GetTextureScale("_BaseMap"); offset = src.GetTextureOffset("_BaseMap"); }
                    else if (src.HasTexture("_MainTex")) { tex = src.GetTexture("_MainTex"); scale = src.GetTextureScale("_MainTex"); offset = src.GetTextureOffset("_MainTex"); }
                    if (tex != null) { dst.SetTexture("_BaseMap", tex); dst.SetTextureScale("_BaseMap", scale); dst.SetTextureOffset("_BaseMap", offset); }
                    dst.color = src.HasColor("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                    matCache[src] = dst;
                }
                mats[i] = dst;
                changed = true;
            }
            if (changed) { mr.sharedMaterials = mats; renderers++; }
        }
        Debug.Log("[GameFixer] Simple Lit → Unlit: " + renderers + " renderers, " + matCache.Count + " materiales convertidos");
    }

    // Convierte materiales URP Lit a URP Unlit (dragon y otros assets handpainted)
    // URP Lit crea puntos blancos por lighting per-vertice en geometria compleja (escamas)
    // Unlit usa la textura handpainted directamente, eliminando los artefactos
    void FixDragonSpecular()
    {
        var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) { Debug.LogError("[GameFixer] URP/Unlit no encontrado!"); return; }

        int count = 0;
        var matCache = new Dictionary<Material, Material>();

        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            bool changed = false;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;
                if (src.shader == null || src.shader.name != "Universal Render Pipeline/Lit") continue;

                if (!matCache.TryGetValue(src, out var dst))
                {
                    dst = new Material(unlitShader);
                    dst.name = src.name;
                    if (src.HasTexture("_BaseMap")) dst.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                    else if (src.HasTexture("_MainTex")) dst.SetTexture("_BaseMap", src.GetTexture("_MainTex"));
                    dst.color = src.HasColor("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                    matCache[src] = dst;
                }
                mats[i] = dst;
                changed = true;
            }
            if (changed) { r.sharedMaterials = mats; count++; }
        }
        Debug.Log("[GameFixer] URP Lit → Unlit: " + count + " renderers, " + matCache.Count + " materiales (dragon)");
    }

    // Desactiva shadow casting en meshes con alpha-clip (arboles, grass)
    void FixAlphaClipShadows()
    {
        int count = 0;
        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (mr.shadowCastingMode == ShadowCastingMode.Off) continue;
            bool clip = false;
            foreach (var mat in mr.sharedMaterials)
            {
                if (mat == null) continue;
                if (mat.IsKeywordEnabled("_ALPHATEST_ON")) { clip = true; break; }
                try { if (mat.HasFloat("_AlphaClip") && mat.GetFloat("_AlphaClip") > 0.5f) { clip = true; break; } } catch {}
            }
            if (clip) { mr.shadowCastingMode = ShadowCastingMode.Off; count++; }
        }
        Debug.Log("[GameFixer] Alpha-clip shadowCastingMode=Off: " + count);
    }

    // Desactiva MeshRenderer de Floor_Grass dentro de Map_v1 (z-fighting)
    void FixFloorGrassOverlap()
    {
        var map = GameObject.Find("Map_v1");
        if (map == null) return;
        int count = 0;
        foreach (var mr in map.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr.gameObject.name.StartsWith("Floor_Grass")) { mr.enabled = false; count++; }
        }
        Debug.Log("[GameFixer] Floor_Grass off: " + count);
    }

    // Baja MapBackground 0.05u para evitar z-fighting con los Tile_X_Y meshes.
    // Los materiales ya están unificados en los archivos .mat y Map_v1.unity.
    void UnifyFloorTiles()
    {
        var bg = GameObject.Find("MapBackground");
        if (bg != null)
        {
            var p = bg.transform.position;
            bg.transform.position = new Vector3(p.x, p.y - 0.05f, p.z);
            Debug.Log("[GameFixer] MapBackground bajado 0.05u (anti z-fighting)");
        }
        else
        {
            Debug.Log("[GameFixer] MapBackground no encontrado en escena");
        }
    }

    // Los Tile_X_Y tienen MeshColliders con geometría 3D irregular que causan
    // tropiezos al CharacterController en los bordes entre tiles.
    // Solución: desactivar esos MeshColliders y activar el del MapBackground
    // (Unity Plane plano) que da una superficie de colisión lisa y continua.
    void FixTerrainCollision()
    {
        // 1. Activar colisionador del MapBackground (plano plano, sin relieves)
        var bg = GameObject.Find("MapBackground");
        if (bg != null)
        {
            var mc = bg.GetComponent<MeshCollider>();
            if (mc != null) { mc.enabled = true; Debug.Log("[GameFixer] MapBackground MeshCollider activado"); }
        }

        // 2. Desactivar MeshColliders de todos los Tile_X_Y dentro de Map_v1
        var map = GameObject.Find("Map_v1");
        if (map == null) { Debug.LogWarning("[GameFixer] FixTerrainCollision: Map_v1 no encontrado"); return; }

        int disabled = 0;
        foreach (var mc in map.GetComponentsInChildren<MeshCollider>(true))
        {
            if (mc.gameObject.name.StartsWith("Tile_"))
            {
                mc.enabled = false;
                disabled++;
            }
        }

        // 3. Ajustar CharacterController del jugador para mayor tolerancia en desniveles
        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.stepOffset  = 0.4f;
                cc.slopeLimit  = 55f;
                Debug.Log("[GameFixer] CharacterController: stepOffset=0.4 slopeLimit=55");
            }
        }

        Debug.Log("[GameFixer] FixTerrainCollision: " + disabled + " tile colliders desactivados");
    }
}
