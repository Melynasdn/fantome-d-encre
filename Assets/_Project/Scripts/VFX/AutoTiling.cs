// ============================================================================
//  AutoTiling.cs  —  Répète une texture selon la TAILLE réelle d'un bloc
//  Un cube de 20 m et un cube de 2 m ont les mêmes UV (0 → 1) : sans ça, la texture
//  serait étirée. Ici on calcule la répétition à partir de l'échelle de l'objet.
//  [ExecuteAlways] : fonctionne aussi dans l'éditeur, hors Play.
// ============================================================================
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class AutoTiling : MonoBehaviour
{
    public enum Mode { Floor, Wall }

    public Mode mode = Mode.Wall;
    public Vector2 tileSize = new Vector2(4f, 4f);   // une répétition de texture = tant de mètres

    static MaterialPropertyBlock block;

    void OnEnable() => Apply();
    void OnValidate() => Apply();

    public void Apply()
    {
        Renderer r = GetComponent<Renderer>();
        if (r == null) return;
        Vector3 s = transform.lossyScale;
        Vector2 tiling = mode == Mode.Floor
            ? new Vector2(s.x / tileSize.x, s.z / tileSize.y)
            : new Vector2(Mathf.Max(s.x, s.z) / tileSize.x, s.y / tileSize.y);

        if (block == null) block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetVector("_BaseMap_ST", new Vector4(tiling.x, tiling.y, 0f, 0f));
        r.SetPropertyBlock(block);
    }
}
