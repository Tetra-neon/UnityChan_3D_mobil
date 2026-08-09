using UnityEngine;
using UnityEditor;

[ExecuteInEditMode]
public class AnimDiag : MonoBehaviour
{
    [MenuItem("Tools/Audit/Diagnostico Animator Play")]
    static void DiagnosticarAnimator()
    {
        // Encontrar TODOS los Animators en la escena, incluyendo hijos
        var allAnimators = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
        Debug.Log("[ANIMDIAG] Total Animators encontrados en escena: " + allAnimators.Length);
        foreach (var a in allAnimators)
        {
            string path = GetPath(a.transform);
            Debug.Log("[ANIMDIAG] Animator en: '" + path + "' controller=" + (a.runtimeAnimatorController?.name ?? "NULL") + " enabled=" + a.enabled);
        }

        // Buscar Player1_Chan específicamente
        var player = GameObject.Find("Player1_Chan");
        if (player == null) { Debug.LogError("[ANIMDIAG] Player1_Chan NO encontrado"); return; }

        Debug.Log("[ANIMDIAG] === Player1_Chan encontrado ===");

        // Animator en el propio GameObject
        var animSelf = player.GetComponent<Animator>();
        Debug.Log("[ANIMDIAG] GetComponent<Animator>() en Player1_Chan: " + (animSelf != null ? animSelf.runtimeAnimatorController?.name ?? "sin controller" : "NULL"));

        // Animator en hijos
        var animChildren = player.GetComponentsInChildren<Animator>(true);
        Debug.Log("[ANIMDIAG] GetComponentsInChildren<Animator> count: " + animChildren.Length);
        foreach (var ac in animChildren)
            Debug.Log("[ANIMDIAG]   Hijo: '" + GetPath(ac.transform) + "' controller=" + (ac.runtimeAnimatorController?.name ?? "NULL"));

        // UnityChanMover
        var mover = player.GetComponent("UnityChanMover") as MonoBehaviour;
        if (mover == null) { Debug.LogError("[ANIMDIAG] UnityChanMover NOT FOUND"); return; }
        Debug.Log("[ANIMDIAG] UnityChanMover encontrado: " + mover.GetType().FullName);

        // Revisar via reflexión qué Animator tiene _anim
        var field = mover.GetType().GetField("_anim", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Animator animRef = null;
        if (field != null)
        {
            animRef = field.GetValue(mover) as Animator;
            Debug.Log("[ANIMDIAG] _anim en UnityChanMover: " + (animRef != null ? "'" + GetPath(animRef.transform) + "' controller=" + (animRef.runtimeAnimatorController?.name ?? "NULL") : "NULL"));
            if (animRef != null && animSelf != null && animRef != animSelf)
                Debug.LogWarning("[ANIMDIAG] *** MISMATCH: _anim NO es el mismo Animator que GetComponent en Player1_Chan ***");
            else if (animRef != null)
                Debug.Log("[ANIMDIAG] _anim coincide con Animator de Player1_Chan — OK");
        }
        else
            Debug.LogWarning("[ANIMDIAG] Campo _anim no encontrado por reflexión");

        // Leer valores actuales de los parametros del Animator en runtime
        if (animRef != null)
        {
            Debug.Log("[ANIMDIAG] --- Parametros Animator en runtime ---");
            Debug.Log("[ANIMDIAG] Move = " + animRef.GetBool("Move"));
            Debug.Log("[ANIMDIAG] Run  = " + animRef.GetBool("Run"));
            Debug.Log("[ANIMDIAG] Jump = " + animRef.GetBool("Jump"));
            Debug.Log("[ANIMDIAG] Next = " + animRef.GetBool("Next"));
            Debug.Log("[ANIMDIAG] Estado hash base layer = " + animRef.GetCurrentAnimatorStateInfo(0).shortNameHash);
            Debug.Log("[ANIMDIAG] isInTransition = " + animRef.IsInTransition(0));
            // Forzar Move=true para ver si la transicion funciona
            animRef.SetBool("Move", true);
            Debug.Log("[ANIMDIAG] >>> Move FORZADO a true — esperar 1s y ver si estado cambia a Walking");
        }

        // Joystick Direction real
        var joyField = mover.GetType().GetField("joystick", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (joyField != null)
        {
            var joy = joyField.GetValue(mover) as MonoBehaviour;
            if (joy != null)
            {
                var dirProp = joy.GetType().GetProperty("Direction");
                if (dirProp != null)
                {
                    var dir = (Vector2)dirProp.GetValue(joy);
                    Debug.Log("[ANIMDIAG] joystick.Direction = " + dir + " sqrMag=" + dir.sqrMagnitude);
                }
            }
            else
                Debug.Log("[ANIMDIAG] joystick = NULL");
        }

        // CharacterController velocity para confirmar que UnityChanMover.Update() corre
        var ccField = mover.GetType().GetField("_cc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cc = ccField?.GetValue(mover) as CharacterController;
        Debug.Log("[ANIMDIAG] _cc velocity = " + (cc != null ? cc.velocity.ToString() : "NULL"));

        Debug.Log("[ANIMDIAG] === FIN DIAGNOSTICO ===");
    }

    static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
