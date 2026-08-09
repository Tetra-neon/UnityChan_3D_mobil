using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Controla el flujo y paneles del Menú Principal.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Flujo de escenas")]
    public int loadingSceneIndex = 1;

    [Header("Paneles")]
    public GameObject instructionsPanel;
    public GameObject creditsPanel;

    void Start()
    {
        CloseAllPanels();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuMusic();
        }
    }
    // ── Botones principales ─────────────────────────────────────
    public void PlayGame()
    {
        SceneManager.LoadScene(loadingSceneIndex);
    }

    public void ShowInstructions()
    {
        SetPanel(instructionsPanel);
    }

    public void ShowCredits()
    {
        SetPanel(creditsPanel);
    }

    public void CloseAllPanels()
    {
        if (instructionsPanel != null) instructionsPanel.SetActive(false);
        if (creditsPanel      != null) creditsPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Debug.Log("[MainMenu] Saliendo del juego...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ── Helpers ─────────────────────────────────────────────────
    private void SetPanel(GameObject target)
    {
        // Cierra todos y luego abre el solicitado
        if (instructionsPanel != null) instructionsPanel.SetActive(false);
        if (creditsPanel      != null) creditsPanel.SetActive(false);
        if (target            != null) target.SetActive(true);
    }

    void Update()
    {
        // ESC cierra paneles abiertos
        if (Input.GetKeyDown(KeyCode.Escape))
            CloseAllPanels();
    }
}
