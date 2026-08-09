using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityChan
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    public class UnityChanMover : MonoBehaviour
    {
        [Header("Velocidad")]
        public float moveSpeed   = 3f;
        public float runSpeed    = 6f;
        public float rotateSpeed = 8f;
        public float turnSpeed   = 160f;
        public float jumpPower   = 6f;

        [Header("Joystick Movil")]
        public MyOnScreenJoystick joystick;
        [Range(0.7f,1f)]
        public float sprintJoystickThreshold = 0.85f;


        [HideInInspector] public bool    externalMoving = false;
        [HideInInspector] public Vector3 externalDir    = Vector3.zero;

        private CharacterController _cc;
        private Animator            _anim;
        private float               _yVel     = 0f;
        private bool                _grounded = false;
        private float               _groundY  = 0f;
        private Vector3             _lastGroundPos;
        private float               _airTime  = 0f;

        private const float GRAVITY = -22f;
        private const float SNAP    = -3f;

        private InputAction _move;
        private InputAction _jump;
        private InputAction _sprint;

        void Start()
        {
            _cc            = GetComponent<CharacterController>();
            _anim          = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            _lastGroundPos = transform.position;
            BuscarAcciones();
            if (_anim == null) Debug.LogWarning("[UnityChanMover] Animator no encontrado en " + gameObject.name);
        }

        void BuscarAcciones()
        {
            foreach (var pi in FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
            {
                var map = pi.actions?.FindActionMap("Player", false);
                if (map == null) continue;
                _move   = map.FindAction("Move",   false);
                _jump   = map.FindAction("Jump",   false);
                _sprint = map.FindAction("Sprint", false);
                map.Enable();
                return;
            }
        }

        void Update()
        {
            // Recuperar si cae
            if (transform.position.y < -5f || _airTime > 3f)
            {
                Recuperar();
                return;
            }

            // Detectar suelo — ignorar el propio CharacterController
            DetectarSuelo();

            // Input — solo joystick (juego mobile)
            Vector2 raw = joystick != null ? joystick.Direction : Vector2.zero;

            bool joystickSprint = joystick != null && raw.sqrMagnitude >= sprintJoystickThreshold * sprintJoystickThreshold;
            bool sprint = joystickSprint;

            // Movimiento relativo a la cámara (estilo PUBG Mobile):
            // joystick arriba   = avanzar hacia donde apunta la cámara
            // joystick derecha  = moverse a la derecha de la cámara
            // Al mover la cámara con el dedo derecho cambia el "adelante" del joystick.
            Vector3 dir;
            if (raw.sqrMagnitude > 0.01f && Camera.main != null)
            {
                Vector3 camFwd = Camera.main.transform.forward; camFwd.y = 0f; camFwd.Normalize();
                Vector3 camRgt = Camera.main.transform.right;   camRgt.y = 0f; camRgt.Normalize();
                dir = camFwd * raw.y + camRgt * raw.x;
            }
            else
                dir = new Vector3(raw.x, 0f, raw.y);

            if (externalMoving && dir.sqrMagnitude < 0.01f)
                dir = externalDir;
            dir = Vector3.ClampMagnitude(dir, 1f);

            // Rotar el personaje para que mire hacia donde se mueve
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), rotateSpeed * Time.deltaTime);

            // Gravedad
            if (_grounded)
            {
                _lastGroundPos = transform.position;
                _airTime       = 0f;
                if (_yVel < 0f) _yVel = SNAP;

                bool doJump = MobileJumpButton.JumpPressed;
                if (doJump) _yVel = jumpPower;
            }
            else
            {
                _yVel    += GRAVITY * Time.deltaTime;
                _yVel     = Mathf.Max(_yVel, GRAVITY);
                _airTime += Time.deltaTime;
            }

            // Mover
            float speed = sprint ? runSpeed : moveSpeed;
            _cc.Move((dir * speed + Vector3.up * _yVel) * Time.deltaTime);

            // Snap al suelo si flota ligeramente
            if (_grounded && _yVel <= 0f)
            {
                float sc      = transform.localScale.y;
                float wBot    = transform.position.y + _cc.center.y * sc - (_cc.height * sc) / 2f;
                float gap     = wBot - _groundY;
                if (gap > 0.001f && gap < 0.12f)
                {
                    _cc.enabled = false;
                    transform.position = new Vector3(
                        transform.position.x,
                        transform.position.y - gap + 0.001f,
                        transform.position.z);
                    _cc.enabled = true;
                }
            }

            // Animator — Play directo solo si estamos en un estado de movimiento.
            // Si el Animator está en Attack/Hit/Dead, no interrumpir.
            bool moving = dir.sqrMagnitude > 0.01f;
            bool airborne = !_cc.isGrounded && _yVel > 0.5f;

            var curState = _anim.GetCurrentAnimatorStateInfo(0);
            bool esEstadoMovimiento = curState.IsName("Standing@loop")
                                   || curState.IsName("Walking@loop")
                                   || curState.IsName("Running@loop")
                                   || curState.IsName("Jumping@loop");

            // Solo actualizar movimiento si estamos en un estado de movimiento
            // y NO estamos en una transición (ej: Walking→Attack).
            if (esEstadoMovimiento && !_anim.IsInTransition(0))
            {
                if (airborne)
                    _anim.Play("Jumping@loop");
                else if (moving && sprint)
                    _anim.Play("Running@loop");
                else if (moving)
                    _anim.Play("Walking@loop");
                else
                    _anim.Play("Standing@loop");
            }

            _anim.SetBool("Run", sprint && moving);
            _anim.SetBool("Move", moving);
        }

        void DetectarSuelo()
        {
            float sc     = transform.localScale.y;
            float wBot   = transform.position.y + _cc.center.y * sc - (_cc.height * sc) / 2f;
            Vector3 orig = new Vector3(transform.position.x, wBot + 0.05f, transform.position.z);

            // Usar QueryTriggerInteraction.Ignore y excluir el CharacterController
            // usando un OverlapSphere para encontrar solo BoxColliders del suelo
            // Alternativa: usar layerMask calculado en tiempo real
            int mask = ~(1 << gameObject.layer);  // excluir layer propio
            if (mask == ~0) mask = LayerMask.GetMask("Default");  // fallback

            RaycastHit hit;
            _grounded = Physics.Raycast(orig, Vector3.down, out hit, 0.2f,
                mask, QueryTriggerInteraction.Ignore);

            if (_grounded)
                _groundY = hit.point.y;
        }

        void Recuperar()
        {
            _cc.enabled = false;
            transform.position = _lastGroundPos;
            _cc.enabled = true;
            _yVel     = 0f;
            _airTime  = 0f;
            _grounded = true;
            externalMoving = false;
            externalDir    = Vector3.zero;
        }
    }
}