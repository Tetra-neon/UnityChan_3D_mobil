using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Mantiene al jugador y al dragón dentro de los límites del mapa.
/// Si llegan al borde, los devuelve suavemente hacia dentro.
/// Similar a Zelda: Breath of the Wild — mapa abierto con límite invisible.
/// </summary>
public class MapBoundary : MonoBehaviour
{
    [Header("Límites del mapa (units desde el centro)")]
    public float boundaryRadius = 260f;   // radio máximo permitido
    public float pushBackRadius = 240f;   // desde donde empieza a empujar

    [Header("Fuerza de retroceso")]
    public float pushStrength = 12f;

    [Header("Referencia al jugador")]
    public Transform player;

    private CharacterController _playerCC;
    private NavMeshAgent         _dragonAgent;

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.Find("Player1_Chan");
            if (p != null)
            {
                player     = p.transform;
                _playerCC  = p.GetComponent<CharacterController>();
            }
        }

        var dragon = GameObject.Find("Enemy_Dragon");
        if (dragon != null)
            _dragonAgent = dragon.GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        ClampEntity(player?.gameObject, ref _playerCC);
        if (_dragonAgent != null)
            ClampDragon();
    }

    void ClampEntity(GameObject go, ref CharacterController cc)
    {
        if (go == null) return;
        Vector3 pos    = go.transform.position;
        Vector2 flat   = new Vector2(pos.x, pos.z);
        float   dist   = flat.magnitude;

        if (dist > boundaryRadius)
        {
            // Teleportar de vuelta al borde
            Vector2 clamped = flat.normalized * (boundaryRadius - 2f);
            Vector3 newPos  = new Vector3(clamped.x, pos.y, clamped.y);
            if (cc != null)
            {
                cc.enabled        = false;
                go.transform.position = newPos;
                cc.enabled        = true;
            }
            else
            {
                go.transform.position = newPos;
            }
        }
        else if (dist > pushBackRadius && cc != null)
        {
            // Empujar suavemente hacia el centro
            Vector3 pushDir    = new Vector3(-flat.x, 0, -flat.y).normalized;
            float   pushAmount = (dist - pushBackRadius) / (boundaryRadius - pushBackRadius);
            cc.Move(pushDir * pushStrength * pushAmount * Time.deltaTime);
        }
    }

    void ClampDragon()
    {
        Vector3 pos  = _dragonAgent.transform.position;
        Vector2 flat = new Vector2(pos.x, pos.z);
        float   dist = flat.magnitude;

        if (dist > boundaryRadius - 5f)
        {
            // Redirigir al centro
            Vector3 center = Vector3.zero;
            _dragonAgent.SetDestination(center);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.3f);
        DrawCircle(Vector3.zero, boundaryRadius, 64);
        Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
        DrawCircle(Vector3.zero, pushBackRadius, 64);
    }

    void DrawCircle(Vector3 center, float radius, int segments)
    {
        float step = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float a1 = i * step * Mathf.Deg2Rad;
            float a2 = (i + 1) * step * Mathf.Deg2Rad;
            Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
            Vector3 p2 = center + new Vector3(Mathf.Cos(a2) * radius, 0, Mathf.Sin(a2) * radius);
            Gizmos.DrawLine(p1, p2);
        }
    }
#endif
}
