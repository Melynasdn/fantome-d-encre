// ============================================================================
//  HUD.cs  —  L'interface en jeu (GDD 4.9 / 5.4)
//  Haut-gauche : 3 cœurs + jauge de Phase   ·   Haut-droite : pages, clé, score, temps
//  Bas : messages   ·   Centre : souvenirs (parchemin) et textes des cinématiques
//  + fondu au noir et flash rouge quand on est touché.
// ============================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public static HUD Instance { get; private set; }

    Canvas canvas;
    CanvasGroup hudGroup;                 // tout le HUD de jeu (pour le cacher pendant les cinématiques)
    Image[] hearts = new Image[3];
    RectTransform phaseFill;
    Image phaseFillImage;
    Image[] pageIcons = new Image[3];
    Image keyIcon;
    Text scoreText, timeText, levelTitle, hintText;
    CanvasGroup levelTitleGroup, hintGroup;

    RectTransform messageBox; Text messageText; CanvasGroup messageGroup; float messageUntil;
    CanvasGroup memoryGroup; Text memoryTitle, memoryBody;
    Text centerText; CanvasGroup centerGroup;
    Image fade, flash;
    float fadeTarget, fadeSpeed = 1f, flashAlpha;
    Color flashColor = Color.red;

    PlumeHealth health;
    PlumePhase phase;
    Sprite heartFull, heartEmpty;

    void Awake()
    {
        Instance = this;
        UIFactory.EnsureEventSystem();
        Build();
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            health = p.GetComponent<PlumeHealth>();
            phase = p.GetComponent<PlumePhase>();
            if (health != null) health.HeartsChanged += OnHeartsChanged;
        }
    }

    void OnDestroy()
    {
        if (health != null) health.HeartsChanged -= OnHeartsChanged;
    }

    int lastHearts = 3;
    void OnHeartsChanged(int h)
    {
        if (h < lastHearts) Flash(new Color(0.67f, 0.16f, 0.24f), 0.45f);   // touché : flash rouge
        lastHearts = h;
    }

    // =========================================================================
    //  Construction
    // =========================================================================
    void Build()
    {
        canvas = UIFactory.CreateCanvas("HUD_Canvas", 10);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;

        RectTransform hudRoot = UIFactory.Stretch("HUD", root);
        hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();

        // ---- Cœurs (haut-gauche) ----
        heartFull = UIFactory.LoadSprite("UI/UI_Coeur");
        heartEmpty = UIFactory.LoadSprite("UI/UI_CoeurVide");
        for (int i = 0; i < 3; i++)
        {
            RectTransform h = UIFactory.Rect("Coeur_" + i, hudRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40 + i * 64, -36), new Vector2(56, 56));
            hearts[i] = UIFactory.Img(h, Color.white, heartFull);
        }

        // ---- Jauge de Phase ----
        RectTransform gauge = UIFactory.Rect("JaugePhase", hudRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -104), new Vector2(250, 20));
        UIFactory.Panel(gauge, 0.7f);
        phaseFill = UIFactory.Rect("Remplissage", gauge, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3, 0), new Vector2(244, 14));
        phaseFillImage = UIFactory.Img(phaseFill, UIFactory.Cyan);
        RectTransform gl = UIFactory.Rect("Label", hudRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -104), new Vector2(200, 26));
        UIFactory.Label(gl, "PHASE", UIFactory.TitleFont, 18, UIFactory.Cyan, TextAnchor.MiddleLeft);

        // ---- Pages et clé (haut-droite) ----
        Sprite page = UIFactory.LoadSprite("UI/UI_Page");
        for (int i = 0; i < 3; i++)
        {
            RectTransform pr = UIFactory.Rect("Page_" + i, hudRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-230 + i * 56, -30), new Vector2(48, 48));
            pageIcons[i] = UIFactory.Img(pr, Color.white, page);
        }
        RectTransform kr = UIFactory.Rect("Cle", hudRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(56, 56));
        keyIcon = UIFactory.Img(kr, Color.white, UIFactory.LoadSprite("UI/UI_Cle"));

        RectTransform sr = UIFactory.Rect("Score", hudRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -92), new Vector2(400, 34));
        scoreText = UIFactory.Label(sr, "0", UIFactory.TextFont, 28, UIFactory.Gold, TextAnchor.MiddleRight);
        RectTransform tr = UIFactory.Rect("Temps", hudRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -126), new Vector2(400, 30));
        timeText = UIFactory.Label(tr, "0:00", UIFactory.TextFont, 24, UIFactory.Cream, TextAnchor.MiddleRight);

        // ---- Nom du niveau (haut-centre) ----
        RectTransform lt = UIFactory.Rect("NomNiveau", hudRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1000, 60));
        levelTitle = UIFactory.Label(lt, "La Bibliothèque de Minuit", UIFactory.TitleFont, 40, UIFactory.Gold);
        levelTitleGroup = lt.gameObject.AddComponent<CanvasGroup>();
        levelTitleGroup.alpha = 0f;

        // ---- Aide (bas-centre, au-dessus des messages) ----
        RectTransform hr = UIFactory.Rect("Aide", hudRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1400, 40));
        hintText = UIFactory.Label(hr, "", UIFactory.TextFont, 26, UIFactory.Cream);
        hintGroup = hr.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;

        // ---- Messages (bas) ----
        messageBox = UIFactory.Rect("Message", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1100, 80));
        UIFactory.Panel(messageBox, 0.75f);
        messageText = UIFactory.Label(UIFactory.Stretch("Texte", messageBox), "", UIFactory.TextFont, 30, UIFactory.Cream);
        messageGroup = messageBox.gameObject.AddComponent<CanvasGroup>();
        messageGroup.alpha = 0f;

        // ---- Souvenir (parchemin) ----
        RectTransform mem = UIFactory.Rect("Souvenir", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(1000, 330));
        UIFactory.Img(mem, Color.white, UIFactory.LoadSprite("UI/T_Parchemin")).preserveAspect = false;
        memoryGroup = mem.gameObject.AddComponent<CanvasGroup>();
        memoryGroup.alpha = 0f;
        RectTransform mt = UIFactory.Rect("Titre", mem, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 50));
        memoryTitle = UIFactory.Label(mt, "", UIFactory.TitleFont, 30, UIFactory.Bordeaux, TextAnchor.MiddleCenter, false);
        RectTransform mb = UIFactory.Rect("Texte", mem, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(820, 190));
        memoryBody = UIFactory.Label(mb, "", UIFactory.MemoryFont, 38, new Color(0.16f, 0.1f, 0.08f), TextAnchor.MiddleCenter, false);

        // ---- Fondu, flash, texte central (cinématiques) ----
        flash = UIFactory.Img(UIFactory.Stretch("Flash", root), new Color(1, 0, 0, 0));
        fade = UIFactory.Img(UIFactory.Stretch("Fondu", root), new Color(0, 0, 0, 0));
        RectTransform ct = UIFactory.Rect("TexteCentral", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 400));
        centerText = UIFactory.Label(ct, "", UIFactory.MemoryFont, 52, UIFactory.Cream);
        centerGroup = ct.gameObject.AddComponent<CanvasGroup>();
    }

    // =========================================================================
    //  Mise à jour à chaque image
    // =========================================================================
    void Update()
    {
        // Cœurs
        if (health != null)
            for (int i = 0; i < 3; i++)
            {
                bool full = i < health.Hearts;
                hearts[i].sprite = full ? heartFull : heartEmpty;
                float pulse = full && health.Hearts == 1 ? 1f + 0.1f * Mathf.Sin(Time.time * 8f) : 1f;   // dernier cœur : il bat
                hearts[i].rectTransform.localScale = Vector3.one * pulse;
            }

        // Jauge de Phase (blanche pendant le Phase — GDD 5.5)
        if (phase != null)
        {
            phaseFill.sizeDelta = new Vector2(244f * Mathf.Clamp01(phase.Gauge01), 14f);
            phaseFillImage.color = phase.IsPhasing ? Color.white : UIFactory.Cyan;
        }

        // Pages, clé, score, temps
        GameState g = GameState.Instance;
        if (g != null)
        {
            for (int i = 0; i < 3; i++)
                pageIcons[i].color = i < g.Pages ? Color.white : new Color(1, 1, 1, 0.22f);   // éteintes tant qu'on ne les a pas
            keyIcon.color = g.HasKey ? Color.white : new Color(1, 1, 1, 0.22f);
            scoreText.text = g.Score.ToString();
            int s = (int)g.ElapsedTime;
            timeText.text = (s / 60) + ":" + (s % 60).ToString("00");
        }

        // Message (disparaît en fondu)
        float target = Time.time < messageUntil ? 1f : 0f;
        messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, target, Time.unscaledDeltaTime * 4f);

        // Fondu au noir et flash
        Color c = fade.color;
        c.a = Mathf.MoveTowards(c.a, fadeTarget, Time.unscaledDeltaTime * fadeSpeed);
        fade.color = c;
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.5f);
        flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
    }

    // =========================================================================
    //  API utilisée par les autres scripts
    // =========================================================================
    public static void Show(string text, float duration)
    {
        if (Instance == null) return;
        Instance.messageText.text = text;
        Instance.messageUntil = Time.time + duration;
    }

    public void Flash(Color color, float alpha) { flashColor = color; flashAlpha = alpha; }

    public void FadeTo(float alpha, float duration)
    {
        fadeTarget = alpha;
        fadeSpeed = duration <= 0f ? 1000f : 1f / duration;
        if (duration <= 0f) { Color c = fade.color; c.a = alpha; fade.color = c; }
    }

    public void SetHudVisible(bool visible) => StartCoroutine(FadeGroup(hudGroup, visible ? 1f : 0f, 0.6f));

    public void ShowLevelTitle() => StartCoroutine(LevelTitleRoutine());
    IEnumerator LevelTitleRoutine()
    {
        yield return FadeGroup(levelTitleGroup, 1f, 1f);
        yield return new WaitForSeconds(4f);
        yield return FadeGroup(levelTitleGroup, 0f, 1.5f);
    }

    public void ShowHint(string text, float duration) => StartCoroutine(HintRoutine(text, duration));
    IEnumerator HintRoutine(string text, float duration)
    {
        hintText.text = text;
        yield return FadeGroup(hintGroup, 1f, 0.5f);
        yield return new WaitForSeconds(duration);
        yield return FadeGroup(hintGroup, 0f, 1f);
    }

    // Souvenir d'Élias : le parchemin apparaît et le texte s'écrit lettre par lettre
    Coroutine memoryRoutine;
    public void ShowMemory(int index, string text)
    {
        if (memoryRoutine != null) StopCoroutine(memoryRoutine);
        memoryRoutine = StartCoroutine(MemoryRoutine(index, text));
    }
    IEnumerator MemoryRoutine(int index, string text)
    {
        memoryTitle.text = "— Souvenir " + index + " / 3 —";
        memoryBody.text = "";
        yield return FadeGroup(memoryGroup, 1f, 0.4f);
        yield return Typewrite(memoryBody, "« " + text + " »", 0.04f);
        yield return new WaitForSeconds(4.5f);
        yield return FadeGroup(memoryGroup, 0f, 1f);
    }

    // Texte des cinématiques (centre de l'écran)
    public IEnumerator TypeCenter(string text, float charDelay = 0.05f, int fontSize = 52)
    {
        centerText.fontSize = fontSize;
        centerGroup.alpha = 1f;
        yield return Typewrite(centerText, text, charDelay);
    }
    public void SetCenterText(string text, int fontSize = 52)
    {
        centerText.fontSize = fontSize;
        centerText.text = text;
        centerGroup.alpha = 1f;
    }
    public void HideCenterImmediate() { centerText.text = ""; centerGroup.alpha = 1f; }
    public IEnumerator HideCenter(float duration = 0.8f)
    {
        yield return FadeGroup(centerGroup, 0f, duration);
        centerText.text = "";
        centerGroup.alpha = 1f;
    }

    // La machine à écrire : une lettre après l'autre, avec le grattement de la plume
    public static IEnumerator Typewrite(Text target, string text, float charDelay)
    {
        target.text = "";
        for (int i = 0; i < text.Length; i++)
        {
            target.text += text[i];
            if (i % 2 == 0 && text[i] != ' ') AudioManager.Play(Sfx.Ecriture, 0.6f, 0.2f);
            yield return new WaitForSecondsRealtime(text[i] == '.' || text[i] == ',' || text[i] == '…' ? charDelay * 6f : charDelay);
        }
    }

    public static IEnumerator FadeGroup(CanvasGroup g, float target, float duration)
    {
        while (!Mathf.Approximately(g.alpha, target))
        {
            g.alpha = Mathf.MoveTowards(g.alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
            yield return null;
        }
    }
}
