using UnityEngine;

// Este script maneja input de teclado legacy (WASD).
// Si UnityChanMover está presente en el mismo objeto, le cede todo el control
// para evitar conflictos de animación y movimiento doble con el joystick móvil.
public class Heroe : MonoBehaviour
{
    [Header("Movimiento")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 10f;

    [Header("Gravedad")]
    public float gravity = -20f;

    private CharacterController controller;
    private Animator anim;
    private Vector3 velocity;
    private bool _deferToMover;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();
        // Si UnityChanMover está activo, este script no hace nada
        var mover = GetComponent<UnityChan.UnityChanMover>();
        _deferToMover = mover != null && mover.enabled;
        if (_deferToMover)
            Debug.Log("[Heroe] UnityChanMover detectado — Heroe cede control de movimiento y animación.");
    }

    void Update()
    {
        if (_deferToMover) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        Vector3 move = new Vector3(h, 0, v);

        bool isMoving = move.magnitude > 0.1f;
        bool isRunning = Input.GetKey(KeyCode.LeftShift);

        if (anim != null)
        {
            anim.Play(isMoving
                ? (isRunning ? "Running@loop" : "Walking@loop")
                : "Standing@loop");
        }

        if (Camera.main != null)
        {
            Vector3 camForward = Camera.main.transform.forward;
            Vector3 camRight = Camera.main.transform.right;
            camForward.y = 0;
            camRight.y = 0;
            move = camForward.normalized * v + camRight.normalized * h;
        }

        if (isMoving)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(move),
                rotationSpeed * Time.deltaTime);
        }

        float speed = isRunning ? runSpeed : walkSpeed;
        controller.Move(move.normalized * speed * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}