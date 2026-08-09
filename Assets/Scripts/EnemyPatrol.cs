using UnityEngine;
using UnityEngine.AI;
using System;

public class EnemyPatrol : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack, Dead }

    [Header("Patrullaje")]
    public float patrolDistance = 10f;
    public float patrolSpeed    = 2f;

    [Header("Deteccion")]
    public float detectionRange = 12f;
    public float chaseSpeed     = 3.5f;

    [Header("Ataque")]
    public float attackRange       = 3.5f;
    public float attackCooldownMin = 2f;
    public float attackCooldownMax = 4f;

    [Header("Combate")]
    public int maxHP        = 5;
    public int damageToChan = 1;

    [Header("Referencias")]
    public Transform player;

    /// <summary>Evento: (hpActual, hpMaximo). Suscribirse desde DragonHPBar.</summary>
    public event Action<int, int> OnHealthChanged;

    private State    _state      = State.Patrol;
    private Animator _anim;
    private NavMeshAgent _agent;

    private Vector3  _startPos;
    private Vector3  _patrolPointA;
    private Vector3  _patrolPointB;
    private bool     _goingToB = true;

    private float    _attackTimer = 0f;
    private float    _clipTimer   = 0f;
    private string   _curClip     = "";
    private int      _hp;
    private bool     _isAttacking = false;

    // Hit flash
    private Renderer[] _renderers;
    private Color[]    _originalColors;
    private static readonly Color HIT_COLOR = new Color(1f, 0.2f, 0.2f);

    const string CLIP_WALK      = "Walk";
    const string CLIP_RUN       = "Run";
    const string CLIP_BASIC_ATK = "Basic Attack";
    const string CLIP_CLAW_ATK  = "Claw Attack";
    const string CLIP_FLAME_ATK = "Flame Attack";
    const string CLIP_GET_HIT   = "Get Hit";
    const string CLIP_DIE       = "Die";

    void Start()
    {
        _hp    = maxHP;
        _anim  = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        _agent = GetComponent<NavMeshAgent>();

        if (_agent)
        {
            _agent.speed = patrolSpeed;
            _agent.stoppingDistance = attackRange - 0.5f;
        }

        _startPos     = transform.position;
        _patrolPointA = new Vector3(_startPos.x - patrolDistance, _startPos.y, _startPos.z);
        _patrolPointB = new Vector3(_startPos.x + patrolDistance, _startPos.y, _startPos.z);

        if (!player)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) player = p.transform;
        }

        // Cachear renderers para hit flash
        _renderers = GetComponentsInChildren<Renderer>();
        _originalColors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i].material.HasProperty("_BaseColor"))
                _originalColors[i] = _renderers[i].material.GetColor("_BaseColor");
            else if (_renderers[i].material.HasProperty("_Color"))
                _originalColors[i] = _renderers[i].material.GetColor("_Color");
            else
                _originalColors[i] = Color.white;
        }

        transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        PlayClip(CLIP_WALK);
    }

    void Update()
    {
        if (_state == State.Dead) return;
        _attackTimer -= Time.deltaTime;
        _clipTimer   -= Time.deltaTime;

        float dist = DistToPlayer();

        switch (_state)
        {
            case State.Patrol: UpdatePatrol(dist); break;
            case State.Chase:  UpdateChase(dist);  break;
            case State.Attack: UpdateAttack(dist); break;
        }
    }

    // ─── PATRULLAJE ───────────────────────────────────────────
    void UpdatePatrol(float dist)
    {
        Vector3 target = _goingToB ? _patrolPointB : _patrolPointA;

        if (_agent)
        {
            _agent.speed = patrolSpeed;
            bool arrived = !_agent.pathPending
                        && _agent.remainingDistance <= _agent.stoppingDistance + 0.5f;
            if (!_agent.hasPath || arrived)
                _agent.SetDestination(target);
            if (arrived)
                _goingToB = !_goingToB;
        }

        if (_clipTimer <= 0f) PlayClip(CLIP_WALK);
        if (dist <= detectionRange) EnterChase();
    }

    // ─── PERSECUCION ─────────────────────────────────────────
    void UpdateChase(float dist)
    {
        if (!player) return;
        if (_agent)
        {
            _agent.speed = chaseSpeed;
            _agent.SetDestination(player.position);
        }
        FacePlayer();
        if (_clipTimer <= 0f) PlayClip(CLIP_RUN);
        if (dist <= attackRange)         EnterAttack();
        else if (dist > detectionRange * 1.5f) EnterPatrol();
    }

    // ─── ATAQUE ──────────────────────────────────────────────
    void UpdateAttack(float dist)
    {
        if (!player) return;
        if (_agent) _agent.ResetPath();
        FacePlayer();

        if (dist > attackRange * 1.4f) { EnterChase(); return; }

        if (!_isAttacking && _attackTimer <= 0f)
        {
            Vector3 toPlayer = (player.position - transform.position).normalized;
            if (Vector3.Dot(transform.forward, toPlayer) > 0.6f)
                LaunchAttack();
        }
    }

    void LaunchAttack()
    {
        _isAttacking = true;
        float roll = UnityEngine.Random.value;
        string clip; float duration;
        if      (roll < 0.50f) { clip = CLIP_BASIC_ATK; duration = 1.2f; }
        else if (roll < 0.80f) { clip = CLIP_FLAME_ATK; duration = 2.7f; }
        else                   { clip = CLIP_CLAW_ATK;  duration = 3.0f; }

        PlayClip(clip, duration);
        Invoke(nameof(DealDamage),     duration * 0.4f);
        Invoke(nameof(AttackFinished), duration);
        _attackTimer = UnityEngine.Random.Range(attackCooldownMin, attackCooldownMax);
    }

    void DealDamage()
    {
        if (_state == State.Dead) return;
        if (DistToPlayer() <= attackRange * 1.5f)
        {
            var gc = player?.GetComponent<GameController>();
            if (gc) gc.TakeDamage(damageToChan);
        }
    }

    void AttackFinished() { _isAttacking = false; }

    // ─── DAÑO ────────────────────────────────────────────────
    public void TakeDamage(int dmg)
    {
        if (_state == State.Dead) return;
        _hp -= dmg;
        _hp  = Mathf.Max(_hp, 0);

        CancelInvoke(nameof(DealDamage));
        CancelInvoke(nameof(AttackFinished));
        _isAttacking = false;

        OnHealthChanged?.Invoke(_hp, maxHP);

        StartCoroutine(HitFlash());

        if (_hp <= 0) Die();
        else
        {
            PlayClip(CLIP_GET_HIT, 1.3f);
            Invoke(nameof(EnterChaseDelayed), 1.3f);
        }
    }

    System.Collections.IEnumerator HitFlash()
    {
        SetFlashColor(HIT_COLOR);
        yield return new WaitForSeconds(0.12f);
        RestoreColors();
    }

    void SetFlashColor(Color c)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null) continue;
            if (_renderers[i].material.HasProperty("_BaseColor"))
                _renderers[i].material.SetColor("_BaseColor", c);
            else if (_renderers[i].material.HasProperty("_Color"))
                _renderers[i].material.SetColor("_Color", c);
        }
    }

    void RestoreColors()
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null) continue;
            if (_renderers[i].material.HasProperty("_BaseColor"))
                _renderers[i].material.SetColor("_BaseColor", _originalColors[i]);
            else if (_renderers[i].material.HasProperty("_Color"))
                _renderers[i].material.SetColor("_Color", _originalColors[i]);
        }
    }

    void EnterChaseDelayed() { if (_state != State.Dead) EnterChase(); }

    // ─── MUERTE ──────────────────────────────────────────────
    void Die()
    {
        _state = State.Dead;
        CancelInvoke();
        RestoreColors();
        PlayClip(CLIP_DIE, 3f);
        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
        Destroy(gameObject, 3.5f);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayVictoryMusic();
    }

    // ─── CAMBIOS DE ESTADO ────────────────────────────────────
    void EnterPatrol()
    {
        _state = State.Patrol;
        PlayClip(CLIP_WALK);
        AudioManager.Instance?.PlayExplorationMusic();
    }

    void EnterChase()
    {
        _state = State.Chase;
        PlayClip(CLIP_RUN);
        AudioManager.Instance?.PlayBattleMusic();
    }

    void EnterAttack()
    {
        _state       = State.Attack;
        _isAttacking = false;
        _attackTimer = 0f;
        AudioManager.Instance?.PlayBattleMusic();
    }

    // ─── HELPERS ─────────────────────────────────────────────
    void FacePlayer()
    {
        if (!player) return;
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 5f * Time.deltaTime);
    }

    float DistToPlayer()
    {
        if (!player) return float.MaxValue;
        Vector3 a = transform.position; a.y = 0f;
        Vector3 b = player.position;    b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void PlayClip(string clip, float duration = 0.5f)
    {
        if (!_anim) return;
        if (_isAttacking && clip != CLIP_GET_HIT && clip != CLIP_DIE) return;
        if (_curClip == clip && _clipTimer > 0f) return;

        // Verificar que el estado existe antes de reproducir (sin try/catch)
        if (_anim.HasState(0, Animator.StringToHash(clip)))
        {
            _curClip   = clip;
            _clipTimer = duration;
            _anim.Play(clip, 0, 0f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 o = Application.isPlaying ? _startPos : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(o - Vector3.right * patrolDistance, o + Vector3.right * patrolDistance);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
