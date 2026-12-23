// ============================================================================
//  PlumePhase.cs  —  Le pouvoir de Plume : traverser les étagères magiques
//  Maintenir Phase (Shift / clic droit / gâchette droite) tant que la jauge le permet.
//  Règles du GDD : jauge de 3 s, se vide pendant le Phase, se recharge au sol,
//  finir le Phase DANS un mur = pénalité + retour au dernier endroit sûr.
// ============================================================================
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlumeMovement))]
public class PlumePhase : MonoBehaviour
{
    [Header("Jauge (en secondes)")]
    [SerializeField] float maxGauge = 3f;            // durée max du Phase
    [SerializeField] float drainPerSecond = 1f;      // vitesse de vidage pendant le Phase
    [SerializeField] float rechargePerSecond = 1f;   // vitesse de recharge au sol
    [SerializeField] float minGaugeToStart = 0.25f;  // il faut un minimum pour (re)commencer

    [Header("Couche des murs traversables")]
    [SerializeField] string phaseWallLayerName = "PhaseWall";

    [Header("Apparence pendant le Phase")]
    [SerializeField] Material phaseMaterial;                               // corps translucide cyan
    [SerializeField] Color phaseLightColor = new Color(0.15f, 0.79f, 0.86f); // #27C9DC

    CharacterController controller;
    PlumeMovement movement;
    InputAction phaseAction;

    int playerLayer;      // la couche de Plume
    int wallLayer;        // la couche PhaseWall
    int wallMask;         // la même chose, en "masque" (pour les tests de chevauchement)

    float gauge;          // énergie restante (secondes)
    bool isPhasing;       // est-on en train de traverser ?
    Vector3 lastSafePosition;   // dernier endroit sûr (au sol, hors des murs)

    Renderer bodyRenderer;
    Material bodyOriginalMaterial;
    Light glowLight;
    ParticleSystem phaseParticles;   // ★ traînée cyan pendant le Phase
    Color glowOriginalColor;

    // ---------- Fenêtres pour les autres scripts ----------
    public bool IsPhasing => isPhasing;
    public float Gauge01 => gauge / maxGauge;                                   // 0 → 1 (pour le HUD)
    public void AddEnergy(float seconds) => gauge = Mathf.Min(maxGauge, gauge + seconds); // goutte d'encre

    void Awake()
    {
        controller  = GetComponent<CharacterController>();
        movement    = GetComponent<PlumeMovement>();
        phaseAction = InputSystem.actions.FindAction("Phase");

        playerLayer = gameObject.layer;
        wallLayer   = LayerMask.NameToLayer(phaseWallLayerName);
        if (wallLayer < 0)
            Debug.LogError("La couche « " + phaseWallLayerName + " » n'existe pas ! (Tags & Layers)");
        wallMask = 1 << wallLayer;   // masque = un seul bit allumé à la position de la couche

        gauge = maxGauge;
        lastSafePosition = transform.position;

        Transform visual = transform.Find("Visuel");
        bodyRenderer = visual.Find("Corps").GetComponent<Renderer>();
        bodyOriginalMaterial = bodyRenderer.sharedMaterial;
        glowLight = visual.Find("Lumiere").GetComponent<Light>();
        glowOriginalColor = glowLight.color;
        phaseParticles = VFX.Aura(transform, new Vector3(0f, 0.9f, 0f), phaseLightColor, 45f,
                                  new Vector3(0.9f, 1.4f, 0.9f), 0.08f, 0.6f, false);
    }

    void Update()
    {
        // 1. Décider : commencer ou arrêter ?
        bool held = phaseAction.IsPressed();

        if (!isPhasing && phaseAction.WasPressedThisFrame() && gauge >= minGaugeToStart)
            StartPhase();
        else if (isPhasing && (!held || gauge <= 0f))
            StopPhase();   // touche relâchée OU jauge vide

        // 2. La jauge : se vide pendant le Phase, se recharge au sol sinon
        if (isPhasing)
            gauge = Mathf.Max(0f, gauge - drainPerSecond * Time.deltaTime);
        else if (movement.IsGrounded)
            gauge = Mathf.Min(maxGauge, gauge + rechargePerSecond * Time.deltaTime);

        // 3. Retenir le dernier endroit sûr
        if (!isPhasing && movement.IsGrounded && !IsInsideWall())
            lastSafePosition = transform.position;
    }

    void StartPhase()
    {
        isPhasing = true;
        // « La couche de Plume ignore désormais la couche des murs magiques »
        Physics.IgnoreLayerCollision(playerLayer, wallLayer, true);

        if (phaseMaterial != null) bodyRenderer.sharedMaterial = phaseMaterial;
        glowLight.color = phaseLightColor;
        AudioManager.Play(Sfx.Phase);
        phaseParticles.Play();
    }

    void StopPhase()
    {
        isPhasing = false;
        Physics.IgnoreLayerCollision(playerLayer, wallLayer, false);   // les murs redeviennent solides

        bodyRenderer.sharedMaterial = bodyOriginalMaterial;
        glowLight.color = glowOriginalColor;
        phaseParticles.Stop();

        // Le moment de vérité : est-on resté coincé DANS un mur ?
        if (IsInsideWall())
            Trapped();
    }

    // Teste si la "bulle" de Plume (sa capsule) chevauche un mur traversable
    public bool IsInsideWall()
    {
        Vector3 center = transform.position + controller.center;
        float half = controller.height * 0.5f - controller.radius;
        Vector3 top    = center + Vector3.up * half;
        Vector3 bottom = center - Vector3.up * half;
        return Physics.CheckCapsule(top, bottom, controller.radius * 0.9f, wallMask,
                                    QueryTriggerInteraction.Ignore);
    }

    void Trapped()
    {
        Debug.Log("💥 Plume est resté coincé dans l'étagère !");
        PlumeHealth health = GetComponent<PlumeHealth>();
        if (health != null)
        {
            // ◆ Étape 6 : la vraie pénalité du GDD = −1 cœur + retour au dernier endroit sûr
            health.TakeDamage(1, transform.position, false);
            if (!health.IsDead) health.RespawnAtSafe();
            return;
        }
        // (sans PlumeHealth) : simple téléportation
        controller.enabled = false;
        transform.position = lastSafePosition;
        controller.enabled = true;
        movement.ResetMotion();
    }

    // Sécurité : si le script s'arrête en plein Phase, on remet la règle normale
    void OnDisable()
    {
        if (wallLayer >= 0) Physics.IgnoreLayerCollision(playerLayer, wallLayer, false);
    }
}
