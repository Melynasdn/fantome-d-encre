// ============================================================================
//  UIFactory.cs  —  Petite « usine » à interface : toutes les fenêtres du jeu
//  (HUD, menus, pause, fin) sont construites PAR LE CODE avec le même style :
//  palette de la DA, polices Cinzel Decorative / Cormorant Garamond / IM Fell English.
// ============================================================================
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UIFactory
{
    // ---------- Palette (direction artistique) ----------
    public static readonly Color Gold     = new Color32(0xE6, 0xAD, 0x62, 0xFF);
    public static readonly Color Cream    = new Color32(0xD9, 0xD0, 0xC0, 0xFF);
    public static readonly Color Night    = new Color32(0x17, 0x15, 0x1B, 0xFF);
    public static readonly Color Ink      = new Color32(0x08, 0x0D, 0x19, 0xFF);
    public static readonly Color Cyan     = new Color32(0x27, 0xC9, 0xDC, 0xFF);
    public static readonly Color Bordeaux = new Color32(0x71, 0x3E, 0x32, 0xFF);
    public static readonly Color HeartRed = new Color32(0xAA, 0x28, 0x3C, 0xFF);

    static Font titleFont, textFont, memoryFont;
    public static Font TitleFont  => titleFont  != null ? titleFont  : (titleFont  = LoadFont("Fonts/Titre"));
    public static Font TextFont   => textFont   != null ? textFont   : (textFont   = LoadFont("Fonts/Texte"));
    public static Font MemoryFont => memoryFont != null ? memoryFont : (memoryFont = LoadFont("Fonts/Souvenir"));

    static Font LoadFont(string path)
    {
        Font f = Resources.Load<Font>(path);
        return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    public static Sprite LoadSprite(string path) => Resources.Load<Sprite>(path);

    // ---------- Canvas et EventSystem ----------
    public static Canvas CreateCanvas(string name, int order)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;   // même rendu sur tous les écrans
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();   // les boutons marchent avec le nouvel Input System
    }

    // ---------- Briques de base ----------
    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Color color, Sprite sprite = null)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        if (sprite != null) img.preserveAspect = true;
        return img;
    }

    public static Text Label(RectTransform rt, string content, Font font, int size, Color color,
                             TextAnchor align = TextAnchor.MiddleCenter, bool shadow = true)
    {
        Text t = rt.gameObject.AddComponent<Text>();
        t.text = content;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (shadow)   // contour sombre : lisible sur n'importe quel fond (GDD 5.4)
        {
            Outline o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(2f, -2f);
        }
        return t;
    }

    public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
    {
        RectTransform rt = Rect("Bouton_" + label, parent, anchor, new Vector2(0.5f, 0.5f), pos, size);
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.04f, 0.07f, 0.75f);
        Outline frame = rt.gameObject.AddComponent<Outline>();
        frame.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.8f);
        frame.effectDistance = new Vector2(2f, 2f);

        Button b = rt.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.6f, 1.3f, 0.9f, 1f);   // s'illumine au survol
        cb.pressedColor = new Color(0.7f, 0.6f, 0.5f, 1f);
        cb.selectedColor = new Color(1.4f, 1.2f, 0.9f, 1f);
        cb.fadeDuration = 0.12f;
        b.colors = cb;
        b.onClick.AddListener(() => AudioManager.Play(Sfx.Clic));
        b.onClick.AddListener(onClick);

        Label(Stretch("Texte", rt), label, TitleFont, 30, Cream);
        return b;
    }

    // Un panneau sombre avec un cadre doré
    public static Image Panel(RectTransform rt, float alpha = 0.82f)
    {
        Image img = Img(rt, new Color(0.04f, 0.035f, 0.06f, alpha));
        Outline o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f);
        o.effectDistance = new Vector2(2f, 2f);
        return img;
    }
}
