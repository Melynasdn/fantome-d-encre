using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlumeMovement : MonoBehaviour
{
    [Header("Déplacement")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float acceleration = 12f;
    [SerializeField] float turnSpeed = 12f;

    [Header("Saut")]
    [SerializeField] float gravity = -25f;
    [SerializeField] float jumpSpeed = 9f;
    [SerializeField] float jumpCutMultiplier = 0.5f;

    [Header("Saut confortable")]                       // ★
    [SerializeField] float coyoteTime = 0.12f;         // ★ temps pour sauter après avoir quitté le bord
    [SerializeField] float jumpBufferTime = 0.12f;     // ★ temps pendant lequel un appui est « gardé »
    [SerializeField] int maxAirJumps = 1;              // ★ nombre de sauts en l'air (1 = double saut)
    [SerializeField] float airJumpSpeed = 8f;          // ★ force du double saut (un peu plus faible)

    CharacterController controller;
    Transform cam;
    InputAction moveAction;
    InputAction jumpAction;
    Vector3 horizontalVelocity;
    float verticalVelocity;

    float coyoteTimer;       // ★ sablier du coyote
    float jumpBufferTimer;   // ★ sablier de la boîte aux lettres
    int airJumpsLeft;        // ★ jetons de saut aérien restants
    float controlLockTimer;  // ◆ étape 6 : temps pendant lequel Plume est « sonné » après un coup
    bool hasForwardOverride;  // ▲ étape 8 : pendant la poursuite, « devant » est imposé
    Vector3 forwardOverride;

        // ---------- Fenêtres pour les autres scripts (lecture seule) ----------
    public float Speed01 => horizontalVelocity.magnitude / moveSpeed;  // 0 = immobile, 1 = vitesse max
    public bool IsGrounded => controller.isGrounded;                   // touche le sol ?
    public float VerticalVelocity => verticalVelocity;                 // + monte, − tombe


        // Remet les vitesses à zéro (appelé après une téléportation)
    public void ResetMotion()
    {
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        controlLockTimer = 0f;
    }

    // ▲ Étape 8 : imposer la direction « devant » (Z) — ex. : fuir dans le couloir de la poursuite
    public void SetForwardOverride(Vector3 direction)
    {
        direction.y = 0f;
        forwardOverride = direction.normalized;
        hasForwardOverride = true;
    }
    public void ClearForwardOverride() => hasForwardOverride = false;

    // ◆ Étape 6 : projette Plume (quand il est touché) et bloque les commandes un court instant
    public void Knockback(Vector3 velocity, float lockTime = 0.3f)
    {
        horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        verticalVelocity = velocity.y;
        controlLockTimer = lockTime;
    }


    void Awake()
    {
        controller = GetComponent<CharacterController>();
        cam = Camera.main.transform;
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
    }

    void Update()
    {
        // ---------- DÉPLACEMENT HORIZONTAL (inchangé) ----------
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 forward = cam.forward; forward.y = 0f; forward.Normalize();
        Vector3 right   = cam.right;   right.y = 0f;   right.Normalize();
        if (hasForwardOverride) forward = forwardOverride;   // ▲ Z = fuir, Q/D restent gauche/droite de l'écran
        Vector3 wishedVelocity = (forward * input.y + right * input.x) * moveSpeed;
        if (controlLockTimer > 0f)
            controlLockTimer -= Time.deltaTime;   // ◆ sonné : on garde l'élan du recul
        else
            horizontalVelocity = Vector3.Lerp(horizontalVelocity, wishedVelocity,
                                              acceleration * Time.deltaTime);

        // ---------- ★ 1. LE SOL : remplir ou vider le sablier du coyote ----------
        bool grounded = controller.isGrounded;
        if (grounded)
        {
            coyoteTimer = coyoteTime;          // au sol : sablier plein
            airJumpsLeft = maxAirJumps;        // au sol : on récupère ses jetons
            if (verticalVelocity < 0f)
                verticalVelocity = -2f;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;     // en l'air : le sable coule
        }

        // ---------- ★ 2. LA BOÎTE AUX LETTRES : garder l'appui en mémoire ----------
        bool jumpPressed = jumpAction.WasPressedThisFrame();
        if (jumpPressed)
            jumpBufferTimer = jumpBufferTime;  // on dépose la lettre
        else
            jumpBufferTimer -= Time.deltaTime; // la lettre « vieillit »

        // ---------- ★ 3. DÉCIDER DE SAUTER ----------
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            // Saut normal : une lettre dans la boîte ET (au sol OU encore en coyote)
            verticalVelocity = jumpSpeed;
            AudioManager.Play(Sfx.Saut);   // ★ son du saut
            jumpBufferTimer = 0f;   // la lettre est utilisée
            coyoteTimer = 0f;       // le coyote aussi (sinon on pourrait sauter 2 fois)
        }
        else if (jumpPressed && airJumpsLeft > 0)
        {
            // Double saut : on vient d'appuyer, en l'air, et on a un jeton
            verticalVelocity = airJumpSpeed;
            AudioManager.Play(Sfx.DoubleSaut);   // ★ son du double saut
            VFX.Burst(transform.position + Vector3.up * 0.2f, new Color(0.85f, 0.9f, 1f), 14, 1.5f, 0.08f);   // ★ petit nuage
            airJumpsLeft--;         // on dépense le jeton
            jumpBufferTimer = 0f;
        }

        // Saut variable (inchangé)
        if (jumpAction.WasReleasedThisFrame() && verticalVelocity > 0f)
            verticalVelocity *= jumpCutMultiplier;

        // Gravité (inchangé)
        verticalVelocity += gravity * Time.deltaTime;

        // ---------- MOUVEMENT (inchangé) ----------
        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // ---------- ROTATION (inchangé) ----------
        if (horizontalVelocity.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(horizontalVelocity);
            transform.rotation = Quaternion.Slerp(transform.rotation, target,
                                                  turnSpeed * Time.deltaTime);
        }
    }
}