// ============================================================================
//  MainMenu.cs  —  Menu principal (GDD 4.9) : titre, fantôme animé, Jouer / Commandes / Quitter
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] string levelSceneName = "BibliothequeDeMinuit";

    GameObject controlsPanel;
    Image fade;

    void Start()
    {
        Time.timeScale = 1f;
        PauseMenu.LockCursor(false);

        // Le fantôme du menu est décoratif : on coupe ses commandes
        GameObject plume = GameObject.FindWithTag("Player");
        if (plume != null)
        {
            foreach (MonoBehaviour mb in plume.GetComponents<MonoBehaviour>())
                if (!(mb is PlumeAnimator)) mb.enabled = false;
        }
        Build();
        StartCoroutine(FadeIn());
    }

    void Build()
    {
        Canvas c = UIFactory.CreateCanvas("MenuCanvas", 10);
        UIFactory.EnsureEventSystem();
        Transform root = c.transform;

        // Titre
        RectTransform t = UIFactory.Rect("Titre", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(120, 250), new Vector2(1000, 160));
        UIFactory.Label(t, "Fantôme d'Encre", UIFactory.TitleFont, 104, UIFactory.Gold, TextAnchor.MiddleLeft);
        RectTransform st = UIFactory.Rect("SousTitre", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(126, 150), new Vector2(1000, 60));
        UIFactory.Label(st, "Chapitre I — La Bibliothèque de Minuit", UIFactory.MemoryFont, 40, UIFactory.Cream, TextAnchor.MiddleLeft);

        // Boutons
        Vector2 left = new Vector2(0, 0.5f), size = new Vector2(380, 74);
        UIFactory.MakeButton(root, "Commencer", left, new Vector2(320, 10),   size, () => StartCoroutine(LoadLevel()));
        UIFactory.MakeButton(root, "Commandes", left, new Vector2(320, -90),  size, () => controlsPanel.SetActive(!controlsPanel.activeSelf));
        UIFactory.MakeButton(root, "Quitter",   left, new Vector2(320, -190), size, Quit);

        // Panneau des commandes
        RectTransform cp = UIFactory.Rect("Commandes", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(200, -60), new Vector2(760, 430));
        UIFactory.Panel(cp, 0.88f);
        string controls =
            "ZQSD / flèches  —  se déplacer\n" +
            "Espace  —  sauter  (deux fois en l'air)\n" +
            "Shift  ou  clic droit  —  Phase : traverser\nles étagères cyan (jauge de 3 s)\n" +
            "Souris  —  tourner la caméra\n" +
            "Échap  —  pause\n\n" +
            "Manette : stick gauche, A, gâchette droite";
        UIFactory.Label(UIFactory.Stretch("Texte", cp), controls, UIFactory.TextFont, 32, UIFactory.Cream);
        controlsPanel = cp.gameObject;
        controlsPanel.SetActive(false);

        // Crédits
        RectTransform cr = UIFactory.Rect("Credits", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1800, 40));
        UIFactory.Label(cr, "Yasmine Boukhetala  ·  Rania Kichou  ·  Melyna Feriel Soudani  ·  Lina Atmane   —   USTHB 2026",
                        UIFactory.TextFont, 24, new Color(UIFactory.Cream.r, UIFactory.Cream.g, UIFactory.Cream.b, 0.7f));

        fade = UIFactory.Img(UIFactory.Stretch("Fondu", root), Color.black);
    }

    IEnumerator FadeIn()
    {
        for (float a = 1f; a > 0f; a -= Time.deltaTime / 1.5f) { fade.color = new Color(0, 0, 0, a); yield return null; }
        fade.color = new Color(0, 0, 0, 0);
    }

    IEnumerator LoadLevel()
    {
        AudioManager.StopMusic(1f);
        for (float a = 0f; a < 1f; a += Time.deltaTime / 1f) { fade.color = new Color(0, 0, 0, a); yield return null; }
        SceneManager.LoadScene(levelSceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
