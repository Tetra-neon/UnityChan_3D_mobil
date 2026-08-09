using UnityEngine;
using UnityEditor;

public class DotsDiag
{
    [MenuItem("Tools/Audit/Diagnostico Puntos Negros")]
    static void Run()
    {
        var level = GameObject.Find("Level");
        if (level != null) {
            Debug.Log("[DOTS] Level children: " + level.transform.childCount);
            foreach (Transform child in level.transform) {
                string comps = string.Join(",", System.Array.ConvertAll(child.GetComponents<Component>(), c => c.GetType().Name));
                Debug.Log("[DOTS] child: " + child.name + " comps=" + comps + " sub=" + child.childCount);
            }
        }
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
            Debug.Log("[DOTS] Light: " + l.name + " type=" + l.type + " shadows=" + l.shadows + " intensity=" + l.intensity + " shadowStrength=" + l.shadowStrength + " shadowBias=" + l.shadowBias + " shadowNormalBias=" + l.shadowNormalBias + " shadowNearPlane=" + l.shadowNearPlane);
        var cam = Camera.main;
        if (cam != null)
            Debug.Log("[DOTS] Camera near=" + cam.nearClipPlane + " far=" + cam.farClipPlane);
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        var d = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var r in renderers)
            foreach (var mat in r.sharedMaterials) {
                if (mat == null) continue;
                string sn = mat.shader?.name ?? "NULL";
                if (!d.ContainsKey(sn)) d[sn] = 0;
                d[sn]++;
            }
        foreach (var kv in d)
            Debug.Log("[DOTS] Shader: " + kv.Key + " x" + kv.Value);
        Debug.Log("[DOTS] FIN");
    }
}
