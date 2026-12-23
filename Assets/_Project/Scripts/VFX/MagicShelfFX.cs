// ============================================================================
//  MagicShelfFX.cs  —  étincelles cyan sur les étagères traversables
// ============================================================================
using UnityEngine;

// Étincelles cyan sur une étagère traversable (GDD : « cyan + étincelles = on peut passer »)
public class MagicShelfFX : MonoBehaviour
{
    void Start()
    {
        Vector3 s = transform.lossyScale;
        GameObject holder = new GameObject("VFX_EtagereMagique");
        holder.transform.position = transform.position;
        float rate = Mathf.Clamp(s.x * s.y * s.z * 2.5f, 6f, 40f);
        VFX.Aura(holder.transform, Vector3.zero, UIFactory.Cyan, rate, s + Vector3.one * 0.3f, 0.07f, 0.35f);
    }
}
