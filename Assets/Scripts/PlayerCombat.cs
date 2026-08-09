using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Ataque")]
    public float attackRange    = 4f;
    public int   attackDamage   = 1;
    public float attackCooldown = 0.8f;
    private float _attackTimer  = 0f;

    [Header("Controles")]
    public bool usarClickParaMover = false;

    [Header("Movimiento mouse")]
    public float mouseMoveSpeed = 5f;
    private Vector3 _targetPos;
    private bool    _movingToPos = false;

    private CharacterController      _cc;
    private UnityChan.UnityChanMover _mover;
    private Animator                 _anim;

    // marcador de destino — solo se crea si click-to-move está activo
    private GameObject _marker;

    private const float MAP_LIMIT = 250f;

    void Start()
    {
        _cc    = GetComponent<CharacterController>();
        _mover = GetComponent<UnityChan.UnityChanMover>();
        _anim  = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        _targetPos = transform.position;

        if (usarClickParaMover)
            CrearMarcador();
    }

    void CrearMarcador()
    {
        _marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _marker.name = "ClickMarker";
        _marker.transform.localScale = new Vector3(0.8f, 0.02f, 0.8f);
        Destroy(_marker.GetComponent<Collider>());

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader);
        mat.SetColor("_BaseColor", new Color(0.2f, 1f, 0.3f, 0.8f));
        _marker.GetComponent<Renderer>().material = mat;
        _marker.SetActive(false);
    }

    void Update()
    {
        _attackTimer -= Time.deltaTime;

        // Tecla J o botón de teclado → atacar
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            TriggerAttack();

        if (usarClickParaMover &&
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            ManejarClic();
        }

        if (_movingToPos && _mover != null)
        {
            Vector3 dir = _targetPos - transform.position;
            dir.y = 0f;
            if (dir.magnitude > 0.4f)
            {
                _mover.externalMoving = true;
                _mover.externalDir    = dir.normalized;
            }
            else
                StopMove();
        }
    }

    /// <summary>Llamado desde el botón de ataque de la UI móvil.</summary>
    public void TriggerAttack()
    {
        if (_attackTimer > 0f) return;
        _attackTimer = attackCooldown;
        Atacar(null);
    }

    void ManejarClic()
    {
        if (Camera.main == null) return;
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, 500f)) return;

        var enemy = hit.collider.GetComponent<EnemyPatrol>()
                ?? hit.collider.GetComponentInParent<EnemyPatrol>();
        if (enemy != null)
        {
            float d = Vector3.Distance(transform.position, enemy.transform.position);
            if (d <= attackRange && _attackTimer <= 0f)
                { _attackTimer = attackCooldown; Atacar(enemy); }
            else
                IrHacia(enemy.transform.position);
            return;
        }

        if (hit.collider.transform.IsChildOf(transform)) return;

        Vector3 dest = hit.point;
        if (Mathf.Abs(dest.x) > MAP_LIMIT || Mathf.Abs(dest.z) > MAP_LIMIT) return;

        UnityEngine.AI.NavMeshHit navHit;
        bool navOK = UnityEngine.AI.NavMesh.SamplePosition(
            dest, out navHit, 3f, UnityEngine.AI.NavMesh.AllAreas);
        if (!navOK) return;

        IrHacia(navHit.position);
    }

    void IrHacia(Vector3 pos)
    {
        _targetPos   = new Vector3(pos.x, transform.position.y, pos.z);
        _movingToPos = true;
        if (_marker != null)
        {
            _marker.transform.position = new Vector3(pos.x, pos.y + 0.05f, pos.z);
            _marker.SetActive(true);
        }
    }

    void StopMove()
    {
        _movingToPos = false;
        if (_mover != null) { _mover.externalMoving = false; _mover.externalDir = Vector3.zero; }
        if (_marker != null) _marker.SetActive(false);
    }

    void Atacar(EnemyPatrol objetivo)
    {
        if (_anim != null)
            _anim.SetTrigger("Attack");

        StopMove();
        if (objetivo != null) { objetivo.TakeDamage(attackDamage); return; }

        foreach (var h in Physics.OverlapSphere(transform.position + transform.forward * 1.5f, attackRange))
        {
            var ep = h.GetComponent<EnemyPatrol>() ?? h.GetComponentInParent<EnemyPatrol>();
            if (ep != null) ep.TakeDamage(attackDamage);
        }
    }
}
