// ============================================================================
//  Checkpoint.cs  —  Point de sauvegarde : si Plume s'évanouit, il revient ici
//  (on garde les objets ramassés : « l'échec ne coûte pas cher », GDD 3.11)
// ============================================================================
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    bool used;

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;

        other.GetComponent<PlumeHealth>().SetCheckpoint(transform.position);
        if (GameState.Instance != null) GameState.Instance.ShowMessage("Progression sauvegardée", 1.5f);
    }
}
