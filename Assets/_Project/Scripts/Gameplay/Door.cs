// ============================================================================
//  Door.cs  —  Une porte verrouillée : s'ouvre si Plume a la clé (et assez de pages)
//  L'objet a 2 colliders : un SOLIDE (la porte) et un TRIGGER plus large (la zone devant).
// ============================================================================
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] bool requiresKey = true;
    [SerializeField] int requiredPages = 0;
    [SerializeField] float openHeight = 3.6f;     // de combien elle monte en s'ouvrant
    [SerializeField] float openSpeed = 2f;        // mètres par seconde
    [SerializeField] string lockedMessage = "La porte est fermée à clé… La clé doit être quelque part dans les archives.";

    Vector3 closedPosition, openPosition;
    bool isOpen;

    void Start()
    {
        closedPosition = transform.position;
        openPosition = closedPosition + Vector3.up * openHeight;
    }

    void Update()
    {
        if (isOpen)   // glisse doucement vers le haut, comme une herse
            transform.position = Vector3.MoveTowards(transform.position, openPosition, openSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isOpen || !other.CompareTag("Player")) return;

        GameState game = GameState.Instance;
        bool keyOk = !requiresKey || game.HasKey;
        bool pagesOk = game.Pages >= requiredPages;

        if (keyOk && pagesOk)
        {
            isOpen = true;
            game.ShowMessage("La porte s'ouvre…", 2f);
            AudioManager.Play(Sfx.Porte);
        }
        else
        {
            game.ShowMessage(lockedMessage, 3f);
        }
    }
}
