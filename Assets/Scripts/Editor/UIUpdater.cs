using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Actualiza instrucciones móviles, créditos y agrega botón Menú al pause.
/// Tools > Update Mobile UI
/// </summary>
public static class UIUpdater
{
    [MenuItem("Tools/Update Mobile UI")]
    public static void Run()
    {
        UpdateGameScene();
        UpdateMainMenuScene();
        Debug.Log("[UIUpdater] ¡Listo! Ambas escenas actualizadas.");
    }

    [MenuItem("Tools/Fix Loading Scene Shader")]
    public static void FixLoadingScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Loading.unity", OpenSceneMode.Single);

        // Agregar LoadingFixer si no existe
        bool found = false;
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.GetComponentInChildren<LoadingFixer>(true) != null) { found = true; break; }
        }
        if (!found)
        {
            var roots = scene.GetRootGameObjects();
            if (roots.Length > 0)
            {
                roots[0].AddComponent<LoadingFixer>();
                EditorUtility.SetDirty(roots[0]);
                Debug.Log("[UIUpdater] LoadingFixer agregado a: " + roots[0].name);
            }
        }
        else
        {
            Debug.Log("[UIUpdater] LoadingFixer ya existe en la escena.");
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UIUpdater] Loading scene guardada.");
    }

    // ── GameScene ─────────────────────────────────────────────────────
    static void UpdateGameScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);

        foreach (var t in FindAllTextsInScene(scene))
        {
            if (t.text.Contains("Clic suelo") || t.text.Contains("WASD") || t.text.Contains("ESC = Pausa") || t.text.Contains("J / Clic"))
            {
                t.text = "Joystick = Mover/Correr   |   ATK = Atacar   |   JUMP = Saltar   |   II = Pausa";
                EditorUtility.SetDirty(t);
                Debug.Log("[UIUpdater] Hint controles actualizado: " + t.gameObject.name);
            }
        }

        AddMainMenuButtonToPause(scene);

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UIUpdater] GameScene guardada.");
    }

    static void AddMainMenuButtonToPause(Scene scene)
    {
        GameObject pausePanel = FindInScene(scene, "PausePanel");
        if (pausePanel == null) { Debug.LogWarning("[UIUpdater] PausePanel no encontrado."); return; }

        if (pausePanel.transform.Find("BtnMenu") != null)
        { Debug.Log("[UIUpdater] BtnMenu ya existe."); return; }

        Button template = pausePanel.GetComponentInChildren<Button>(true);
        if (template == null) { Debug.LogWarning("[UIUpdater] No hay Button en PausePanel."); return; }

        var newBtn = Object.Instantiate(template.gameObject, pausePanel.transform);
        newBtn.name = "BtnMenu";

        var txt = newBtn.GetComponentInChildren<Text>(true);
        if (txt != null) txt.text = "Menu Principal";

        var btn = newBtn.GetComponent<Button>();
        btn.onClick.RemoveAllListeners();

        // Buscar GameController en escena
        GameObject playerGO = FindInScene(scene, "Player");
        GameController gc = playerGO != null ? playerGO.GetComponent<GameController>() : null;
        if (gc == null)
        {
            // Búsqueda exhaustiva
            foreach (var go in GetAllGameObjectsInScene(scene))
            {
                gc = go.GetComponent<GameController>();
                if (gc != null) break;
            }
        }

        if (gc != null)
        {
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, gc.GoToMainMenu);
            Debug.Log("[UIUpdater] BtnMenu conectado a GameController.GoToMainMenu");
        }
        else
        {
            Debug.LogWarning("[UIUpdater] GameController no encontrado — conecta el evento manualmente.");
        }

        var rt = newBtn.GetComponent<RectTransform>();
        var templateRT = template.GetComponent<RectTransform>();
        if (rt != null && templateRT != null) rt.sizeDelta = templateRT.sizeDelta;

        EditorUtility.SetDirty(pausePanel);
        Debug.Log("[UIUpdater] Botón 'Menu Principal' agregado al PausePanel.");
    }

    // ── MainMenu Scene ────────────────────────────────────────────────
    static void UpdateMainMenuScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

        // 1. Instrucciones
        bool instrFound = false;
        foreach (var t in FindAllTextsInScene(scene))
        {
            bool match = t.text.Contains("WASD")
                      || t.text.Contains("Click en el terreno")
                      || t.gameObject.name == "Text_MOVIMIEN";
            if (!match) continue;

            t.text =
                "MOVIMIENTO\n" +
                "Arrastra el joystick (lado izquierdo) para caminar y correr\n\n" +
                "COMBATE\n" +
                "Toca el boton  ATK  para atacar al Dragon\n\n" +
                "SALTAR\n" +
                "Toca el boton  JUMP  para saltar\n\n" +
                "DRAGON\n" +
                "Evita los ataques del Dragon o perderas vidas\n\n" +
                "NPC\n" +
                "Los personajes reaccionan a tu proximidad y al dragon\n\n" +
                "SISTEMA\n" +
                "Toca el boton  II  para pausar el juego";

            EditorUtility.SetDirty(t);
            Debug.Log("[UIUpdater] Instrucciones actualizadas: " + t.gameObject.name);
            instrFound = true;
        }
        if (!instrFound) Debug.LogWarning("[UIUpdater] Texto de instrucciones no encontrado.");

        // 2. Créditos
        foreach (var t in FindAllTextsInScene(scene))
        {
            if (t.text.Contains("2024") && t.text.Contains("acad"))
            {
                t.text = t.text.Replace("2024", "2026");
                EditorUtility.SetDirty(t);
                Debug.Log("[UIUpdater] Año actualizado en: " + t.gameObject.name);
            }
            if (t.text.StartsWith("v1.0"))
            {
                t.text = "v1.1  -  2026";
                EditorUtility.SetDirty(t);
                Debug.Log("[UIUpdater] Version actualizada a v1.1.");
            }
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UIUpdater] MainMenu guardada.");
    }

    // ── Helpers ───────────────────────────────────────────────────────

    // Encuentra un GameObject por nombre en la escena (incluye inactivos)
    static GameObject FindInScene(Scene scene, string name)
    {
        foreach (var go in GetAllGameObjectsInScene(scene))
            if (go.name == name) return go;
        return null;
    }

    // Devuelve todos los GameObjects en la escena (DFS, incluye inactivos)
    static List<GameObject> GetAllGameObjectsInScene(Scene scene)
    {
        var result = new List<GameObject>();
        var roots = scene.GetRootGameObjects();
        var stack = new Stack<GameObject>();
        foreach (var r in roots) stack.Push(r);
        while (stack.Count > 0)
        {
            var go = stack.Pop();
            result.Add(go);
            foreach (Transform child in go.transform)
                stack.Push(child.gameObject);
        }
        return result;
    }

    // Encuentra todos los Text en la escena (incluye inactivos)
    static List<Text> FindAllTextsInScene(Scene scene)
    {
        var result = new List<Text>();
        foreach (var go in GetAllGameObjectsInScene(scene))
        {
            var t = go.GetComponent<Text>();
            if (t != null) result.Add(t);
        }
        return result;
    }
}
