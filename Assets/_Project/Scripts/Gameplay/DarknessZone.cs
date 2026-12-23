// ============================================================================
//  DarknessZone.cs  —  Séquence 4 : la salle sans lumière
//  Quand Plume entre, la lumière ambiante et la lune s'éteignent doucement :
//  seule la lueur de Plume éclaire autour de lui (et elle devient un peu plus forte).
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DarknessZone : MonoBehaviour
{
    [SerializeField] Light moon;
    [SerializeField] Color darkAmbient = new Color(0.01f, 0.01f, 0.02f);
    [SerializeField] float transitionSpeed = 1.2f;
    [SerializeField] float plumeLightRange = 7f;
    [SerializeField] float plumeLightIntensity = 2.2f;

    Color normalAmbient;
    float normalMoon, normalRange, normalIntensity;
    float darkness;          // 0 = normal, 1 = noir
    bool inside;
    Light plumeLight;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        normalAmbient = RenderSettings.ambientLight;
        if (moon != null) normalMoon = moon.intensity;
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            Transform l = p.transform.Find("Visuel/Lumiere");
            if (l != null) plumeLight = l.GetComponent<Light>();
        }
        if (plumeLight != null) { normalRange = plumeLight.range; normalIntensity = plumeLight.intensity; }
    }

    void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) inside = true; }
    void OnTriggerExit(Collider other)  { if (other.CompareTag("Player")) inside = false; }

    void Update()
    {
        float target = inside ? 1f : 0f;
        if (Mathf.Approximately(darkness, target)) return;
        darkness = Mathf.MoveTowards(darkness, target, Time.deltaTime * transitionSpeed);

        RenderSettings.ambientLight = Color.Lerp(normalAmbient, darkAmbient, darkness);
        if (moon != null) moon.intensity = Mathf.Lerp(normalMoon, 0f, darkness);
        if (plumeLight != null)
        {
            plumeLight.range = Mathf.Lerp(normalRange, plumeLightRange, darkness);
            plumeLight.intensity = Mathf.Lerp(normalIntensity, plumeLightIntensity, darkness);
        }
    }
}
