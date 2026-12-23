// ============================================================================
//  PlumeHealth.cs  —  Les cœurs de Plume, les dégâts, le recul et le retour en arrière
//  Règles du GDD : 3 cœurs, 1,5 s d'invulnérabilité (clignote), recul quand on est touché,
//  tomber = −1 cœur + retour au dernier endroit sûr, 0 cœur = évanoui → dernier checkpoint.
// ============================================================================
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlumeMovement))]
public class PlumeHealth : MonoBehaviour
{
    [SerializeField] int maxHearts = 3;
    [SerializeField] float invulnerableTime = 1.5f;
    [SerializeField] float knockbackSide = 4f;     // recul horizontal (m/s)
    [SerializeField] float knockbackUp = 6f;       // petit bond vers le haut (m/s)
    [SerializeField] float fallLimitY = -10f;      // en dessous : on est tombé du niveau
    [SerializeField] float faintDuration = 2f;     // temps « évanoui » avant de revenir

    public int Hearts { get; private set; }
    public int MaxHearts => maxHearts;
    public bool IsInvulnerable => invulTimer > 0f;
    public bool IsDead { get; private set; }

    public event Action<int> HeartsChanged;
    public event Action Fainted;

    CharacterController controller;
    PlumeMovement movement;
    PlumePhase phase;
    Renderer[] renderers;          // tous les morceaux visibles (pour clignoter)

    Vector3 lastSafePosition;      // dernier sol sûr (pour les petites erreurs)
    Vector3 checkpoint;            // dernier checkpoint (pour l'évanouissement)
    Collider groundCollider;       // sur quoi Plume marche en ce moment
    float invulTimer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement   = GetComponent<PlumeMovement>();
        phase      = GetComponent<PlumePhase>();
        renderers  = transform.Find("Visuel").GetComponentsInChildren<Renderer>();

        Hearts = maxHearts;
        lastSafePosition = checkpoint = transform.position;
    }

    void Update()
    {
        // 1. Clignotement pendant l'invulnérabilité (visible 0,1 s / caché 0,1 s)
        if (invulTimer > 0f)
        {
            invulTimer -= Time.deltaTime;
            bool visible = invulTimer <= 0f || Mathf.Repeat(invulTimer, 0.2f) > 0.1f;
            SetVisible(visible);
        }

        if (IsDead) return;

        // 2. Tombé hors du niveau ?
        if (transform.position.y < fallLimitY)
        {
            TakeDamage(1, transform.position, false);
            if (!IsDead) RespawnAtSafe();
            return;
        }

        // 3. Retenir le dernier endroit sûr : au sol, pas en Phase, pas sur un danger, pas dans un mur
        bool phasing = phase != null && phase.IsPhasing;
        bool safeGround = groundCollider != null && groundCollider.GetComponent<Hazard>() == null;
        bool insideWall = phase != null && phase.IsInsideWall();
        if (movement.IsGrounded && !phasing && safeGround && !insideWall)
            lastSafePosition = transform.position;
        groundCollider = null;   // sera re-rempli au prochain Move
    }

    // Appelé AUTOMATIQUEMENT par le CharacterController à chaque contact pendant un Move
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > 0.6f) groundCollider = hit.collider;   // surface « plate » = le sol

        Hazard hazard = hit.collider.GetComponent<Hazard>();
        if (hazard != null) hazard.HitPlayer(this);
    }

    public void TakeDamage(int amount, Vector3 sourcePosition, bool knockback = true)
    {
        if (IsDead || IsInvulnerable) return;

        Hearts = Mathf.Max(0, Hearts - amount);
        HeartsChanged?.Invoke(Hearts);
        invulTimer = invulnerableTime;
        AudioManager.Play(Sfx.Blessure);                                              // ★ son
        VFX.Burst(transform.position + Vector3.up, new Color(0.1f, 0.12f, 0.25f), 25);  // ★ éclaboussure d'encre

        if (knockback)
        {
            Vector3 away = transform.position - sourcePosition;   // direction « loin du danger »
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            movement.Knockback(away.normalized * knockbackSide + Vector3.up * knockbackUp);
        }

        if (Hearts == 0) StartCoroutine(Faint());
    }

    public void Heal(int amount)
    {
        Hearts = Mathf.Min(maxHearts, Hearts + amount);
        HeartsChanged?.Invoke(Hearts);
    }

    public void RespawnAtSafe() => Teleport(lastSafePosition);
    public void RespawnAtCheckpoint() => Teleport(checkpoint);   // ▲ étape 8 : vu par le Bibliothécaire

    public void SetCheckpoint(Vector3 position)
    {
        checkpoint = position;
        lastSafePosition = position;
    }

    // Coroutine : une fonction qui peut « faire une pause » (yield) puis reprendre plus tard
    IEnumerator Faint()
    {
        IsDead = true;
        Fainted?.Invoke();
        movement.enabled = false;   // plus de contrôle
        AudioManager.Play(Sfx.Evanoui);
        if (HUD.Instance != null) HUD.Instance.FadeTo(0.85f, 0.8f);   // ★ l'écran s'assombrit
        if (GameState.Instance != null) GameState.Instance.ShowMessage("Plume s'est évanoui…", faintDuration);

        yield return new WaitForSeconds(faintDuration);   // ⏸️ pause de 2 s

        Teleport(checkpoint);
        if (HUD.Instance != null) HUD.Instance.FadeTo(0f, 0.8f);
        Hearts = maxHearts;
        HeartsChanged?.Invoke(Hearts);
        IsDead = false;
        movement.enabled = true;
        invulTimer = invulnerableTime;
    }

    void Teleport(Vector3 position)
    {
        controller.enabled = false;   // le CharacterController doit être éteint pour être téléporté
        transform.position = position;
        controller.enabled = true;
        movement.ResetMotion();
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers) r.enabled = visible;
    }
}
