using UnityEngine;

/// <summary>
/// Adjuntar al GameObject raíz de la Loading scene.
/// Convierte en Awake cualquier material URP/Lit o URP/Simple Lit a URP/Unlit,
/// eliminando los puntos blancos de especular en la plataforma giratoria.
/// </summary>
public class LoadingFixer : MonoBehaviour
{
    void Awake()
    {
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) return;

        int count = 0;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var mats = r.materials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                string sn = m.shader != null ? m.shader.name : "";
                if (sn != "Universal Render Pipeline/Lit" &&
                    sn != "Universal Render Pipeline/Simple Lit") continue;

                var dst = new Material(unlit);
                dst.name = m.name;
                if (m.HasTexture("_BaseMap"))   dst.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
                else if (m.HasTexture("_MainTex")) dst.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                if (m.HasColor("_BaseColor"))   dst.color = m.GetColor("_BaseColor");
                mats[i] = dst;
                changed = true;
                count++;
            }
            if (changed) r.materials = mats;
        }
        Debug.Log("[LoadingFixer] " + count + " materiales convertidos a Unlit.");
    }
}
