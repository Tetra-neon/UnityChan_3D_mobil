using UnityEngine;
using UnityEngine.EventSystems;

public class MobileJumpButton : MonoBehaviour, IPointerDownHandler
{
    public static bool JumpPressed;

    public void OnPointerDown(PointerEventData eventData)
    {
        JumpPressed = true;
    }

    void LateUpdate()
    {
        JumpPressed = false;
    }
}