#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.EventSystems;

public class GameSetupEditor : EditorWindow
{
    [MenuItem("GameLab/Setup Completo de Escena")]
    public static void SetupScene()
    {
        // === PLAYER ===
        var player = GameObject.Find("Player1_Chan") ?? GameObject.Find("SD_unitychan_2D");
        if (!player) { Debug.LogError("No se encontro el player"); return; }
        player.tag = "Player";
        Vector3 spawn = player.transform.position;

        // === EVENT SYSTEM (necesario para que los botones funcionen) ===
        if (!Object.FindAnyObjectByType<EventSystem>()) {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // === CANVAS ===
        var oldCanvas = GameObject.Find("GameCanvas");
        if (oldCanvas) DestroyImmediate(oldCanvas);

        var canvasGO = new GameObject("GameCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // === HUD - VIDAS ===
        var hud = MakeAnchoredGO(canvasGO, "HUD", new Vector2(0,1), new Vector2(0,1),
new Vector2(25,-25), new Vector2(300,60));
        // Fondo semitransparente
        var hudBg = hud.AddComponent<Image>();
        hudBg.color = new Color(0,0,0,0.45f);
        var livesT = MakeText(hud, "❤ ❤ ❤", font, 32, Color.red, TextAnchor.MiddleLeft,
                            new Vector2(10,0), new Vector2(-10,0));

        // Texto J=Atacar
        var hint = MakeAnchoredGO(canvasGO, "Hint", new Vector2(0,0), new Vector2(0,0),
            new Vector2(15,15), new Vector2(380,30));
        var hintT = MakeText(hint, "J / Clic = Atacar  |  ESC = Pausa  |  Clic suelo = Mover",
                        font, 18, new Color(1,1,1,0.75f), TextAnchor.MiddleLeft,
                            Vector2.zero, Vector2.zero);

        // === PANEL PAUSA ===
        var pausePanel = MakeCenterPanel(canvasGO, "PausePanel", 520, 380,
                                    new Color(0.05f,0.05f,0.15f,0.96f));
        AddBorder(pausePanel, new Color(0.4f,0.6f,1f,0.8f), 3f);
        MakeTitle(pausePanel, "⏸  PAUSA", font, 44, new Color(0.5f,0.8f,1f), 0.78f);
        var resumeBtn   = MakeStyledBtn(pausePanel, "▶  Continuar",   font, new Color(0.15f,0.65f,0.25f), -10f, 220, 55);
        var restartBtnP = MakeStyledBtn(pausePanel, "↺  Reiniciar nivel", font, new Color(0.15f,0.35f,0.75f), -75f, 220, 55);
        var quitBtnP    = MakeStyledBtn(pausePanel, "✕  Salir",       font, new Color(0.65f,0.1f,0.1f),  -140f, 220, 55);
        pausePanel.SetActive(false);

        // === PANEL GAME OVER ===
        var goPanel = MakeCenterPanel(canvasGO, "GameOverPanel", 560, 420,
                                    new Color(0.08f,0f,0f,0.97f));
        AddBorder(goPanel, new Color(1f,0.2f,0.2f,0.9f), 4f);
        MakeTitle(goPanel, "💀  GAME OVER", font, 48, new Color(1f,0.3f,0.3f), 0.8f);
        var subTxt = MakeText(goPanel, "El Dragón te ha derrotado...", font, 22,
                            new Color(1f,0.7f,0.7f), TextAnchor.MiddleCenter,
                new Vector2(0,0.52f), new Vector2(1,0.65f));
        var restartBtnG = MakeStyledBtn(goPanel, "↺  Reiniciar nivel", font, new Color(0.15f,0.55f,0.2f),  -20f, 260, 60);
        var quitBtnG    = MakeStyledBtn(goPanel, "✕  Salir",          font, new Color(0.55f,0.08f,0.08f), -90f, 260, 60);
        goPanel.SetActive(false);

        // === GAMECONTROLLER ===
        var gc = player.GetComponent<GameController>() ?? player.AddComponent<GameController>();
        gc.spawnPosition = spawn;
        gc.gameOverPanel = goPanel;
        gc.pausePanel    = pausePanel;
        gc.livesText     = livesT;

        // === PLAYERCOMBAT ===
        var pc = player.GetComponent<PlayerCombat>() ?? player.AddComponent<PlayerCombat>();
        // pc.enableMouseMove eliminado - movimiento con mouse siempre activo

        // === BOTONES (importante: listeners persistentes) ===
        resumeBtn.onClick.RemoveAllListeners();
        resumeBtn.onClick.AddListener(gc.ResumeGame);
        restartBtnP.onClick.RemoveAllListeners();
        restartBtnP.onClick.AddListener(gc.RestartLevel);
        quitBtnP.onClick.RemoveAllListeners();
        quitBtnP.onClick.AddListener(gc.QuitGame);
        restartBtnG.onClick.RemoveAllListeners();
        restartBtnG.onClick.AddListener(gc.RestartLevel);
        quitBtnG.onClick.RemoveAllListeners();
        quitBtnG.onClick.AddListener(gc.QuitGame);

        // === CÁMARA ===
        var cam = Camera.main;
        if (cam) {
            cam.transform.SetParent(null);
            var cf = cam.GetComponent<CameraFollow>() ?? cam.gameObject.AddComponent<CameraFollow>();
            cf.target      = player.transform;
            cf.distance    = 10f;
            cf.height      = 6f;
            cf.posSmooth = 6f;
            cam.transform.position = spawn + new Vector3(0, 6f, -10f);
            cam.transform.LookAt(spawn + Vector3.up);
        }

        // === ENEMIGO DRAGON ===
        var oldEnemy = GameObject.Find("Enemy_Dragon");
        if (oldEnemy) DestroyImmediate(oldEnemy);
        var oldSlime = GameObject.Find("Enemy_Slime");
        if (oldSlime) DestroyImmediate(oldSlime);

        var dragonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/FourEvilDragonsHP/Prefab/DragonUsurper/Red.prefab");

        if (dragonPrefab) {
            var dragon = (GameObject)PrefabUtility.InstantiatePrefab(dragonPrefab);
            dragon.name = "Enemy_Dragon";
            dragon.tag  = "Enemy";
            dragon.transform.position   = spawn + new Vector3(12f, 0f, 5f);
            dragon.transform.localScale = Vector3.one * 1.5f;
            dragon.transform.rotation   = Quaternion.Euler(0, 180, 0);

            // CapsuleCollider en el root
            if (!dragon.GetComponent<Collider>()) {
                var cap = dragon.AddComponent<CapsuleCollider>();
                cap.height = 2.5f; cap.radius = 1f;
                cap.center = new Vector3(0, 1.2f, 0);
            }

            // Rigidbody
            var rb = dragon.GetComponent<Rigidbody>();
            if (!rb) rb = dragon.AddComponent<Rigidbody>();
            rb.mass = 5f; rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.FreezeRotationX
                    | RigidbodyConstraints.FreezeRotationY
                    | RigidbodyConstraints.FreezeRotationZ;

            // EnemyPatrol
            var ep = dragon.GetComponent<EnemyPatrol>() ?? dragon.AddComponent<EnemyPatrol>();
            ep.patrolDistance = 10f; ep.patrolSpeed   = 2f;
            ep.detectionRange = 9f;  ep.attackRange   = 3.5f;
            ep.maxHP = 5; ep.damageToChan = 1;
            ep.player = player.transform;

            Undo.RegisterCreatedObjectUndo(dragon, "Create Dragon");
            Debug.Log("✓ Dragón creado");
        } else {
            Debug.LogError("Prefab DragonUsurper/Red no encontrado");
        }

        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("✓ Setup completo. Dale Play.");
        EditorUtility.DisplayDialog("✅ GameLab Setup",
            "Escena configurada exitosamente!\n\n" +
            "🐉 Dragón enemigo agregado\n" +
            "🎮 Cámara en tercera persona\n" +
            "❤ Sistema de vidas (3)\n" +
            "⏸ Menú de pausa (ESC)\n" +
            "💀 Pantalla Game Over\n" +
            "🖱 Clic izquierdo = mover/atacar\n" +
            "J = Atacar", "¡Listo!");
    }

    // ====== HELPERS ======

    static GameObject MakeAnchoredGO(GameObject parent, string name,
        Vector2 ancMin, Vector2 ancMax, Vector2 ancPos, Vector2 size) {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.pivot = ancMin; rt.anchoredPosition = ancPos; rt.sizeDelta = size;
        return go;
    }

    static GameObject MakeCenterPanel(GameObject parent, string name, float w, float h, Color bg) {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(w, h);
        var img = go.AddComponent<Image>(); img.color = bg;
        return go;
    }

    static void AddBorder(GameObject panel, Color color, float width) {
        // Borde superior
        foreach (var side in new[]{ new Vector2(0,1f), new Vector2(0,0), new Vector2(1f,0.5f), new Vector2(0,0.5f) }) {
            // Solo hacemos un outline con Image al panel
        }
        var outline = panel.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(width, width);
    }

    static Text MakeTitle(GameObject parent, string txt, Font font, int size, Color color, float ancMinY) {
        var go = new GameObject("Title");
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, ancMinY); rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<Text>();
        t.text = txt; t.font = font; t.fontSize = size;
        t.color = color; t.alignment = TextAnchor.UpperCenter;
        t.fontStyle = FontStyle.Bold;
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0,0,0,0.8f);
        shadow.effectDistance = new Vector2(2,-2);
        return t;
    }

    static Text MakeText(GameObject parent, string txt, Font font, int size, Color color,
        TextAnchor anchor, Vector2 ancMin, Vector2 ancMax) {
        var go = new GameObject("Text_" + txt.Substring(0, Mathf.Min(8, txt.Length)));
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax == Vector2.zero ? Vector2.one : ancMax;
        rt.offsetMin = new Vector2(10,5); rt.offsetMax = new Vector2(-10,-5);
        var t = go.AddComponent<Text>();
        t.text = txt; t.font = font; t.fontSize = size;
        t.color = color; t.alignment = anchor;
        return t;
    }

    static Button MakeStyledBtn(GameObject parent, string label, Font font, Color bg, float yPos, float w, float h) {
        var go = new GameObject("Btn_" + label.Replace(" ","_").Substring(0, Mathf.Min(12,label.Length)));
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, yPos); rt.sizeDelta = new Vector2(w, h);

        // Fondo redondeado (Image)
        var img = go.AddComponent<Image>(); img.color = bg;

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor      = bg;
        colors.highlightedColor = new Color(bg.r+0.15f, bg.g+0.15f, bg.b+0.15f, 1f);
        colors.pressedColor     = new Color(bg.r-0.15f, bg.g-0.15f, bg.b-0.15f, 1f);
        btn.colors = colors;

        // Label
        var lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        var lblRT = lblGO.AddComponent<RectTransform>();
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;
        var t = lblGO.AddComponent<Text>();
        t.text = label; t.font = font; t.fontSize = 24;
        t.color = Color.white; t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;
        var shadow = lblGO.AddComponent<Shadow>();
        shadow.effectColor = new Color(0,0,0,0.6f);

        return btn;
    }
}
#endif