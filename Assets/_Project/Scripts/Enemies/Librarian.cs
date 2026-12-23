// ============================================================================
//  Librarian.cs  —  Le Bibliothécaire (Victor), séquences 5 et 6
//  RONDE : marche de point en point, s'arrête et balaie la salle avec sa lanterne.
//  DÉTECTION : Plume est vu s'il est DANS le cône de lumière ET qu'aucun meuble ne le cache.
//              La lanterne rougit progressivement (le joueur a un instant pour réagir).
//  CHASSE : quand la 3e page est prise → « TOI. » → il fonce sur Plume.
// ============================================================================
using System.Collections;
using UnityEngine;

public class Librarian : MonoBehaviour
{
    public enum State { Patrol, Alert, Hunt, Idle }

    [Header("Ronde")]
    [SerializeField] Transform[] waypoints;
    [SerializeField] float patrolSpeed = 1.6f;
    [SerializeField] float waitAtPoint = 2f;        // pause à chaque point (il regarde autour)
    [SerializeField] float lookAroundAngle = 45f;   // amplitude du balayage
    [SerializeField] float turnSpeed = 4f;

    [Header("Lanterne (détection)")]
    [SerializeField] Light lantern;                 // spot : son cône = la zone dangereuse
    [SerializeField] float viewDistance = 9f;
    [SerializeField] float viewAngle = 32f;         // demi-angle du cône (degrés)
    [SerializeField] float detectTime = 0.35f;      // temps dans la lumière avant d'être repéré
    [SerializeField] LayerMask wallMask = ~0;       // ce qui cache Plume
    [SerializeField] Color calmColor = new Color(0.81f, 0.89f, 1f);
    [SerializeField] Color alertColor = new Color(1f, 0.15f, 0.1f);

    [Header("Chasse")]
    [SerializeField] float huntSpeed = 3.5f;        // moins vite que Plume (5) : on peut fuir

    public State CurrentState => state;

    State state = State.Patrol;
    PlumeHealth player;
    int index;
    float waitTimer;
    float suspicion;                // 0 → 1 : « je crois que j'ai vu quelque chose… »
    Quaternion lookBase;
    Vector3 startPosition;
    Quaternion startRotation;
    float huntPause;            // ◆ pause après avoir attrapé Plume (laisse le temps de fuir)

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.GetComponent<PlumeHealth>();
            player.Fainted += OnPlayerFainted;            // ▶ on s'abonne à l'annonce « Plume s'évanouit »
        }
        if (GameState.Instance != null) GameState.Instance.PageCollected += OnPageCollected;

        startPosition = transform.position;
        startRotation = transform.rotation;
        if (lantern != null)
        {
            lantern.spotAngle = viewAngle * 2f;           // le cône VISIBLE = le cône de DÉTECTION (honnête)
            lantern.range = viewDistance + 2f;
            lantern.color = calmColor;
        }
    }

    void OnDestroy()   // toujours se désabonner quand on disparaît
    {
        if (player != null) player.Fainted -= OnPlayerFainted;
        if (GameState.Instance != null) GameState.Instance.PageCollected -= OnPageCollected;
    }

    void Update()
    {
        switch (state)
        {
            case State.Patrol: Patrol(); Watch(); break;
            case State.Hunt:   Hunt();           break;
        }
    }

    // ---------------- RONDE ----------------
    void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        if (waitTimer > 0f)   // il est arrêté : il tourne la tête à gauche puis à droite
        {
            waitTimer -= Time.deltaTime;
            float t = 1f - waitTimer / waitAtPoint;                       // 0 → 1
            float yaw = Mathf.Sin(t * Mathf.PI * 2f) * lookAroundAngle;
            transform.rotation = lookBase * Quaternion.Euler(0f, yaw, 0f);
            return;
        }

        Vector3 target = waypoints[index].position;
        if (MoveTowards(target, patrolSpeed))          // arrivé au point ?
        {
            index = (index + 1) % waypoints.Length;     // % : après le dernier, on revient au premier
            waitTimer = waitAtPoint;
            lookBase = transform.rotation;
        }
    }

    // Avance vers une cible (sur le sol) et s'oriente ; renvoie vrai quand on est arrivé
    bool MoveTowards(Vector3 target, float speed)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float distance = to.magnitude;
        if (distance < 0.1f) return true;

        transform.position += to.normalized * Mathf.Min(speed * Time.deltaTime, distance);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), turnSpeed * Time.deltaTime);
        return false;
    }

    // ---------------- DÉTECTION ----------------
    void Watch()
    {
        if (CanSeePlayer()) suspicion += Time.deltaTime / detectTime;          // monte vite
        else                suspicion -= Time.deltaTime / (detectTime * 2f);   // redescend doucement
        suspicion = Mathf.Clamp01(suspicion);

        if (lantern != null) lantern.color = Color.Lerp(calmColor, alertColor, suspicion);
        if (suspicion >= 1f) Caught();
    }

    // 3 questions : assez près ? dans le cône ? rien qui le cache ?
    bool CanSeePlayer()
    {
        if (player == null || player.IsDead || lantern == null) return false;

        Vector3 eye = lantern.transform.position;
        Vector3 target = player.transform.position + Vector3.up * 0.9f;   // la poitrine de Plume
        Vector3 toPlayer = target - eye;

        if (toPlayer.magnitude > viewDistance) return false;                           // 1. trop loin
        if (Vector3.Angle(lantern.transform.forward, toPlayer) > viewAngle) return false; // 2. hors du cône
        return !Physics.Linecast(eye, target, wallMask, QueryTriggerInteraction.Ignore); // 3. caché ?
    }

    void Caught()
    {
        suspicion = 0f;
        if (GameState.Instance != null) GameState.Instance.ShowMessage("Le Bibliothécaire t'a vu !", 2f);
        player.TakeDamage(1, transform.position, false);
        if (!player.IsDead) player.RespawnAtCheckpoint();   // retour à l'entrée de la salle
    }

    // ---------------- CHASSE (séquence 6) ----------------
    void OnPageCollected(int count, string memory)
    {
        if (count >= GameState.Instance.TotalPages && state == State.Patrol)
            StartCoroutine(Alert());
    }

    IEnumerator Alert()
    {
        state = State.Alert;
        if (lantern != null) lantern.color = alertColor;
        AudioManager.Play(Sfx.ChuteLivres);      // ★ Plume fait tomber un livre…
        AudioManager.Play(Sfx.Alerte);
        GameState.Instance.ShowMessage("« TOI. »", 2f);

        // Il se tourne lentement vers Plume… (1 seconde de suspense)
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime;
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 5f * Time.deltaTime);
            yield return null;   // ⏸️ attendre l'image suivante
        }
        state = State.Hunt;
    }

    void Hunt()
    {
        if (player == null || player.IsDead) return;
        if (huntPause > 0f) { huntPause -= Time.deltaTime; return; }
        MoveTowards(player.transform.position, huntSpeed);

        Vector3 d = player.transform.position - transform.position;
        d.y = 0f;
        if (d.magnitude < 1.2f)
        {
            // ◆ Attrapé : −1 cœur, retour à l'entrée de la salle, et Victor recule à sa place
            player.TakeDamage(1, transform.position, false);
            if (!player.IsDead) player.RespawnAtCheckpoint();
            transform.SetPositionAndRotation(startPosition, startRotation);
            huntPause = 2.5f;
            if (GameState.Instance != null) GameState.Instance.ShowMessage("Il t'a rattrapé… Cours vers la porte nord !", 3f);
        }
    }

    // Appelé par la séquence de poursuite : la vague d'encre prend le relais
    public void StopHunt()
    {
        StopAllCoroutines();
        state = State.Idle;
    }

    // ★ La révélation : le chapeau et le masque à bec tombent… c'est Victor
    public void RevealFace()
    {
        StopAllCoroutines();
        state = State.Idle;
        if (lantern != null) lantern.color = calmColor;
        StartCoroutine(RevealRoutine());
    }

    IEnumerator RevealRoutine()
    {
        Transform v = transform.Find("Visuel");
        Transform[] falling = { v.Find("Bec"), v.Find("Chapeau_Bord"), v.Find("Chapeau_Haut") };
        Transform head = v.Find("Tete");
        if (head != null) head.GetComponent<Renderer>().material.color = new Color(0.79f, 0.66f, 0.54f);   // un visage humain
        foreach (Transform e in new[] { v.Find("Oeil_G"), v.Find("Oeil_D") })
            if (e != null) e.GetComponent<Renderer>().material.color = new Color(0.1f, 0.08f, 0.08f);

        float t = 0f;
        Vector3[] start = new Vector3[falling.Length];
        for (int i = 0; i < falling.Length; i++) if (falling[i] != null) { falling[i].SetParent(null, true); start[i] = falling[i].position; }
        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            for (int i = 0; i < falling.Length; i++)
            {
                if (falling[i] == null) continue;
                Vector3 p = start[i] + new Vector3(0.4f * t, 0f, 0.6f * t);
                p.y = Mathf.Lerp(start[i].y, 0.1f, t * t);
                falling[i].position = p;
                falling[i].Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.World);
            }
            yield return null;
        }
    }

    void OnPlayerFainted()
    {
        // Pendant la chasse, s'il attrape Plume, il revient à sa place de départ
        if (state == State.Hunt || state == State.Alert)
            transform.SetPositionAndRotation(startPosition, startRotation);
    }

    void OnDrawGizmosSelected()
    {
        if (lantern == null) return;
        Gizmos.color = Color.yellow;
        Vector3 eye = lantern.transform.position;
        Gizmos.DrawLine(eye, eye + Quaternion.AngleAxis(viewAngle, lantern.transform.up) * lantern.transform.forward * viewDistance);
        Gizmos.DrawLine(eye, eye + Quaternion.AngleAxis(-viewAngle, lantern.transform.up) * lantern.transform.forward * viewDistance);
    }
}
