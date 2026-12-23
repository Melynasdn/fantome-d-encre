using UnityEngine;
using UnityEngine.InputSystem;

// Cache et bloque le curseur pendant le jeu (Échap pour le libérer)
public class CursorLocker : MonoBehaviour
{
    void Start() => Lock(true);   // au lancement : curseur bloqué

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            Lock(false);                      // Échap : je libère la souris
        else if (Mouse.current.leftButton.wasPressedThisFrame)
            Lock(true);                       // clic dans le jeu : je la rebloque
    }

    void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}