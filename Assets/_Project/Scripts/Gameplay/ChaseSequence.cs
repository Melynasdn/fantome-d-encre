// ============================================================================
//  ChaseSequence.cs  —  Séquence 6 : la poursuite de minuit
//  Se déclenche quand Plume entre dans le couloir APRÈS avoir pris la 3e page.
//  - la caméra de poursuite s'active (elle filme Plume DE FACE, la vague derrière lui)
//  - « Z » devient « fuir vers le bout du couloir »
//  - la vague d'encre avance ; si elle rattrape Plume → évanoui → on recommence au début du couloir
// ============================================================================
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ChaseSequence : MonoBehaviour
{
    [SerializeField] Transform inkWave;          // le mur d'encre
    [SerializeField] float waveSpeed = 4.3f;     // un peu moins que Plume (5 m/s) : serré mais faisable
    [SerializeField] float startDelay = 1.2f;    // le temps de comprendre « cours ! »
    [SerializeField] float endZ = 131f;          // ligne d'arrivée (entrée du pupitre)
    [SerializeField] Librarian librarian;
    [SerializeField] GameObject chaseCamera;     // CM_Poursuite (s'active = prend la main)

    PlumeHealth player;
    PlumeMovement movement;
    Vector3 waveStart;
    bool armed;      // la 3e page a été prise
    bool running;
    bool done;
    float delayTimer;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        GameObject p = GameObject.FindWithTag("Player");
        player = p.GetComponent<PlumeHealth>();
        movement = p.GetComponent<PlumeMovement>();
        player.Fainted += OnPlayerFainted;
        GameState.Instance.PageCollected += OnPageCollected;

        waveStart = inkWave.position;
        inkWave.gameObject.SetActive(false);                 // cachée jusqu'au début
        if (chaseCamera != null) chaseCamera.SetActive(false);
    }

    void OnDestroy()
    {
        if (player != null) player.Fainted -= OnPlayerFainted;
        if (GameState.Instance != null) GameState.Instance.PageCollected -= OnPageCollected;
    }

    void OnPageCollected(int count, string memory)
    {
        if (count >= GameState.Instance.TotalPages) armed = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (armed && !running && !done && other.CompareTag("Player")) Begin();
    }

    void Begin()
    {
        running = true;
        if (librarian != null) librarian.StopHunt();
        if (chaseCamera != null) chaseCamera.SetActive(true);   // ▶ Cinemachine glisse vers cette caméra
        movement.SetForwardOverride(Vector3.forward);            // Z = fuir vers +Z
        ResetWave();
        GameState.Instance.ShowMessage("COURS !", 1.5f);
        if (StoryManager.Instance != null) StoryManager.Instance.OnChaseStarted();   // ★ musique de poursuite
    }

    void Update()
    {
        if (!running) return;

        if (delayTimer > 0f) { delayTimer -= Time.deltaTime; return; }

        inkWave.position += Vector3.forward * waveSpeed * Time.deltaTime;

        // La vague a-t-elle rattrapé Plume ?
        if (!player.IsDead && player.transform.position.z < inkWave.position.z + 0.6f)
            player.TakeDamage(player.Hearts, inkWave.position, false);   // englouti = évanoui

        if (StoryManager.Instance != null)   // ★ les 12 coups de minuit le long du couloir
            StoryManager.Instance.ChaseProgress(Mathf.InverseLerp(waveStart.z, endZ, player.transform.position.z));

        if (player.transform.position.z >= endZ) End();
    }

    void ResetWave()
    {
        inkWave.position = waveStart;
        inkWave.gameObject.SetActive(true);
        delayTimer = startDelay;
    }

    void OnPlayerFainted()
    {
        if (running) StartCoroutine(RestartAfterFaint());
    }

    // Plume revient au checkpoint du début du couloir : on remet la vague derrière lui
    IEnumerator RestartAfterFaint()
    {
        running = false;
        yield return new WaitForSeconds(2.1f);   // le temps de l'évanouissement
        ResetWave();
        delayTimer += 0.8f;
        running = true;
    }

    void End()
    {
        running = false;
        done = true;
        if (chaseCamera != null) chaseCamera.SetActive(false);   // retour à la caméra d'exploration
        movement.ClearForwardOverride();
        if (inkWave != null) inkWave.gameObject.SetActive(false);
        if (StoryManager.Instance != null) StoryManager.Instance.OnChaseEnded();
        else GameState.Instance.ShowMessage("… Minuit.", 3f);
    }
}
