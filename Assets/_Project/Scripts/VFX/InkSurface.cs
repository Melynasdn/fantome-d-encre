// ============================================================================
//  InkSurface.cs  —  L'encre « vivante » : la texture glisse lentement et la lueur
//  violette pulse. Le joueur comprend tout de suite : ce n'est PAS un sol, c'est un danger.
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class InkSurface : MonoBehaviour
{
    public Vector2 flowSpeed = new Vector2(0.015f, 0.01f);
    public float tiling = 4f;          // mètres par répétition de texture
    public float pulseSpeed = 1.2f;

    Material mat;
    Color baseEmission;

    void Start()
    {
        Renderer r = GetComponent<Renderer>();
        mat = r.material;   // copie propre à cet objet
        Vector3 s = transform.lossyScale;
        mat.SetTextureScale("_BaseMap", new Vector2(s.x / tiling, s.z / tiling));
        baseEmission = mat.GetColor("_EmissionColor");
    }

    void Update()
    {
        mat.SetTextureOffset("_BaseMap", flowSpeed * Time.time);   // l'encre coule
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
        mat.SetColor("_EmissionColor", baseEmission * pulse);
    }
}
