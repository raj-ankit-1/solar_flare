using UnityEngine;

public class EarthRotation : MonoBehaviour
{
    [Header("Orbital Mechanics")]
    [Tooltip("How fast the planet spins. Positive = Counter-Clockwise.")]
    public float spinSpeed = 5f;

    void Update()
    {
        // Vector3.up means it rotates around the Y-axis.
        // Time.deltaTime ensures it spins smoothly whether you are at 60 FPS or 120 FPS in VR.
        transform.Rotate(Vector3.up * spinSpeed * Time.deltaTime);
    }
}