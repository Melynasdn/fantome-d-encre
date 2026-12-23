// ============================================================================
//  PauseMenu.cs  —  Échap : pause (GDD 4.9) — Reprendre, Recommencer, Menu, Quitter
//  Gère aussi le curseur de la souris (bloqué en jeu, libre dans les menus).
// ============================================================================
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] string menuSceneName = "MenuPrincipal";

    public static bool IsPaused { get; private set; }

    GameObject panel;
    PlumeMovement movement;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) movement = p.GetComponent<PlumeMovement>();
        Build();
        panel.SetActive(false);
        IsPaused = false;
        Time.timeScale = 1f;
    }

    void Build()
    {
        Canvas c = UIFactory.CreateCanvas("PauseCanvas", 50);
        c.transform.SetParent(transform, false);
        UIFactory.EnsureEventSystem();
        panel = UIFactory.Stretch("Pause", c.transform).gameObject;
        UIFactory.Img(panel.GetComponent<RectTransform>(), new Color(0.02f, 0.02f, 0.04f, 0.78f));   // voile sombre

        RectTransform title = UIFactory.Rect("Titre", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(800, 110));
        UIFactory.Label(title, "PAUSE", UIFactory.TitleFont, 84, UIFactory.Gold);

        Vector2 mid = new Vector2(0.5f, 0.5f), size = new Vector2(380, 70);
        UIFactory.MakeButton(panel.transform, "Reprendre",     mid, new Vector2(0, 90),   size, Resume);
        UIFactory.MakeButton(panel.transform, "Recommencer",   mid, new Vector2(0, 0),    size, () => { Resume(); SceneManager.LoadScene(SceneManager.GetActiveScene().name); });
        UIFactory.MakeButton(panel.transform, "Menu principal",mid, new Vector2(0, -90),  size, () => { Resume(); SceneManager.LoadScene(menuSceneName); });
        UIFactory.MakeButton(panel.transform, "Quitter",       mid, new Vector2(0, -180), size, Quit);
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (StoryManager.Instance != null && StoryManager.Instance.InCutscene) return;   // pas pendant une cinématique
        if (IsPaused) Resume(); else Pause();
    }

    void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;          // le temps du jeu s'arrête
        panel.SetActive(true);
        if (movement != null) movement.enabled = false;
        LockCursor(false);
    }

    void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
        if (movement != null) movement.enabled = true;
        LockCursor(true);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
