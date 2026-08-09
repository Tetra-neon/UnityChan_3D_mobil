using UnityEngine;

/// <summary>
/// Controla el estado de Marie_win segun la distancia al jugador.
/// Idle:  por defecto, animacion en bucle.
/// Fear:  cuando el jugador se acerca a menos de fearRadius metros.
/// Retorno a Idle: cuando el jugador se aleja mas de calmRadius metros.
/// </summary>
public class MarieController : MonoBehaviour
{
    [Header("Deteccion de distancia")]
    public float fearRadius = 4f;   // Distancia para entrar en miedo
    public float calmRadius = 5f;   // Distancia para volver a Idle

    [Header("Referencias (opcional - se buscan automaticamente)")]
    public Transform player;

    private Animator _anim;
    private bool     _isScared = false;

    private static readonly int IsScaredHash = Animator.StringToHash("IsScared");

    void Start()
    {
        _anim = GetComponent<Animator>();
        if (_anim == null)
            _anim = GetComponentInChildren<Animator>();

        // Buscar al jugador automaticamente si no se asigno
        if (player == null)
        {
            var playerGO = GameObject.Find("Player1_Chan");
            if (playerGO != null)
                player = playerGO.transform;
        }

        if (player == null)
            Debug.LogWarning("[MarieController] Player1_Chan no encontrado. Asigna el Transform manualmente.");
    }

    void Update()
    {
        if (_anim == null || player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);

        if (!_isScared && dist < fearRadius)
        {
            _isScared = true;
            _anim.SetBool(IsScaredHash, true);
        }
        else if (_isScared && dist > calmRadius)
        {
            _isScared = false;
            _anim.SetBool(IsScaredHash, false);
        }
    }

#if UNITY_EDITOR
    // Dibuja los radios en la vista de escena para facilitar el ajuste
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, fearRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, calmRadius);
    }
#endif
}
