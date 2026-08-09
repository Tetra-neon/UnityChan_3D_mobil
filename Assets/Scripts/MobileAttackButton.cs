using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Botón de ataque móvil. Adjuntar al GameObject del botón ATK en el Canvas.
/// </summary>
public class MobileAttackButton : MonoBehaviour, IPointerDownHandler
{
    private PlayerCombat _combat;

    void Start()
    {
        var player = GameObject.FindWithTag("Player");
        if (player != null)
            _combat = player.GetComponent<PlayerCombat>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _combat?.TriggerAttack();
    }
}
