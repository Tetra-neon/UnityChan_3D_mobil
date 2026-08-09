using UnityEngine;
using System.Collections;

/// <summary>
/// NPC con estados Idle y Fear.
/// Usa corrutina cada 0.2s en lugar de Update para reducir costo en Android.
/// </summary>
public class NPCFearController : MonoBehaviour
{
    [Header("Radios de deteccion")]
    public float fearRadius = 4f;
    public float calmRadius = 5f;

    [Header("Amenazas")]
    public Transform player;
    public Transform dragon;

    private Animator _anim;
    private bool     _isScared = false;

    private static readonly int IsScaredHash = Animator.StringToHash("IsScared");

    void Start()
    {
        _anim = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

        if (player == null)
        {
            var go = GameObject.Find("Player1_Chan");
            if (go != null) player = go.transform;
        }

        if (dragon == null)
        {
            var go = GameObject.Find("Enemy_Dragon");
            if (go != null) dragon = go.transform;
        }

        if (player == null)
            Debug.LogWarning("[NPCFearController] " + name + ": Player1_Chan no encontrado.");
        if (dragon == null)
            Debug.LogWarning("[NPCFearController] " + name + ": Enemy_Dragon no encontrado.");

        StartCoroutine(CheckFearRoutine());
    }

    IEnumerator CheckFearRoutine()
    {
        var wait = new WaitForSeconds(0.2f);
        while (true)
        {
            if (_anim != null)
            {
                bool threatNear = IsThreatNear();
                if (!_isScared && threatNear)
                {
                    _isScared = true;
                    _anim.SetBool(IsScaredHash, true);
                }
                else if (_isScared && !threatNear)
                {
                    _isScared = false;
                    _anim.SetBool(IsScaredHash, false);
                }
            }
            yield return wait;
        }
    }

    bool IsThreatNear()
    {
        float threshold = _isScared ? calmRadius : fearRadius;
        if (player != null && Vector3.Distance(transform.position, player.position) < threshold)
            return true;
        if (dragon != null && Vector3.Distance(transform.position, dragon.position) < threshold)
            return true;
        return false;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, fearRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, calmRadius);
    }
#endif
}
