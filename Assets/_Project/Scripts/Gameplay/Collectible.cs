// ============================================================================
//  Collectible.cs  —  Un objet à ramasser : page, clé, goutte d'énergie, cœur, livre bonus
//  Il flotte et tourne pour attirer l'œil (GDD 5.5), puis disparaît quand Plume le touche.
// ============================================================================
using UnityEngine;

public enum CollectibleType { Page, Key, Energy, Heart, BonusBook }

[RequireComponent(typeof(Collider))]
public class Collectible : MonoBehaviour
{
    [SerializeField] CollectibleType type = CollectibleType.BonusBook;
    [SerializeField, TextArea] string memoryText;   // pour les pages : le souvenir d'Élias
    [SerializeField] int points = 100;              // pour les livres bonus
    [SerializeField] float energyAmount = 1.5f;     // pour les gouttes d'énergie (secondes de Phase)

    [Header("Animation")]
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 2f;
    [SerializeField] float spinSpeed = 60f;         // degrés par seconde

    public CollectibleType Type => type;

    Vector3 startPosition;
    float timeOffset;   // pour que tous les objets ne flottent pas en même temps

    void Start()
    {
        startPosition = transform.position;
        timeOffset = Random.value * 10f;
        GetComponent<Collider>().isTrigger = true;   // on passe « dedans », on ne s'y cogne pas

        // ★ Une petite aura qui attire l'œil (dorée pour les objets importants)
        Color aura = type == CollectibleType.Energy ? UIFactory.Cyan
                   : type == CollectibleType.Heart ? UIFactory.HeartRed : UIFactory.Gold;
        float rate = type == CollectibleType.Page || type == CollectibleType.Key ? 14f : 6f;
        GameObject holder = new GameObject("VFX_" + name);
        holder.transform.position = transform.position;
        VFX.Aura(holder.transform, Vector3.zero, aura, rate, Vector3.one * 0.6f, 0.06f, 0.4f);
        auraHolder = holder;
    }

    GameObject auraHolder;

    void Update()
    {
        float y = Mathf.Sin((Time.time + timeOffset) * bobSpeed) * bobHeight;
        transform.position = startPosition + Vector3.up * y;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;   // seul Plume ramasse
        GameState game = GameState.Instance;

        switch (type)
        {
            case CollectibleType.Page:
                game.AddPage(memoryText);
                break;
            case CollectibleType.Key:
                game.AddKey();
                AudioManager.Play(Sfx.Cle);
                break;
            case CollectibleType.Energy:
                other.GetComponent<PlumePhase>().AddEnergy(energyAmount);
                game.ShowMessage("Goutte d'encre magique : +" + energyAmount + " s de Phase", 1.5f);
                AudioManager.Play(Sfx.Ramasser);
                break;
            case CollectibleType.Heart:
                PlumeHealth health = other.GetComponent<PlumeHealth>();
                if (health.Hearts >= health.MaxHearts) return;   // déjà plein : on le laisse
                health.Heal(1);
                AudioManager.Play(Sfx.Ramasser);
                break;
            case CollectibleType.BonusBook:
                game.AddBonusBook(points);
                AudioManager.Play(Sfx.Ramasser);
                break;
        }
        VFX.Burst(transform.position, type == CollectibleType.Energy ? UIFactory.Cyan : UIFactory.Gold, 35);   // ★ gerbe d'étincelles
        if (auraHolder != null) Destroy(auraHolder);
        Destroy(gameObject);
    }
}
