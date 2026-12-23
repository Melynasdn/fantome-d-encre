// ============================================================================
//  BookBat.cs  —  Le livre-chauve-souris (GDD 3.7)
//  Dort en flottant sur place. Si Plume est à moins de 7,5 m ET visible (pas de mur entre eux),
//  il accélère vers lui. Il est bloqué par les murs (Rigidbody) : traverser une étagère
//  avec le Phase permet de le semer !
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Hazard))]
public class BookBat : MonoBehaviour
{
    [Header("Chasse")]
    [SerializeField] float detectRadius = 7.5f;   // ≈ 240 px du GDD
    [SerializeField] float maxSpeed = 2.5f;       // ≈ 75 px/s
    [SerializeField] float acceleration = 12f;    // ≈ 400 px/s²
    [SerializeField] float returnSpeed = 1.2f;    // vitesse pour rentrer « à la maison »
    [SerializeField] LayerMask wallMask = ~0;     // ce qui bloque la vue (murs, étagères)
    [SerializeField] float hitRadius = 0.7f;

    [Header("Animation")]
    [SerializeField] float bobHeight = 0.25f;
    [SerializeField] float bobSpeed = 2f;
    [SerializeField] float flapSpeedIdle = 6f;
    [SerializeField] float flapSpeedChase = 14f;

    Rigidbody rb;
    Hazard hazard;
    PlumeHealth player;
    Transform visual, wingL, wingR;
    Vector3 home;          // sa place de départ
    bool chasing;
    float flapTime;
    float cooldown;        // ◆ après une morsure, il rentre chez lui un moment

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;                                  // il vole
        rb.constraints = RigidbodyConstraints.FreezeRotation;   // la physique ne le fait pas tourner
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) rb.excludeLayers = 1 << playerLayer;   // il ne « pousse » pas Plume

        hazard = GetComponent<Hazard>();
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.GetComponent<PlumeHealth>();

        visual = transform.Find("Visuel");
        wingL = visual.Find("Aile_G");
        wingR = visual.Find("Aile_D");
        home = transform.position;
    }

    // FixedUpdate : le rythme de la PHYSIQUE (50 fois/s) — c'est là qu'on règle la vitesse d'un Rigidbody
    void FixedUpdate()
    {
        if (cooldown > 0f) cooldown -= Time.fixedDeltaTime;
        chasing = cooldown <= 0f && CanSeePlayer();

        Vector3 target;
        float speed;
        if (chasing)
        {
            target = player.transform.position + Vector3.up;   // vise la poitrine de Plume
            speed = maxSpeed;
        }
        else
        {
            target = home + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            speed = returnSpeed;
        }

        Vector3 toTarget = target - rb.position;
        Vector3 desired = toTarget.magnitude > 0.05f
            ? toTarget.normalized * Mathf.Min(speed, toTarget.magnitude * 2f)   // ralentit en arrivant
            : Vector3.zero;

        // Accélération progressive vers la vitesse voulue
        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, desired, acceleration * Time.fixedDeltaTime);
    }

    // Plume est-il assez près ET visible (aucun mur entre nous) ?
    bool CanSeePlayer()
    {
        if (player == null || player.IsDead) return false;
        Vector3 eye = rb.position;
        Vector3 target = player.transform.position + Vector3.up;
        if ((target - eye).sqrMagnitude > detectRadius * detectRadius) return false;   // trop loin
        return !Physics.Linecast(eye, target, wallMask, QueryTriggerInteraction.Ignore); // un mur bloque ?
    }

    void Update()
    {
        // Battements d'ailes (plus rapides en chasse)
        flapTime += Time.deltaTime * (chasing ? flapSpeedChase : flapSpeedIdle);
        float angle = 25f + 35f * Mathf.Sin(flapTime);
        wingL.localRotation = Quaternion.Euler(0f, -angle, 0f);
        wingR.localRotation = Quaternion.Euler(0f,  angle, 0f);

        // Regarder Plume (en chasse) ou sa direction
        if (chasing)
        {
            Vector3 look = player.transform.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(look), 6f * Time.deltaTime);
        }

        // Contact avec Plume
        if (player != null)
        {
            Vector3 chest = player.transform.position + Vector3.up * 0.9f;
            if (Vector3.Distance(chest, transform.position) < hitRadius + 0.4f && !player.IsInvulnerable)
            {
                hazard.HitPlayer(player);
                rb.linearVelocity = (transform.position - chest).normalized * 3f;   // il recule après avoir mordu
                cooldown = 3f;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.4f);
        Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, detectRadius);
    }
}
