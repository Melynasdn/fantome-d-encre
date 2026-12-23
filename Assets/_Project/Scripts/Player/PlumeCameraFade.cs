// ============================================================================
//  PlumeCameraFade.cs  —  Si la caméra s'approche trop de Plume (mur juste derrière,
//  passage de porte…), on cache son corps au lieu de voir l'INTÉRIEUR du fantôme.
//  Technique utilisée dans la plupart des jeux à la 3e personne.
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;

public class PlumeCameraFade : MonoBehaviour
{
    [SerializeField] float hideDistance = 1.3f;   // en dessous : on cache le corps
    [SerializeField] float centerHeight = 1.0f;

    Renderer[] renderers;
    Transform cam;
    bool hidden;

    void Start()
    {
        renderers = transform.Find("Visuel").GetComponentsInChildren<Renderer>();
        if (Camera.main != null) cam = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        float d = Vector3.Distance(cam.position, transform.position + Vector3.up * centerHeight);
        bool hide = d < hideDistance;
        if (hide == hidden) return;
        hidden = hide;
        foreach (Renderer r in renderers)   // « ombre seulement » : invisible mais garde son ombre
            r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }
}
