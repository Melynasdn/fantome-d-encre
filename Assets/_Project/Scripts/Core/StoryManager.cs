// ============================================================================
//  StoryManager.cs  —  Le « metteur en scène » : prologue, souvenirs, événements,
//  les 12 coups de minuit et la révélation finale.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum StoryEventType { WindowShadow, Clock2330, Footsteps, FallingShelf, Ending, Hint }

public class StoryManager : MonoBehaviour
{
    public static StoryManager Instance { get; private set; }

    [Header("Références (remplies par l'outil)")]
    [SerializeField] Transform windowSilhouette;   // l'ombre qui passe derrière le vitrail
    [SerializeField] GameObject chaseCamera;       // réutilisée pour cadrer la révélation
    [SerializeField] Transform plumeEndPoint;      // où se tient Plume pendant la révélation
    [SerializeField] Transform victorEndPoint;     // où se tient Victor
    [SerializeField] string menuSceneName = "MenuPrincipal";
    [SerializeField] bool playPrologue = true;

    public bool InCutscene { get; private set; }

    PlumeMovement movement;
    PlumeHealth health;
    Librarian librarian;
    bool chaseDone, endingDone, skipRequested;
    int chimesRung;

    void Awake() { Instance = this; }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        movement = p.GetComponent<PlumeMovement>();
        health = p.GetComponent<PlumeHealth>();
        librarian = FindAnyObjectByType<Librarian>();
        GameState.Instance.PageCollected += OnPageCollected;

        if (playPrologue) StartCoroutine(Prologue());
        else { HUD.Instance.ShowLevelTitle(); PauseMenu.LockCursor(true); }
    }

    void OnDestroy()
    {
        if (GameState.Instance != null) GameState.Instance.PageCollected -= OnPageCollected;
    }

    void Update()
    {
        // Passer le prologue : Espace, Entrée ou clic
        if (InCutscene && !endingDone &&
            ((Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) ||
             (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)))
            skipRequested = true;
    }

    // =========================================================================
    //  0 · PROLOGUE
    // =========================================================================
    IEnumerator Prologue()
    {
        InCutscene = true;
        movement.enabled = false;
        HUD.Instance.FadeTo(1f, 0f);            // écran noir
        HUD.Instance.SetHudVisible(false);
        GameState.Instance.TimerRunning = false;
        yield return null;

        string[] lines =
        {
            "Grande Bibliothèque — 23 h 00",
            "Cette nuit, quelqu'un a arraché les pages de mon livre.",
            "Si la dernière page brûle avant minuit…",
            "… je disparaîtrai pour toujours."
        };
        foreach (string line in lines)
        {
            if (skipRequested) break;
            yield return HUD.Instance.TypeCenter(line, 0.045f);
            yield return WaitOrSkip(1.6f);
            yield return HUD.Instance.HideCenter(0.6f);
        }

        HUD.Instance.HideCenterImmediate();
        HUD.Instance.FadeTo(0f, 2.5f);           // la bibliothèque apparaît
        AudioManager.Play(Sfx.Page, 0.6f);
        yield return new WaitForSeconds(1.2f);

        HUD.Instance.SetHudVisible(true);
        HUD.Instance.ShowLevelTitle();
        HUD.Instance.ShowHint("ZQSD : se déplacer  ·  Espace : sauter (deux fois en l'air)  ·  Souris : caméra", 6f);
        movement.enabled = true;
        GameState.Instance.TimerRunning = true;
        PauseMenu.LockCursor(true);
        InCutscene = false;
    }

    IEnumerator WaitOrSkip(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skipRequested) { t += Time.deltaTime; yield return null; }
    }

    // =========================================================================
    //  SOUVENIRS (pages)
    // =========================================================================
    void OnPageCollected(int index, string memory)
    {
        AudioManager.Play(Sfx.Page);
        HUD.Instance.ShowMemory(index, memory);
        if (index == 1)
            HUD.Instance.ShowHint("Les étagères qui brillent en cyan peuvent être traversées : maintiens Shift (ou clic droit)", 7f);
    }

    // =========================================================================
    //  ÉVÉNEMENTS (zones StoryTrigger)
    // =========================================================================
    public bool HandleEvent(StoryEventType type, string text, Transform target)
    {
        switch (type)
        {
            case StoryEventType.WindowShadow: StartCoroutine(WindowShadow()); return true;
            case StoryEventType.Clock2330:    StartCoroutine(Clock2330());    return true;
            case StoryEventType.Footsteps:    StartCoroutine(Footsteps());    return true;
            case StoryEventType.FallingShelf: if (target != null) StartCoroutine(FallingShelf(target)); return true;
            case StoryEventType.Hint:         HUD.Instance.ShowHint(text, 6f); return true;
            case StoryEventType.Ending:
                if (!chaseDone || endingDone) return false;   // pas encore le moment
                StartCoroutine(Ending());
                return true;
        }
        return false;
    }

    // Séquence 1 : l'ombre du Bibliothécaire passe derrière le vitrail
    IEnumerator WindowShadow()
    {
        if (windowSilhouette == null) yield break;
        windowSilhouette.gameObject.SetActive(true);
        Vector3 start = windowSilhouette.localPosition;
        Vector3 end = start + Vector3.right * 8f;
        AudioManager.Play(Sfx.PasLourd, 0.35f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 5f;
            windowSilhouette.localPosition = Vector3.Lerp(start, end, t);
            if (Mathf.Repeat(t * 6f, 1f) < Time.deltaTime / 5f * 6f) AudioManager.Play(Sfx.PasLourd, 0.25f);
            yield return null;
        }
        windowSilhouette.gameObject.SetActive(false);
        HUD.Show("… Qui était-ce, derrière le vitrail ?", 3f);
    }

    // Séquence 3 : l'horloge sonne 23 h 30
    IEnumerator Clock2330()
    {
        AudioManager.Play(Sfx.Cloche, 1f, 0f);
        HUD.Instance.Flash(new Color(0.8f, 0.85f, 1f), 0.25f);
        yield return new WaitForSeconds(0.6f);
        HUD.Show("Quelque part, une horloge sonne… 23 h 30. Le temps presse.", 4f);
    }

    // Séquence 4 : des pas lourds se rapprochent
    IEnumerator Footsteps()
    {
        for (int i = 0; i < 5; i++)
        {
            AudioManager.Play(Sfx.PasLourd, 0.3f + i * 0.17f);
            yield return new WaitForSeconds(0.75f);
        }
        HUD.Show("Des pas… lourds… Ils se rapprochent.", 3f);
    }

    // Séquence 6 : une étagère s'effondre derrière Plume
    IEnumerator FallingShelf(Transform shelf)
    {
        AudioManager.Play(Sfx.ChuteLivres);
        Quaternion from = shelf.rotation;
        Quaternion to = from * Quaternion.Euler(0f, 0f, -75f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            shelf.rotation = Quaternion.Slerp(from, to, t * t);   // t² : accélère comme une vraie chute
            yield return null;
        }
        VFX.Burst(shelf.position, new Color(0.9f, 0.8f, 0.6f), 40, 3f, 0.15f);
    }

    // Les 12 coups de minuit, répartis le long du couloir (appelé par ChaseSequence)
    public void ChaseProgress(float progress01)
    {
        int target = Mathf.Clamp(Mathf.FloorToInt(progress01 * 12f) + 1, 1, 12);
        while (chimesRung < target)
        {
            chimesRung++;
            AudioManager.Play(Sfx.Cloche, 0.55f, 0f);
            HUD.Show("Minuit sonne…  " + chimesRung, 1.2f);
        }
    }

    public void OnChaseStarted() => AudioManager.PlayChase();

    public void OnChaseEnded()
    {
        chaseDone = true;
        AudioManager.StopMusic(3f);
        HUD.Instance.ShowHint("Le pupitre… Dépose les pages.", 5f);
    }

    // =========================================================================
    //  7 · LA RÉVÉLATION
    // =========================================================================
    IEnumerator Ending()
    {
        endingDone = true;
        InCutscene = true;
        GameState.Instance.TimerRunning = false;
        movement.enabled = false;
        HUD.Instance.SetHudVisible(false);

        // Mise en place : Plume devant le pupitre, Victor derrière lui
        Teleport(movement.transform, plumeEndPoint);
        if (librarian != null)
        {
            librarian.StopHunt();
            librarian.transform.SetPositionAndRotation(victorEndPoint.position, Quaternion.LookRotation(Vector3.forward));
        }
        if (chaseCamera != null) chaseCamera.SetActive(true);
        yield return new WaitForSeconds(1.5f);

        AudioManager.Play(Sfx.Page);
        VFX.Burst(plumeEndPoint.position + new Vector3(0f, 1.3f, 2.5f), UIFactory.Gold, 60, 2f, 0.12f);
        yield return HUD.Instance.TypeCenter("Les trois pages se recollent. La plume se lève… et écrit :", 0.04f, 40);
        yield return new WaitForSeconds(2f);
        yield return HUD.Instance.HideCenter();

        yield return HUD.Instance.TypeCenter("« … et la bougie fut renversée par", 0.07f, 50);
        yield return new WaitForSeconds(1.2f);
        AudioManager.Play(Sfx.Alerte, 0.9f, 0f);
        if (librarian != null) librarian.RevealFace();
        HUD.Instance.SetCenterText("« … et la bougie fut renversée par\nVictor Lacroix. »", 50);
        yield return new WaitForSeconds(3.5f);
        yield return HUD.Instance.HideCenter(1f);

        HUD.Instance.FadeTo(1f, 2.5f);
        yield return new WaitForSeconds(3f);
        yield return HUD.Instance.TypeCenter("Il reste quatre chapitres à retrouver…", 0.06f, 48);
        yield return new WaitForSeconds(3f);
        yield return HUD.Instance.HideCenter(1f);

        ShowEndScreen();
    }

    void Teleport(Transform who, Transform where)
    {
        CharacterController cc = who.GetComponent<CharacterController>();
        cc.enabled = false;
        who.SetPositionAndRotation(where.position, where.rotation);
        cc.enabled = true;
    }

    // =========================================================================
    //  ÉCRAN DE FIN (score du GDD : +500, bonus de temps = 1000 − 5 × secondes)
    // =========================================================================
    void ShowEndScreen()
    {
        GameState g = GameState.Instance;
        int seconds = Mathf.RoundToInt(g.ElapsedTime);
        int timeBonus = Mathf.Max(0, 1000 - 5 * seconds);
        g.AddScore(500 + timeBonus);
        AudioManager.Play(Sfx.Victoire);
        AudioManager.PlayTheme();
        PauseMenu.LockCursor(false);

        Canvas c = UIFactory.CreateCanvas("FinCanvas", 60);
        UIFactory.EnsureEventSystem();
        RectTransform panel = UIFactory.Rect("Fin", c.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 700));
        UIFactory.Panel(panel, 0.9f);

        RectTransform t1 = UIFactory.Rect("Titre", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(860, 80));
        UIFactory.Label(t1, "Chapitre I retrouvé", UIFactory.TitleFont, 54, UIFactory.Gold);

        string stats =
            "Pages retrouvées :  " + g.Pages + " / " + g.TotalPages + "\n" +
            "Livres bonus :  " + g.BonusBooks + " / " + g.TotalBonusBooks + "\n" +
            "Temps :  " + (seconds / 60) + " min " + (seconds % 60).ToString("00") + " s\n" +
            "Bonus de fin :  +500     Bonus de temps :  +" + timeBonus + "\n\n" +
            "SCORE FINAL :  " + g.Score;
        RectTransform t2 = UIFactory.Rect("Stats", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(800, 330));
        UIFactory.Label(t2, stats, UIFactory.TextFont, 36, UIFactory.Cream);

        UIFactory.MakeButton(panel, "Rejouer", new Vector2(0.5f, 0), new Vector2(-170, 80), new Vector2(300, 70),
                         () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        UIFactory.MakeButton(panel, "Menu", new Vector2(0.5f, 0), new Vector2(170, 80), new Vector2(300, 70),
                         () => SceneManager.LoadScene(menuSceneName));
    }
}
