// ============================================================================
//  StoryTrigger.cs  —  Une zone invisible qui déclenche un moment de l'histoire
//  (l'ombre au vitrail, l'horloge, les pas, l'étagère qui tombe, la révélation…)
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StoryTrigger : MonoBehaviour
{
    [SerializeField] StoryEventType eventType;
    [SerializeField, TextArea] string text;      // pour les aides (Hint)
    [SerializeField] Transform target;           // pour l'étagère qui tombe
    [SerializeField] bool once = true;

    bool used;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        Renderer r = GetComponent<Renderer>();
        if (r != null) r.enabled = false;        // le post-it de la greybox devient invisible
    }

    void OnTriggerEnter(Collider other)
    {
        if (used && once) return;
        if (!other.CompareTag("Player") || StoryManager.Instance == null) return;
        if (StoryManager.Instance.HandleEvent(eventType, text, target)) used = true;
    }
}
