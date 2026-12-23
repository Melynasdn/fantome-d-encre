// ============================================================================
//  AmbientDust.cs  —  poussière dorée qui flotte dans une salle
// ============================================================================
using UnityEngine;

// Poussière qui flotte dans toute une salle
public class AmbientDust : MonoBehaviour
{
    public Vector3 size = new Vector3(20f, 6f, 20f);
    public Color color = new Color(1f, 0.85f, 0.6f, 0.35f);
    public float density = 0.04f;   // particules par seconde et par m² de sol

    void Start()
    {
        float rate = Mathf.Clamp(size.x * size.z * density, 5f, 60f);
        VFX.Aura(transform, Vector3.zero, color, rate, size, 0.035f, 0.05f);
    }
}
