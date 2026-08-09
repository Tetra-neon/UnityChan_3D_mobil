using UnityEngine;
using UnityEngine.UI;

public class MyOnScreenJoystick : MonoBehaviour
{
    [Header("Referencias (asignar en Inspector)")]
    public RectTransform fondo;
    public RectTransform stick;

    [Header("Comportamiento")]
    [Range(30f, 150f)] public float radio = 70f;

    [Header("Transparencia")]
    [Range(0f, 1f)] public float alphaOculto  = 0f;
    [Range(0f, 1f)] public float alphaVisible = 0.75f;

    public Vector2 Direction => _dir;

    private Vector2     _dir          = Vector2.zero;
    private Vector2     _originScreen = Vector2.zero;
    private int         _touchId      = -1;
    private bool        _mouseHeld    = false;
    private Canvas      _canvas;
    private Camera      _cam;
    private Vector2     _defaultFondo;
    private Vector2     _defaultStick;
    private CanvasGroup _cgFondo;
    private CanvasGroup _cgStick;

    void Start()
    {
        _canvas = GetComponentInParent<Canvas>();
        _cam    = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                  ? _canvas.worldCamera : null;

        if (fondo != null)
        {
            _defaultFondo = fondo.anchoredPosition;
            _cgFondo = fondo.GetComponent<CanvasGroup>() ?? fondo.gameObject.AddComponent<CanvasGroup>();
        }
        if (stick != null)
        {
            _defaultStick = stick.anchoredPosition;
            _cgStick = stick.GetComponent<CanvasGroup>() ?? stick.gameObject.AddComponent<CanvasGroup>();
        }

        Ocultar();
    }

    void Update()
    {
        if (Input.touchCount > 0) ProcesarTouches();
        else                       ProcesarMouse();
    }

    void ProcesarTouches()
    {
        if (_mouseHeld) { _mouseHeld = false; _dir = Vector2.zero; Ocultar(); }

        foreach (Touch t in Input.touches)
        {
            if (_touchId == -1 && t.phase == TouchPhase.Began
                && t.position.x < Screen.width * 0.5f)
            {
                _touchId = t.fingerId;
                Iniciar(t.position);
            }
            else if (t.fingerId == _touchId)
            {
                if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    Mover(t.position);
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    Soltar();
            }
        }
    }

    void ProcesarMouse()
    {
        Vector2 mp = Input.mousePosition;
        if (!_mouseHeld && Input.GetMouseButtonDown(0) && mp.x < Screen.width * 0.5f)
        {
            _mouseHeld = true;
            Iniciar(mp);
        }
        else if (_mouseHeld)
        {
            if (Input.GetMouseButton(0)) Mover(Input.mousePosition);
            else                          Soltar();
        }
    }

    void Iniciar(Vector2 screenPos)
    {
        _originScreen = screenPos;

        if (fondo != null && _canvas != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.GetComponent<RectTransform>(), screenPos, _cam, out Vector2 local);
            fondo.anchoredPosition = local;
        }
        if (stick != null && fondo != null)
            stick.anchoredPosition = fondo.anchoredPosition;

        Mostrar();
        _dir = Vector2.zero;
    }

    void Mover(Vector2 screenPos)
    {
        if (fondo == null || stick == null || _canvas == null) return;

        // Direction from raw screen-pixel delta — works regardless of canvas transforms
        float scale       = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
        float radioPixels = radio * scale;
        Vector2 delta     = Vector2.ClampMagnitude(screenPos - _originScreen, radioPixels);
        _dir = delta / radioPixels;

        // Visual stick position
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.GetComponent<RectTransform>(), screenPos, _cam, out Vector2 curLocal);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.GetComponent<RectTransform>(), _originScreen, _cam, out Vector2 oriLocal);
        Vector2 visualOffset = Vector2.ClampMagnitude(curLocal - oriLocal, radio);
        stick.anchoredPosition = fondo.anchoredPosition + visualOffset;
    }

    void Soltar()
    {
        _touchId   = -1;
        _mouseHeld = false;
        _dir       = Vector2.zero;
        if (fondo != null) fondo.anchoredPosition = _defaultFondo;
        if (stick != null) stick.anchoredPosition = _defaultStick;
        Ocultar();
    }

    void Mostrar()
    {
        if (_cgFondo != null) _cgFondo.alpha = alphaVisible;
        if (_cgStick != null) _cgStick.alpha = alphaVisible;
    }

    void Ocultar()
    {
        if (_cgFondo != null) _cgFondo.alpha = alphaOculto;
        if (_cgStick != null) _cgStick.alpha = alphaOculto;
    }
}
