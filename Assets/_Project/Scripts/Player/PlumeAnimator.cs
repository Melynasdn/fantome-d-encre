// ============================================================================
//  PlumeAnimator.cs  —  Fait VIVRE le modèle de Plume (ne touche jamais à la collision)
//  Flottement, respiration, penché, squash & stretch, ondulation du bas,
//  bras, plume sur la tête et clignement des yeux.
//  Animations d'origine : PlumeController de notre équipe.
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(PlumeMovement))]
public class PlumeAnimator : MonoBehaviour
{
    [Header("Flottement")]
    [SerializeField] float floatSpeed = 2f;        // vitesse de la montée/descente
    [SerializeField] float floatHeight = 0.12f;    // amplitude (mètres)

    [Header("Penché et Squash & Stretch")]
    [SerializeField] float leanAngle = 12f;        // inclinaison max vers l'avant (degrés)
    [SerializeField] float stretchAmount = 0.02f;  // étirement par m/s de vitesse verticale
    [SerializeField] float landSquash = 0.18f;     // écrasement à l'atterrissage

    [Header("Bas du fantôme")]
    [SerializeField] float hemWaveSpeed = 2.2f;
    [SerializeField] float hemAmplitude = 0.085f;

    [Header("Yeux")]
    [SerializeField] Vector2 blinkInterval = new Vector2(2f, 5f); // entre 2 et 5 s
    [SerializeField] float blinkDuration = 0.16f;

    const int Segments = 64;   // doit correspondre au PlumeBuilder

    PlumeMovement movement;
    Transform visual, armL, armR, quill;

    Transform[] eyes;
    Vector3[] eyeBaseScales;
    GameObject[] shines;
    float nextBlink;
    float blinkTimer = -1f;    // -1 = pas en train de cligner

    Mesh bodyMesh;
    Vector3[] baseVertices;    // la forme d'origine (jamais modifiée)
    Vector3[] vertices;        // la forme animée (modifiée à chaque image)
    int hemRings;              // nombre d'étages du bas qui ondulent

    bool wasGrounded = true;
    float squash;              // 1 = juste atterri, redescend vers 0
    float armsUp;              // 0 = bras baissés, 1 = bras levés

    void Awake()
    {
        movement = GetComponent<PlumeMovement>();

        // Retrouver les morceaux construits par PlumeBuilder (par leur nom)
        visual = transform.Find("Visuel");
        armL   = visual.Find("Bras_G");
        armR   = visual.Find("Bras_D");
        quill  = visual.Find("PlumeEcriture");

        Transform face = visual.Find("Visage");
        eyes = new[] { face.Find("ContourOeil_G"), face.Find("ContourOeil_D"),
                       face.Find("Oeil_G"),        face.Find("Oeil_D") };
        eyeBaseScales = new Vector3[eyes.Length];
        for (int i = 0; i < eyes.Length; i++) eyeBaseScales[i] = eyes[i].localScale;

        shines = new[] { face.Find("Reflet_G_Grand").gameObject, face.Find("Reflet_G_Petit").gameObject,
                         face.Find("Reflet_D_Grand").gameObject, face.Find("Reflet_D_Petit").gameObject };

        // On travaille sur une COPIE du mesh : le fichier d'origine reste intact
        MeshFilter bodyFilter = visual.Find("Corps").GetComponent<MeshFilter>();
        bodyMesh = Instantiate(bodyFilter.sharedMesh);
        bodyMesh.MarkDynamic();                       // « ce mesh va changer souvent »
        bodyFilter.sharedMesh = bodyMesh;
        visual.Find("Halo").GetComponent<MeshFilter>().sharedMesh = bodyMesh;  // le halo suit

        baseVertices = bodyMesh.vertices;
        vertices = (Vector3[])baseVertices.Clone();
        int rings = baseVertices.Length / Segments;
        hemRings = Mathf.Max(2, Mathf.RoundToInt(rings * 0.1f));   // les 10 % du bas

        nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
    }

    // LateUpdate : APRÈS tous les Update → PlumeMovement a déjà bougé Plume pour cette image
    void LateUpdate()
    {
        float t = Time.time;
        float speed01 = Mathf.Clamp01(movement.Speed01);

        AnimateBodyShape(t, speed01);
        AnimateHem(t, speed01);
        AnimateArmsAndQuill(t, speed01);
        AnimateBlink();
    }

    // ---------------- Flottement, penché, respiration, squash & stretch ----------------
    void AnimateBodyShape(float t, float speed01)
    {
        // Flottement : un sinus qui va de -1 à 1 → Plume monte et descend
        float y = floatHeight + Mathf.Sin(t * floatSpeed) * floatHeight;
        visual.localPosition = new Vector3(0f, y, 0f);

        // Penché vers l'avant selon la vitesse
        Quaternion lean = Quaternion.Euler(leanAngle * speed01, 0f, 0f);
        visual.localRotation = Quaternion.Slerp(visual.localRotation, lean, 8f * Time.deltaTime);

        // Atterrissage détecté : « je ne touchais pas le sol, maintenant oui »
        bool grounded = movement.IsGrounded;
        if (grounded && !wasGrounded) squash = 1f;
        wasGrounded = grounded;
        squash = Mathf.MoveTowards(squash, 0f, 5f * Time.deltaTime);   // revient en 0,2 s

        // Étirement en l'air : plus on va vite (monter OU tomber), plus il s'allonge
        float stretch = grounded ? 0f
            : Mathf.Clamp(Mathf.Abs(movement.VerticalVelocity) * stretchAmount, 0f, 0.2f);

        float breathe = Mathf.Sin(t * floatSpeed) * 0.02f;

        // Plus haut ⇒ plus fin (et inversement) : le "volume" reste à peu près le même
        float sy  = 1f + breathe + stretch - squash * landSquash;
        float sxz = 1f - breathe * 0.5f - stretch * 0.5f + squash * landSquash * 0.6f;
        visual.localScale = new Vector3(sxz, sy, sxz);
    }

    // ---------------- Le bas du drap qui ondule ----------------
    void AnimateHem(float t, float speed01)
    {
        for (int ring = 0; ring < hemRings; ring++)
        {
            float falloff = 1f - ring / (float)hemRings;        // fort tout en bas, nul plus haut
            float amp = hemAmplitude * falloff * (1f + speed01 * 0.7f);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                // 2 vagues mélangées : 4 grosses bosses + 7 petites dans l'autre sens
                float wave = Mathf.Sin(angle * 4f + t * hemWaveSpeed)
                           + 0.35f * Mathf.Sin(angle * 7f - t * hemWaveSpeed * 1.4f);
                int index = ring * Segments + i;
                vertices[index].y = baseVertices[index].y + amp * wave;
            }
        }
        bodyMesh.vertices = vertices;
        bodyMesh.RecalculateNormals();   // la lumière suit la nouvelle forme (2 560 points : très léger)
    }

    // ---------------- Bras et plume sur la tête ----------------
    void AnimateArmsAndQuill(float t, float speed01)
    {
        // En l'air : les bras se lèvent (en douceur)
        float target = movement.IsGrounded ? 0f : 1f;
        armsUp = Mathf.MoveTowards(armsUp, target, 6f * Time.deltaTime);

        float baseAngle = Mathf.Lerp(24f - speed01 * 18f, -35f, armsUp);
        float flapR = Mathf.Sin(t * floatSpeed * 1.5f) * 6f;
        float flapL = Mathf.Sin(t * floatSpeed * 1.5f + 1.2f) * 6f;   // décalé : pas un robot
        armR.localRotation = Quaternion.Euler(0f, 0f, -(baseAngle + flapR));
        armL.localRotation = Quaternion.Euler(0f, 0f,  (baseAngle + flapL));

        // La plume se balance et part vers l'arrière quand on court
        quill.localRotation = Quaternion.Euler(-speed01 * 20f, 0f, -26f + Mathf.Sin(t * 1.8f) * 4f);
    }

    // ---------------- Clignement des yeux ----------------
    void AnimateBlink()
    {
        if (blinkTimer < 0f)                       // on attend le prochain clignement
        {
            if (Time.time >= nextBlink) blinkTimer = 0f;
            return;
        }

        blinkTimer += Time.deltaTime;
        float p = blinkTimer / blinkDuration;      // 0 → 1 pendant le clignement
        if (p >= 1f)
        {
            SetEyeOpen(1f);
            blinkTimer = -1f;
            nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
            return;
        }
        // |p×2−1| : 1 → 0 → 1  (ouvert → fermé → ouvert)
        SetEyeOpen(Mathf.Abs(p * 2f - 1f));
    }

    void SetEyeOpen(float open)
    {
        for (int i = 0; i < eyes.Length; i++)
        {
            Vector3 s = eyeBaseScales[i];
            s.y *= Mathf.Max(0.08f, open);         // on écrase l'œil verticalement
            eyes[i].localScale = s;
        }
        foreach (GameObject shine in shines) shine.SetActive(open > 0.5f);
    }
}
