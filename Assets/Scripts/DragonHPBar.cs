using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de HP del dragón. Asignar al Slider de la UI.
/// Se suscribe al evento OnHealthChanged de EnemyPatrol al iniciar.
/// </summary>
public class DragonHPBar : MonoBehaviour
{
    [Header("Referencias")]
    public Slider    hpSlider;
    public GameObject barContainer;   // el panel completo de la barra

    private EnemyPatrol _enemy;

    void Start()
    {
        // Buscar al dragón automáticamente
        _enemy = FindFirstObjectByType<EnemyPatrol>();
        if (_enemy == null)
        {
            if (barContainer) barContainer.SetActive(false);
            return;
        }

        if (hpSlider != null)
        {
            hpSlider.maxValue = _enemy.maxHP;
            hpSlider.value    = _enemy.maxHP;
        }

        _enemy.OnHealthChanged += OnHealthChanged;

        if (barContainer) barContainer.SetActive(true);
    }

    void OnHealthChanged(int current, int max)
    {
        if (hpSlider == null) return;
        hpSlider.value = current;

        // Ocultar barra cuando el dragón muere
        if (current <= 0 && barContainer != null)
            barContainer.SetActive(false);
    }

    void OnDestroy()
    {
        if (_enemy != null)
            _enemy.OnHealthChanged -= OnHealthChanged;
    }
}
