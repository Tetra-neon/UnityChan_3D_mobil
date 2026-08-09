using UnityEngine;

/// <summary>
/// Cámara estilo MOBA (League of Legends):
/// - Sigue a Chan por defecto
/// - Clic derecho + arrastrar: rotar cámara
/// - Scroll rueda: zoom in/out
/// - Mover mouse al borde de pantalla: desplazar cámara (edge scroll)
/// - Espacio: volver a centrar en Chan
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Posición")]
    public float distance    = 18f;
    public float minDistance = 8f;
    public float maxDistance = 30f;
    public float height      = 12f;
    public float pitch       = 45f;   // ángulo vertical fijo (vista isométrica)

    [Header("Suavidad")]
    public float posSmooth  = 8f;
    public float zoomSmooth = 6f;

    [Header("Rotación clic derecho")]
    public float rotateSpeed = 150f;

    [Header("Edge Scrolling (borde de pantalla)")]
    public bool  edgeScrollEnabled = true;
    public float edgeScrollSpeed   = 25f;
    public float edgeSize          = 20f;   // píxeles desde el borde

    [Header("Límites del mapa")]
    public float mapLimit = 55f;   // no salir más allá de ±55m

    // Internos
    private float   _yaw          = 0f;
    private float   _currentDist;
    private Vector3 _pivotPos;       // punto al que mira la cámara
    private bool    _freeCam        = false;  // true = no sigue a Chan
    private bool    _isDragging     = false;
    private Vector3 _dragOrigin;

    void Start()
    {
        _currentDist = distance;
        _pivotPos    = target != null ? target.position : Vector3.zero;
        _yaw         = 225f;   // ángulo inicial isométrico (vista desde atrás-izquierda)
    }

    void LateUpdate()
    {
        if (!target) return;

        HandleZoom();
        HandleRotation();
        HandleEdgeScroll();

        // Espacio = volver a Chan
        if (Input.GetKeyDown(KeyCode.Space))
        {
            _freeCam = false;
            _pivotPos = target.position;
        }

        // Si no está en modo libre, seguir a Chan suavemente
        if (!_freeCam)
            _pivotPos = Vector3.Lerp(_pivotPos, target.position, posSmooth * Time.deltaTime);

        // Limitar a los bordes del mapa
        _pivotPos.x = Mathf.Clamp(_pivotPos.x, -mapLimit, mapLimit);
        _pivotPos.z = Mathf.Clamp(_pivotPos.z, -mapLimit, mapLimit);

        // Calcular posición de la cámara
        _currentDist = Mathf.Lerp(_currentDist, distance, zoomSmooth * Time.deltaTime);

        Quaternion rot     = Quaternion.Euler(pitch, _yaw, 0f);
        Vector3    offset  = rot * new Vector3(0f, 0f, -_currentDist);
        Vector3    desired = _pivotPos + Vector3.up * height * 0.3f + offset;

        // Anti-clipping
        Vector3 from = _pivotPos + Vector3.up * height * 0.3f;
        Vector3 dir  = (desired - from).normalized;
        float   dist = Vector3.Distance(from, desired);
        if (Physics.Raycast(from, dir, out RaycastHit hit, dist,
            ~LayerMask.GetMask("Ignore Raycast"), QueryTriggerInteraction.Ignore))
            desired = hit.point - dir * 0.3f;

        transform.position = Vector3.Lerp(transform.position, desired, posSmooth * Time.deltaTime);
        transform.LookAt(_pivotPos + Vector3.up * 1.2f);
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
            distance = Mathf.Clamp(distance - scroll * 5f, minDistance, maxDistance);
    }

    void HandleRotation()
    {
        // Clic derecho: rotar cámara
        if (Input.GetMouseButtonDown(1)) _isDragging = true;
        if (Input.GetMouseButtonUp(1))   _isDragging = false;

        if (_isDragging)
            _yaw += Input.GetAxis("Mouse X") * rotateSpeed * Time.deltaTime;
    }

    void HandleEdgeScroll()
    {
        if (!edgeScrollEnabled) return;

        Vector3 mousePos = Input.mousePosition;
        float   screenW  = Screen.width;
        float   screenH  = Screen.height;

        // Solo funciona si el mouse está dentro de la ventana
        if (mousePos.x < 0 || mousePos.x > screenW ||
            mousePos.y < 0 || mousePos.y > screenH) return;

        Vector3 moveDir = Vector3.zero;

        // Calcular direcciones según la rotación actual de la cámara (ignora pitch)
        Quaternion flatRot = Quaternion.Euler(0f, _yaw, 0f);
        Vector3    forward = flatRot * Vector3.forward;
        Vector3    right   = flatRot * Vector3.right;

        if (mousePos.x <= edgeSize)               moveDir -= right;
        if (mousePos.x >= screenW - edgeSize)     moveDir += right;
        if (mousePos.y <= edgeSize)               moveDir -= forward;
        if (mousePos.y >= screenH - edgeSize)     moveDir += forward;

        if (moveDir.sqrMagnitude > 0.01f)
        {
            _freeCam   = true;   // desactivar seguimiento automático
            _pivotPos += moveDir.normalized * edgeScrollSpeed * Time.deltaTime;
        }
    }
}