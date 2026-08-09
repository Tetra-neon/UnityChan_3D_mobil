using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Herramienta de editor: construye la UI móvil completa en GameScene.
/// Menu: Tools/Mobile/Build Mobile UI
/// </summary>
public static class MobileUIBuilder
{
    [MenuItem("Tools/Mobile/Build Mobile UI")]
    public static void BuildMobileUI()
    {
        var canvas = GameObject.Find("GameCanvas");
        if (canvas == null)
        {
            Debug.LogError("[MobileUI] No se encontró GameCanvas en la escena.");
            return;
        }

        // ── Canvas Scaler ──────────────────────────────────────
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 1f;

        var rt = canvas.GetComponent<RectTransform>();

        // ── JOYSTICK ──────────────────────────────────────────
        var joystickParent = CreatePanel(rt, "JoystickArea",
            new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(0f, 0f), new Vector2(220f, 220f));
        joystickParent.anchoredPosition = new Vector2(120f, 120f);

        // Fondo del joystick
        var joystickBG = CreateImage(joystickParent, "JoystickBackground",
            Color.white * 0.15f, new Vector2(200f, 200f));
        joystickBG.sprite      = CreateCircleSprite();
        joystickBG.raycastTarget = true;
        var joystickBGRT = joystickBG.GetComponent<RectTransform>();
        joystickBGRT.anchorMin = joystickBGRT.anchorMax = new Vector2(0.5f, 0.5f);
        joystickBGRT.anchoredPosition = Vector2.zero;

        // Stick del joystick
        var stickImg = CreateImage(joystickBG.GetComponent<RectTransform>(), "JoystickStick",
            Color.white * 0.35f, new Vector2(90f, 90f));
        stickImg.sprite = CreateCircleSprite();
        stickImg.raycastTarget = false;
        var stickRT = stickImg.GetComponent<RectTransform>();
        stickRT.anchorMin = stickRT.anchorMax = new Vector2(0.5f, 0.5f);
        stickRT.anchoredPosition = Vector2.zero;

        // Componente joystick
        var joystickComp = joystickBG.gameObject.AddComponent<MyOnScreenJoystick>();
        joystickComp.fondo  = joystickBGRT;
        joystickComp.stick  = stickRT;
        joystickComp.radio  = 80f;

        // ── BOTONES DERECHA ────────────────────────────────────
        // Panel de botones (esquina inferior derecha)
        var btnPanel = CreatePanel(rt, "MobileButtons",
            new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-20f, 20f), new Vector2(300f, 280f));
        btnPanel.pivot = new Vector2(1f, 0f);

        // Botón ATACAR
        CreateMobileButton(btnPanel, "BtnAtacar", "ATK",
            new Vector2(-20f, 160f), new Color(0.9f, 0.2f, 0.2f, 0.6f),
            typeof(MobileAttackButton));

        // Botón SALTAR
        var jumpBtnGO = CreateMobileButton(btnPanel, "BtnSaltar", "JUMP",
            new Vector2(-140f, 80f), new Color(0.2f, 0.6f, 0.9f, 0.6f));
        var jumpComp = jumpBtnGO.AddComponent<MobileJumpButton>();

        // ── BARRA HP DRAGON ────────────────────────────────────
        var hpBarContainer = CreatePanel(rt, "DragonHPContainer",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -60f), new Vector2(500f, 40f));
        hpBarContainer.pivot = new Vector2(0.5f, 1f);

        // Label "DRAGON"
        var label = CreateText(hpBarContainer, "DragonLabel", "DRAGON HP",
            new Vector2(-220f, 0f), new Vector2(120f, 30f));

        // Slider HP
        var hpSlider = CreateHPSlider(hpBarContainer, "DragonHPSlider",
            new Vector2(60f, 0f), new Vector2(350f, 28f));

        // Script barra HP
        var hpBarObj = hpBarContainer.gameObject.AddComponent<DragonHPBar>();
        hpBarObj.hpSlider     = hpSlider;
        hpBarObj.barContainer = hpBarContainer.gameObject;

        // ── BOTÓN PAUSA ────────────────────────────────────────
        var pausePanel = CreatePanel(rt, "PauseButton",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-20f, -20f), new Vector2(80f, 80f));
        pausePanel.pivot = new Vector2(1f, 1f);

        var pauseImg = pausePanel.gameObject.AddComponent<Image>();
        pauseImg.color = new Color(0.1f, 0.1f, 0.1f, 0.55f);
        pauseImg.raycastTarget = true;
        var pauseBtn = pausePanel.gameObject.AddComponent<Button>();
        pauseBtn.onClick.AddListener(() => {
            var gc = FindFirstObjectByType<GameController>();
            gc?.TogglePause();
        });

        var pauseLabel = CreateText(pausePanel, "PauseLabel", "||",
            Vector2.zero, new Vector2(80f, 80f));
        pauseLabel.GetComponent<Text>().fontSize  = 28;
        pauseLabel.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
        pauseLabel.GetComponent<Text>().color     = Color.white;

        // ── ASIGNAR JOYSTICK AL PLAYER ─────────────────────────
        var player = GameObject.Find("Player1_Chan");
        if (player != null)
        {
            var mover = player.GetComponent<UnityChan.UnityChanMover>();
            if (mover != null)
                mover.joystick = joystickComp;
        }

        EditorUtility.SetDirty(canvas);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[MobileUI] UI móvil construida correctamente.");
    }

    // ── Helpers de creación ───────────────────────────────────

    static RectTransform CreatePanel(RectTransform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        // Eliminar panel existente con el mismo nombre para evitar duplicados
        var existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchorMin        = anchorMin;
        rt.anchorMax        = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = size;
        return rt;
    }

    static Image CreateImage(RectTransform parent, string name, Color color, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static GameObject CreateMobileButton(RectTransform parent, string name, string label,
        Vector2 anchoredPos, Color color, System.Type extraComponent = null)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.sizeDelta        = new Vector2(110f, 110f);
        rt.anchorMin        = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot            = new Vector2(0.5f, 0f);
        rt.anchoredPosition = anchoredPos;

        var img = go.AddComponent<Image>();
        img.color = color;
        img.sprite = CreateCircleSprite();

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.pressedColor = Color.white * 0.6f;
        btn.colors = colors;

        // Texto del botón
        var textGO = new GameObject("Label");
        textGO.transform.SetParent(go.transform, false);
        var textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero; textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;
        var txt = textGO.AddComponent<Text>();
        txt.text      = label;
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 22;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color     = Color.white;
        txt.raycastTarget = false;

        if (extraComponent != null)
            go.AddComponent(extraComponent);

        return go;
    }

    static Text CreateText(RectTransform parent, string name, string content,
        Vector2 anchoredPos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.sizeDelta        = size;
        rt.anchoredPosition = anchoredPos;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

        var txt = go.AddComponent<Text>();
        txt.text      = content;
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 16;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color     = Color.white;
        return txt;
    }

    static Slider CreateHPSlider(RectTransform parent, string name,
        Vector2 anchoredPos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.sizeDelta        = size;
        rt.anchoredPosition = anchoredPos;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);

        // Background
        var bg = new GameObject("Background"); bg.transform.SetParent(go.transform, false);
        var bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one; bgRT.sizeDelta = Vector2.zero;
        var bgImg = bg.AddComponent<Image>(); bgImg.color = new Color(0.2f, 0.05f, 0.05f, 0.8f);

        // Fill Area
        var fillArea = new GameObject("Fill Area"); fillArea.transform.SetParent(go.transform, false);
        var faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0f, 0.1f); faRT.anchorMax = new Vector2(1f, 0.9f);
        faRT.sizeDelta = new Vector2(-10f, 0f); faRT.anchoredPosition = new Vector2(-5f, 0f);

        var fill = new GameObject("Fill"); fill.transform.SetParent(fillArea.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = new Vector2(1f, 1f);
        fillRT.sizeDelta = Vector2.zero;
        var fillImg = fill.AddComponent<Image>(); fillImg.color = new Color(0.9f, 0.15f, 0.15f, 0.9f);

        var slider = go.AddComponent<Slider>();
        slider.fillRect       = fillRT;
        slider.direction      = Slider.Direction.LeftToRight;
        slider.minValue       = 0;
        slider.maxValue       = 5;
        slider.wholeNumbers   = true;
        slider.value          = 5;
        slider.interactable   = false;

        return slider;
    }

    static Sprite CreateCircleSprite()
    {
        // Sprite circular procedural de 64x64
        int size = 64;
        var tex  = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size / 2f;
        float radius = center - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(1f - Mathf.InverseLerp(radius - 1.5f, radius, dist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static T FindFirstObjectByType<T>() where T : UnityEngine.Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
