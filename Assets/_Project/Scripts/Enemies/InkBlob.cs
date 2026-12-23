// ============================================================================
//  InkBlob.cs  —  La tache d'encre vivante (GDD 3.7)
//  Patrouille au sol, fait demi-tour devant un mur ou un bord (détectés par rayons),
//  marque une petite pause après chaque demi-tour, ignore le joueur… mais le blesse s'il le touche.
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Hazard))]
public class InkBlob : MonoBehaviour
{
    [Header("Patrouille")]
    [SerializeField] float speed = 1.7f;              // ≈ 55 px/s du GDD
    [SerializeField] float turnPause = 0.4f;          // pause après demi-tour (évite de trembler)
    [SerializeField] float wallCheckDistance = 0.6f;  // distance du rayon « mur devant ? »
    [SerializeField] float ledgeCheckAhead = 0.55f;   // où on regarde le sol, devant soi
    [SerializeField] float maxStepDown = 0.3f;        // plus bas que ça = un vide
    [SerializeField] LayerMask obstacleMask = ~0;     // murs et sols (pas le joueur)

    [Header("Contact")]
    [SerializeField] float hitRadius = 0.75f;

    Hazard hazard;
    PlumeHealth player;
    Transform visual;
    float pauseTimer;

    void Start()
    {
        hazard = GetComponent<Hazard>();
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.GetComponent<PlumeHealth>();
        visual = transform.Find("Visuel");
    }

    void Update()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
        }
        else if (ShouldTurn())
        {
            transform.Rotate(0f, 180f, 0f);   // demi-tour
            pauseTimer = turnPause;
        }
        else
        {
            transform.position += transform.forward * speed * Time.deltaTime;
        }

        Animate();
        CheckPlayerContact();
    }

    // Deux rayons invisibles : un DEVANT (mur ?), un VERS LE BAS un peu plus loin (vide ?)
    bool ShouldTurn()
    {
        Vector3 center = transform.position + Vector3.up * 0.3f;
        if (Physics.Raycast(center, transform.forward, wallCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
            return true;   // un mur

        Vector3 ahead = transform.position + transform.forward * ledgeCheckAhead + Vector3.up * 0.5f;
        float rayLength = 0.5f + maxStepDown + 0.5f;
        if (!Physics.Raycast(ahead, Vector3.down, out RaycastHit hit, rayLength, obstacleMask, QueryTriggerInteraction.Ignore))
            return true;   // rien sous le rayon : un grand vide

        return hit.distance > 0.5f + maxStepDown;   // le sol devant est trop bas : un bord
    }

    // Squash & stretch : la tache « rampe » en s'écrasant et s'étirant
    void Animate()
    {
        float intensity = pauseTimer > 0f ? 0.04f : 0.12f;
        float s = Mathf.Sin(Time.time * 8f) * intensity;
        visual.localScale = new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f);
    }

    // On mesure simplement la distance avec Plume
    void CheckPlayerContact()
    {
        if (player == null) return;
        Vector3 d = player.transform.position - transform.position;
        float horizontal = new Vector2(d.x, d.z).magnitude;
        if (horizontal < hitRadius && Mathf.Abs(d.y) < 1.2f)
            hazard.HitPlayer(player);
    }

    // Dessine les rayons dans la Scene (aide visuelle pour nous, invisible dans le jeu)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 center = transform.position + Vector3.up * 0.3f;
        Gizmos.DrawLine(center, center + transform.forward * wallCheckDistance);
        Vector3 ahead = transform.position + transform.forward * ledgeCheckAhead + Vector3.up * 0.5f;
        Gizmos.DrawLine(ahead, ahead + Vector3.down * (0.5f + maxStepDown));
    }
}
