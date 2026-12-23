// ============================================================================
//  Hazard.cs  —  Un danger : encre, piques, plus tard les ennemis
//  Fonctionne avec un collider SOLIDE (Plume marche dessus → OnControllerColliderHit)
//  ou un collider TRIGGER (Plume passe dedans → OnTriggerEnter).
// ============================================================================
using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] int damage = 1;
    [SerializeField] bool respawnToSafe = true;   // encre / vide : on revient au dernier sol sûr
    [SerializeField] bool knockback = false;      // ennemis : on est repoussé
    [SerializeField] string warning = "";          // message affiché la 1re fois

    static bool warned;   // partagé : on prévient une seule fois par partie

    public void HitPlayer(PlumeHealth health)
    {
        if (health == null || health.IsInvulnerable || health.IsDead) return;

        health.TakeDamage(damage, transform.position, knockback);
        if (!warned && warning.Length > 0) { warned = true; HUD.Show(warning, 4f); }
        if (respawnToSafe && !health.IsDead) health.RespawnAtSafe();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) HitPlayer(other.GetComponent<PlumeHealth>());
    }
}
