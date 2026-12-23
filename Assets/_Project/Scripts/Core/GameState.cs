// ============================================================================
//  GameState.cs  —  La « mémoire » de la partie : pages, clé, livres bonus, score, temps
//  Un seul exemplaire dans la scène (sur l'objet Systemes).
//  Les autres scripts y accèdent avec GameState.Instance
// ============================================================================
using System;
using UnityEngine;

public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }   // le « numéro de téléphone » unique

    [SerializeField] int totalPages = 3;

    // ---------- Ce que la partie retient (lecture seule pour les autres) ----------
    public int Pages { get; private set; }
    public int TotalPages => totalPages;
    public bool HasKey { get; private set; }
    public int BonusBooks { get; private set; }
    public int TotalBonusBooks { get; private set; }
    public int Score { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool TimerRunning { get; set; } = true;

    // ---------- Les « annonces » : les scripts intéressés s'abonnent ----------
    public event Action<int, string> PageCollected;   // (numéro de la page, souvenir)
    public event Action KeyCollected;
    public event Action<int> ScoreChanged;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Compter les livres bonus du niveau (pour l'écran de fin : « 1 / 2 »)
        foreach (Collectible c in FindObjectsByType<Collectible>(FindObjectsSortMode.None))
            if (c.Type == CollectibleType.BonusBook) TotalBonusBooks++;
    }

    void Update()
    {
        if (TimerRunning) ElapsedTime += Time.deltaTime;
    }

    public void AddPage(string memory)
    {
        Pages++;
        PageCollected?.Invoke(Pages, memory);   // ?. = « s'il y a des abonnés, préviens-les »
    }

    public void AddKey()
    {
        HasKey = true;
        KeyCollected?.Invoke();
        ShowMessage("Tu as trouvé la clé du bureau.", 3f);
    }

    public void AddBonusBook(int points)
    {
        BonusBooks++;
        AddScore(points);
        ShowMessage("Livre bonus  +" + points, 1.5f);
    }

    public void AddScore(int points)
    {
        Score += points;
        ScoreChanged?.Invoke(Score);
    }

    // Les messages passent maintenant par le vrai HUD
    public void ShowMessage(string text, float duration) => HUD.Show(text, duration);
}
