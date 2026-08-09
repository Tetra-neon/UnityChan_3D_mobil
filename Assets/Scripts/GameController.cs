using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameController : MonoBehaviour
{
    public static GameController Instance;

    [Header("Vidas")]
    public int maxLives = 3;
    private int currentLives;

    [Header("Botones Pausa")]
    public Button continueButton;
    public Button restartButton;
    public Button quitButton;

    [Header("Botones Game Over")]
    public Button gameOverRestartButton;
    public Button gameOverQuitButton;

    [Header("Spawn")]
    public Vector3 spawnPosition;

    [Header("UI Paneles")]
    public GameObject gameOverPanel;
    public GameObject pausePanel;

    [Header("UI Vidas - Sprites (recomendado)")]
    public Image[] heartImages;        // arrastrar las imagenes de corazon en orden
    public Sprite  heartFull;
    public Sprite  heartEmpty;

    [Header("UI Vidas - Texto legacy (fallback si heartImages esta vacio)")]
    public Text livesText;
    public Text gameOverText;

    [Header("Animacion muerte")]
    public float deathAnimDuration = 3.4f;

    [Header("Animacion golpe")]
    public float hitAnimDuration = 2.4f;

    private bool isPaused   = false;
    private bool isGameOver = false;
    private Animator _anim;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        _anim        = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        currentLives = maxLives;
        UpdateHUD();

        if (continueButton)       continueButton.onClick.AddListener(ResumeGame);
        if (restartButton)        restartButton.onClick.AddListener(RestartLevel);
        if (quitButton)           quitButton.onClick.AddListener(QuitGame);
        if (gameOverRestartButton) gameOverRestartButton.onClick.AddListener(RestartLevel);
        if (gameOverQuitButton)   gameOverQuitButton.onClick.AddListener(QuitGame);

        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (pausePanel)    pausePanel.SetActive(false);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayExplorationMusic();
    }

    void Update()
    {
        if (isGameOver) return;
        // ESC / P en PC; en Android se usa el botón UI de pausa
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            TogglePause();
    }

    // ── Daño ──────────────────────────────────────────────────
    public void TakeDamage(int dmg)
    {
        if (isGameOver || isPaused) return;
        currentLives -= dmg;
        UpdateHUD();
        if (currentLives <= 0) TriggerGameOver();
        else                   TriggerHitReaction();
        Debug.Log("Player golpeado - vidas: " + currentLives);
    }

    void TriggerHitReaction()
    {
        if (_anim != null)
        {
            _anim.ResetTrigger("Hit");
            _anim.SetTrigger("Hit");
        }
    }

    // ── Game Over ─────────────────────────────────────────────
    void TriggerGameOver()
    {
        isGameOver = true;
        if (_anim != null) _anim.SetTrigger("Dead");

        var mover = GetComponent<UnityChan.UnityChanMover>();
        if (mover != null) { mover.externalMoving = false; mover.externalDir = Vector3.zero; mover.enabled = false; }
        var pc = GetComponent<PlayerCombat>();
        if (pc != null) pc.enabled = false;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayGameOverMusic();

        StartCoroutine(MostrarGameOverTrasAnimacion());
    }

    IEnumerator MostrarGameOverTrasAnimacion()
    {
        yield return new WaitForSecondsRealtime(deathAnimDuration);
        Time.timeScale = 0f;
        if (gameOverPanel) gameOverPanel.SetActive(true);
    }

    // ── Respawn ───────────────────────────────────────────────
    void Respawn()
    {
        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        transform.position = spawnPosition;
        if (cc != null) cc.enabled = true;
    }

    // ── Pausa — público para botón UI móvil ───────────────────
    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel) pausePanel.SetActive(isPaused);
    }

    public void ResumeGame()
    {
        if (isPaused) TogglePause();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        isGameOver = false;
        isPaused   = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        isPaused   = false;
        isGameOver = false;
        SceneManager.LoadScene(0);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ── HUD Vidas ─────────────────────────────────────────────
    void UpdateHUD()
    {
        // Sistema de sprites (preferido — funciona en Android)
        if (heartImages != null && heartImages.Length > 0 && heartFull != null && heartEmpty != null)
        {
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;
                // Asegurarse de que el GameObject y el componente Image estén activos y visibles
                if (!heartImages[i].gameObject.activeSelf)
                    heartImages[i].gameObject.SetActive(true);
                if (!heartImages[i].enabled)
                    heartImages[i].enabled = true;
                var c = heartImages[i].color; c.a = 1f; heartImages[i].color = c;
                heartImages[i].sprite = (i < currentLives) ? heartFull : heartEmpty;
            }
            return;
        }

        // Fallback: texto legacy (solo PC — los emojis no renderizan en Android)
        if (livesText == null) return;
        string h = "";
        for (int i = 0; i < maxLives; i++)
            h += (i < currentLives) ? "♥  " : "♡  ";
        livesText.text = h.TrimEnd();
    }
}
