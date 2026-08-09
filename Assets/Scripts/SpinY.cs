using UnityEngine;

/// <summary>
/// Gira el GameObject continuamente sobre el eje Y.
/// Usado para el modelo UnityChan en la pantalla de carga.
/// </summary>
public class SpinY : MonoBehaviour
{
    [Tooltip("Grados por segundo")]
    public float speed = 90f;

    void Update()
    {
        transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);
    }
}
