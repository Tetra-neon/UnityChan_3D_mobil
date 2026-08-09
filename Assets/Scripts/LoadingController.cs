using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Controla la pantalla de carga.
/// Carga GameScene de forma asíncrona y muestra el progreso en la barra.
/// </summary>
public class LoadingController : MonoBehaviour
{
    [Header("UI")]
    public Slider   progressBar;
    public Text     progressText;
    public Text     tipText;

    [Header("Configuración")]
    [Tooltip("Índice de GameScene en Build Settings")]
    public int gameSceneIndex = 2;
    [Tooltip("Segundos mínimos que se muestra la pantalla de carga")]
    public float minLoadTime = 1.5f;

    private static readonly string[] Tips = new string[]
    {
        "¡Mantén presionado el botón de ataque para dar más daño!",
        "Aleja a los NPCs del dragón para mantenerlos a salvo.",
        "Presiona P o Escape para pausar el juego.",
        "El dragón detecta tu posición — ¡no te quedes quieto!",
    };

    void Start()
    {
        if (tipText != null)
            tipText.text = Tips[Random.Range(0, Tips.Length)];

        StartCoroutine(LoadGameSceneAsync());
    }

    IEnumerator LoadGameSceneAsync()
    {
        float elapsed = 0f;
        AsyncOperation op = SceneManager.LoadSceneAsync(gameSceneIndex);
        op.allowSceneActivation = false;

        while (!op.isDone)
        {
            elapsed += Time.deltaTime;

            // op.progress va de 0 a 0.9 cuando allowSceneActivation = false
            float rawProgress  = Mathf.Clamp01(op.progress / 0.9f);
            // También tomamos en cuenta el tiempo mínimo de carga
            float timeProgress = Mathf.Clamp01(elapsed / minLoadTime);
            float display      = Mathf.Min(rawProgress, timeProgress);

            if (progressBar != null)  progressBar.value = display;
            if (progressText != null) progressText.text  = Mathf.RoundToInt(display * 100f) + "%";

            bool assetsDone = op.progress >= 0.9f;
            bool timeDone   = elapsed >= minLoadTime;

            if (assetsDone && timeDone)
            {
                if (progressBar  != null) progressBar.value  = 1f;
                if (progressText != null) progressText.text   = "100%";
                yield return new WaitForSeconds(0.2f); // pequeña pausa visual
                op.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
