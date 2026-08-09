using UnityEngine;

/// <summary>
/// Cámara tercera persona — compatible PC (mouse derecho) y Android (touch zona derecha).
/// La mitad derecha de la pantalla arrastra la cámara libremente con inercia suave.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ThirdPersonCameraOrbit : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform target;
    public Vector3   pivotOffset = new Vector3(0f, 1.2f, 0f);

    [Header("Distancia")]
    public float distance    = 6f;
    public float minDistance = 2f;
    public float maxDistance = 14f;
    public float zoomSpeed   = 4f;
    public float zoomDamping = 8f;

    [Header("Rotacion")]
    public float sensitivityX  = 180f;
    public float sensitivityY  = 120f;
    public float minPitch      = -10f;
    public float maxPitch      =  55f;

    [Header("Suavizado")]
    public float followSmooth   = 10f;
    public float rotationSmooth = 12f;

    [Header("Inercia camara movil")]
    [Range(0f, 20f)] public float inertiaDamping = 8f;

    [Header("Colision")]
    public float     collisionRadius = 0.25f;
    public LayerMask collisionMask   = ~0;

    private float      _yaw;
    private float      _pitch        = 18f;
    private float      _targetDist;
    private float      _currentDist;
    private Vector3    _pivotCurrent;
    private Quaternion _rotCurrent;

    private float _inertiaYaw;
    private float _inertiaPitch;

    private int     _activeTouchId  = -1;
    private Vector2 _lastTouchPos;
    private bool    _isDragging;

    void Awake()
    {
        _targetDist  = distance;
        _currentDist = distance;

        if (target == null)
        {
            var p = GameObject.Find("Player1_Chan");
            if (p != null) target = p.transform;
        }

        if (target != null)
            _pivotCurrent = target.position + pivotOffset;

        _yaw        = transform.eulerAngles.y;
        _rotCurrent = Quaternion.Euler(_pitch, _yaw, 0f);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (Time.timeScale < 0.01f) return;

        HandleInput();
        ApplyInertia();
        HandleZoom();
        UpdatePosition();
    }

    void HandleInput()
    {
        // ── TOUCH (Android) ─────────────────────────────────────
        if (Input.touchCount > 0)
        {
            foreach (Touch t in Input.touches)
            {
                bool isRightSide = t.position.x > Screen.width * 0.5f;
                if (!isRightSide) continue;

                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t.fingerId))
                    continue;

                if (t.phase == TouchPhase.Began && _activeTouchId == -1)
                {
                    _activeTouchId = t.fingerId;
                    _lastTouchPos  = t.position;
                    _isDragging    = true;
                    _inertiaYaw    = 0f;
                    _inertiaPitch  = 0f;
                }
                else if (t.phase == TouchPhase.Moved && t.fingerId == _activeTouchId)
                {
                    Vector2 delta = t.position - _lastTouchPos;
                    ApplyDelta(delta);
                    _inertiaYaw   = delta.x * sensitivityX * 0.016f;
                    _inertiaPitch = delta.y * sensitivityY * 0.016f;
                    _lastTouchPos = t.position;
                }
                else if ((t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                         && t.fingerId == _activeTouchId)
                {
                    _activeTouchId = -1;
                    _isDragging    = false;
                }
            }

            // Pinch-to-zoom con dos dedos
            if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                float prevDist = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
                float currDist = (t0.position - t1.position).magnitude;
                _targetDist += (prevDist - currDist) * 0.02f;
                _targetDist  = Mathf.Clamp(_targetDist, minDistance, maxDistance);
            }
        }
        // ── MOUSE (PC / Editor) ─────────────────────────────────
        else if (Input.GetMouseButton(1))
        {
            if (!_isDragging)
            {
                _isDragging   = true;
                _inertiaYaw   = 0f;
                _inertiaPitch = 0f;
            }
            float mx = Input.GetAxis("Mouse X");
            float my = Input.GetAxis("Mouse Y");
            _yaw   += mx * sensitivityX * Time.deltaTime;
            _pitch -= my * sensitivityY * Time.deltaTime;
            _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }
        else
        {
            _isDragging = false;
        }
    }

    void ApplyDelta(Vector2 screenDelta)
    {
        float dt    = Time.deltaTime > 0f ? Time.deltaTime : 0.016f;
        float dpi   = Screen.dpi > 0f ? Screen.dpi : 160f;
        float scale = 160f / dpi;

        _yaw   += screenDelta.x * sensitivityX * scale * dt;
        _pitch -= screenDelta.y * sensitivityY * scale * dt;
        _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);
    }

    void ApplyInertia()
    {
        if (_isDragging) return;
        if (Mathf.Abs(_inertiaYaw) < 0.05f && Mathf.Abs(_inertiaPitch) < 0.05f)
        {
            _inertiaYaw   = 0f;
            _inertiaPitch = 0f;
            return;
        }
        _yaw   += _inertiaYaw;
        _pitch -= _inertiaPitch;
        _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);

        float factor  = inertiaDamping * Time.deltaTime;
        _inertiaYaw   = Mathf.Lerp(_inertiaYaw,   0f, factor);
        _inertiaPitch = Mathf.Lerp(_inertiaPitch, 0f, factor);
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            _targetDist -= scroll * zoomSpeed;
            _targetDist  = Mathf.Clamp(_targetDist, minDistance, maxDistance);
        }
        _currentDist = Mathf.Lerp(_currentDist, _targetDist, Time.deltaTime * zoomDamping);
    }

    void UpdatePosition()
    {
        Vector3 desiredPivot = target.position + pivotOffset;
        _pivotCurrent = Vector3.Lerp(_pivotCurrent, desiredPivot, Time.deltaTime * followSmooth);

        Quaternion desiredRot = Quaternion.Euler(_pitch, _yaw, 0f);
        _rotCurrent = Quaternion.Slerp(_rotCurrent, desiredRot, Time.deltaTime * rotationSmooth);

        Vector3 dir  = _rotCurrent * Vector3.back;
        float   dist = CheckCollision(_pivotCurrent, dir, _currentDist);

        transform.position = _pivotCurrent + dir * dist;
        transform.LookAt(_pivotCurrent, Vector3.up);
    }

    float CheckCollision(Vector3 pivot, Vector3 direction, float wantedDist)
    {
        RaycastHit hit;
        if (Physics.SphereCast(pivot, collisionRadius, direction, out hit, wantedDist,
                               collisionMask, QueryTriggerInteraction.Ignore))
        {
            float safe = hit.distance - collisionRadius * 0.5f;
            return Mathf.Max(safe, minDistance * 0.3f);
        }
        return wantedDist;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (target == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(target.position + pivotOffset, 0.18f);
        Gizmos.DrawLine(target.position + pivotOffset, transform.position);
    }
#endif
}
