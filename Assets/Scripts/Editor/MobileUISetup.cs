using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Mobile > Setup Mobile UI
/// Ejecutar SIEMPRE en Edit Mode (no Play Mode).
/// Configura ControlCanvas, joystick, botones y panel de pausa.
/// </summary>
public class MobileUISetup
{
    [MenuItem("Tools/Mobile/Setup Mobile UI")]
    static void Setup()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[Setup] Sal de Play Mode primero.");
            return;
        }

        // ── 1. Canvases ────────────────────────────────────────
        Canvas cc = null, gc = null;
        foreach (var c in Object.FindObjectsOfType<Canvas>(true))
        {
            if (c.name == "ControlCanvas" && cc == null) cc = c;
            if (c.name == "GameCanvas"    && gc == null) gc = c;
        }
        if (cc == null) { Debug.LogError("[Setup] ControlCanvas no encontrado."); return; }
        if (gc == null) { Debug.LogError("[Setup] GameCanvas no encontrado.");    return; }

        // ── 2. ControlCanvas → Screen Space Overlay ───────────
        cc.renderMode   = RenderMode.ScreenSpaceOverlay;
        cc.sortingOrder = 10;

        var scaler = cc.GetComponent<CanvasScaler>() ?? cc.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        if (cc.GetComponent<GraphicRaycaster>() == null)
            cc.gameObject.AddComponent<GraphicRaycaster>();

        EditorUtility.SetDirty(cc.gameObject);
        Debug.Log("[Setup] ControlCanvas → Screen Space Overlay ✓");

        // ── 3. Limpiar duplicados ──────────────────────────────
        RectTransform jFondo  = LimpiarDuplicados("JFondo",              cc.transform);
        RectTransform jStick  = LimpiarDuplicados("JStick",              cc.transform);
        RectTransform jSalto  = LimpiarDuplicados("JSalto",              cc.transform);
        RectTransform jAtacar = LimpiarDuplicados("JAtacar|BtnAtacar",   cc.transform);

        // ── 4. Reparentar todo a ControlCanvas ────────────────
        Reparentar(jFondo,  cc.transform);
        Reparentar(jStick,  cc.transform);
        Reparentar(jSalto,  cc.transform);
        Reparentar(jAtacar, cc.transform);

        // ── 5. JFondo — fondo visual del joystick ─────────────
        if (jFondo != null)
        {
            AnclaIzqAbajo(jFondo, new Vector2(160, 160), new Vector2(150, 150));
            AsegurarImagen(jFondo.gameObject, new Color(1, 1, 1, 0.5f));

            var js = jFondo.GetComponent<MyOnScreenJoystick>()
                     ?? jFondo.gameObject.AddComponent<MyOnScreenJoystick>();
            js.fondo        = jFondo;
            js.stick        = jStick;
            js.radio        = 70f;
            js.alphaOculto  = 0f;
            js.alphaVisible = 0.75f;
            EditorUtility.SetDirty(js);
            Debug.Log("[Setup] JFondo + MyOnScreenJoystick ✓");
        }

        // ── 6. JStick — punto móvil ────────────────────────────
        if (jStick != null)
        {
            AnclaIzqAbajo(jStick, new Vector2(160, 160), new Vector2(80, 80));
            AsegurarImagen(jStick.gameObject, new Color(1, 1, 1, 0.85f));
            // Quitar componente si está mal ubicado
            var jsError = jStick.GetComponent<MyOnScreenJoystick>();
            if (jsError != null) Object.DestroyImmediate(jsError);
            Debug.Log("[Setup] JStick ✓");
        }

        // ── 7. JSalto — botón de salto ─────────────────────────
        if (jSalto != null)
        {
            AnclaDerAbajo(jSalto, new Vector2(-160, 160), new Vector2(120, 120));
            AsegurarImagen(jSalto.gameObject, new Color(0.2f, 0.8f, 0.2f, 0.7f));
            Debug.Log("[Setup] JSalto ✓");
        }

        // ── 8. JAtacar — botón de ataque ──────────────────────
        if (jAtacar == null)
        {
            var go = new GameObject("JAtacar");
            jAtacar = go.AddComponent<RectTransform>();
            jAtacar.SetParent(cc.transform, false);
            go.AddComponent<CanvasRenderer>();
        }
        jAtacar.name = "JAtacar";
        AnclaDerAbajo(jAtacar, new Vector2(-160, 300), new Vector2(120, 120));
        AsegurarImagen(jAtacar.gameObject, new Color(0.9f, 0.2f, 0.2f, 0.7f));
        var atkBtn = jAtacar.GetComponent<Button>() ?? jAtacar.gameObject.AddComponent<Button>();
        atkBtn.transition = Selectable.Transition.ColorTint;
        CrearTexto(jAtacar, "ATK", 28);
        var mab = jAtacar.GetComponent<MobileAttackButton>()
                  ?? jAtacar.gameObject.AddComponent<MobileAttackButton>();
        EditorUtility.SetDirty(jAtacar.gameObject);
        Debug.Log("[Setup] JAtacar (MobileAttackButton) ✓");

        // ── 9. BtnPausa — esquina superior derecha en GameCanvas
        RectTransform pauseBtn = null;
        foreach (var r in Object.FindObjectsOfType<RectTransform>(true))
        {
            var n = r.name;
            if (n == "BtnPausa" || n == "PauseButton" || n == "BtnPause")
                { pauseBtn = r; break; }
        }
        if (pauseBtn == null)
        {
            var go = new GameObject("BtnPausa");
            pauseBtn = go.AddComponent<RectTransform>();
            pauseBtn.SetParent(gc.transform, false);
            go.AddComponent<CanvasRenderer>();
        }
        AnclaDerArriba(pauseBtn, new Vector2(-80, -80), new Vector2(100, 100));
        AsegurarImagen(pauseBtn.gameObject, new Color(0.2f, 0.2f, 0.2f, 0.75f));
        var pauseBtnComp = pauseBtn.GetComponent<Button>()
                           ?? pauseBtn.gameObject.AddComponent<Button>();
        CrearTexto(pauseBtn, "||", 36);
        Debug.Log("[Setup] BtnPausa ✓");

        // ── 10. PausePanel ─────────────────────────────────────
        RectTransform pausePanel = null;
        foreach (var r in Object.FindObjectsOfType<RectTransform>(true))
            if (r.name == "PausePanel") { pausePanel = r; break; }

        if (pausePanel == null)
        {
            var pGO = new GameObject("PausePanel");
            pausePanel = pGO.AddComponent<RectTransform>();
            pausePanel.SetParent(gc.transform, false);
            EstirarFull(pausePanel);
            var bg = pGO.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.78f);
            BotonPausa(pausePanel, "BtnContinuar", "Continuar",  80,  new Color(0.18f, 0.72f, 0.18f, 0.95f));
            BotonPausa(pausePanel, "BtnReiniciar", "Reiniciar", -80,  new Color(0.85f, 0.50f, 0.08f, 0.95f));
            BotonPausa(pausePanel, "BtnSalir",     "Salir",    -240,  new Color(0.80f, 0.10f, 0.10f, 0.95f));
            Debug.Log("[Setup] PausePanel creado ✓");
        }
        pausePanel.gameObject.SetActive(false);

        // ── 11. Conectar GameController ────────────────────────
        var gameCtrl = Object.FindObjectOfType<GameController>();
        if (gameCtrl != null)
        {
            gameCtrl.pausePanel = pausePanel.gameObject;
            EditorUtility.SetDirty(gameCtrl);

            ConectarBtn(pauseBtnComp, gameCtrl.TogglePause);
            ConectarBtnHijo(pausePanel, "BtnContinuar", gameCtrl.ResumeGame);
            ConectarBtnHijo(pausePanel, "BtnReiniciar", gameCtrl.RestartLevel);
            ConectarBtnHijo(pausePanel, "BtnSalir",     gameCtrl.QuitGame);
            Debug.Log("[Setup] GameController conectado ✓");
        }
        else Debug.LogWarning("[Setup] GameController no encontrado — conectar manualmente.");

        // ── 12. Conectar UnityChanMover ────────────────────────
        var mover = Object.FindObjectOfType<UnityChan.UnityChanMover>();
        if (mover != null && jFondo != null)
        {
            var js = jFondo.GetComponent<MyOnScreenJoystick>();
            if (js != null) { mover.joystick = js; EditorUtility.SetDirty(mover); }
            Debug.Log("[Setup] UnityChanMover.joystick conectado ✓");
        }

        // ── 13. EventSystem único ──────────────────────────────
        var evs = Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>(true);
        for (int i = 1; i < evs.Length; i++)
        {
            Debug.LogWarning($"[Setup] EventSystem duplicado eliminado: {evs[i].name}");
            Object.DestroyImmediate(evs[i].gameObject);
        }
        if (evs.Length == 0)
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));

        // ── 14. Guardar ────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        Debug.Log("══════════════════════════════════════════════");
        Debug.Log("[Setup] LISTO. Jerarquía resultante:");
        Debug.Log("  ControlCanvas  (Screen Space Overlay)");
        Debug.Log("    JFondo   ← MyOnScreenJoystick");
        Debug.Log("    JStick");
        Debug.Log("    JSalto");
        Debug.Log("    JAtacar  ← MobileAttackButton");
        Debug.Log("  GameCanvas");
        Debug.Log("    BtnPausa → GameController.TogglePause()");
        Debug.Log("    PausePanel (oculto en Edit Mode)");
        Debug.Log("══════════════════════════════════════════════");
    }

    // ── Helpers ───────────────────────────────────────────────

    static RectTransform LimpiarDuplicados(string nombres, Transform preferred)
    {
        var lista = new System.Collections.Generic.List<RectTransform>();
        var nameArr = nombres.Split('|');
        foreach (var r in Object.FindObjectsOfType<RectTransform>(true))
            foreach (var n in nameArr)
                if (r.name == n) lista.Add(r);

        if (lista.Count == 0) return null;
        RectTransform keep = null;
        foreach (var r in lista) if (r.parent == preferred) { keep = r; break; }
        if (keep == null) keep = lista[0];
        foreach (var r in lista) if (r != keep) Object.DestroyImmediate(r.gameObject);
        return keep;
    }

    static void Reparentar(RectTransform rt, Transform parent)
    {
        if (rt != null && rt.parent != parent) rt.SetParent(parent, false);
    }

    static void AnclaIzqAbajo(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void AnclaDerAbajo(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void AnclaDerArriba(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void EstirarFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image AsegurarImagen(GameObject go, Color color)
    {
        var img = go.GetComponent<Image>();
        if (img == null) { go.AddComponent<CanvasRenderer>(); img = go.AddComponent<Image>(); }
        img.color = color;
        return img;
    }

    static void CrearTexto(RectTransform parent, string label, int size)
    {
        if (parent.Find("Text") != null) return;
        var tgo = new GameObject("Text");
        tgo.transform.SetParent(parent, false);
        var txt = tgo.AddComponent<Text>();
        txt.text = label; txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white; txt.fontSize = size; txt.fontStyle = FontStyle.Bold;
        var rt = tgo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void BotonPausa(RectTransform parent, string nombre, string label, float y, Color color)
    {
        if (parent.Find(nombre) != null) return;
        var go = new GameObject(nombre);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, y);
        rt.sizeDelta = new Vector2(400, 110);
        go.AddComponent<CanvasRenderer>();
        var img = go.AddComponent<Image>(); img.color = color;
        go.AddComponent<Button>();
        CrearTexto(rt, label, 42);
    }

    static void ConectarBtn(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
    }

    static void ConectarBtnHijo(RectTransform parent, string nombre,
                                UnityEngine.Events.UnityAction action)
    {
        if (parent == null) return;
        var t = parent.Find(nombre);
        if (t == null) return;
        ConectarBtn(t.GetComponent<Button>(), action);
    }
}
