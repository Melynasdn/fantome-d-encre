// ============================================================================
//  StylizedKit.cs  —  OUTIL D'ÉDITEUR : utilise les modèles du pack « Stylized Library »
//  (bibliothèques, fauteuils, tables, globe, horloge, cheminée, livres…) à la place
//  des formes simples. Chaque modèle est MESURÉ puis mis à la bonne taille automatiquement.
//  Les collisions du gameplay ne changent pas : les modèles sont purement décoratifs.
// ============================================================================
using UnityEngine;
using UnityEditor;

public static class StylizedKit
{
    const string Root = "Assets/Stylized_Library/Prefabs/URP/";

    // Sens des modèles : si une bibliothèque montre son DOS, mettre 180 ici
    public const float BookcaseYaw = 0f;
    public const float ArmchairYaw = 0f;

    public static bool Available => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "P_Bookcase_01.prefab") != null;

    // ---------------------------------------------------------------------
    //  Poser un modèle : mesure ses dimensions, le met à la taille voulue,
    //  le pose au sol (floorPos = centre du dessous).
    //  size : 0 sur un axe = proportionnel. uniform = garder les proportions.
    // ---------------------------------------------------------------------
    public static GameObject Place(string name, Transform parent, Vector3 floorPos, float yaw, Vector3 size, bool uniform = true)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + name + ".prefab");
        if (prefab == null) return null;
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // décor seulement

        Bounds b = WorldBounds(g);
        Vector3 s = b.size;
        Vector3 k = Vector3.one;
        if (uniform)
        {
            float f = size.y > 0f ? size.y / s.y : size.x > 0f ? size.x / s.x : size.z / s.z;
            k = Vector3.one * f;
        }
        else
        {
            float fy = size.y > 0f ? size.y / s.y : 1f;
            k = new Vector3(size.x > 0f ? size.x / s.x : fy, fy, size.z > 0f ? size.z / s.z : fy);
        }
        g.transform.localScale = Vector3.Scale(g.transform.localScale, k);
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        b = WorldBounds(g);   // on recentre : le dessous du modèle au point demandé
        g.transform.position += floorPos - new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (Transform t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        return g;
    }

    static Bounds WorldBounds(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---------------------------------------------------------------------
    //  Une rangée de VRAIES bibliothèques le long d'un mur (empilées si le mur est haut)
    // ---------------------------------------------------------------------
    public static void ShelfRun(Transform parent, Transform colliderParent, Vector3 a, Vector3 b, Vector3 inward,
                                float baseY, float height, float depth = 0.55f)
    {
        Vector3 dir = b - a; dir.y = 0f;
        float len = dir.magnitude;
        if (len < 1.2f || height < 1.2f) return;
        dir.Normalize();
        int rows = Mathf.Max(1, Mathf.RoundToInt(height / 2.4f));
        float unitH = height / rows;
        int count = Mathf.Max(1, Mathf.RoundToInt(len / (unitH * 0.75f)));   // largeur ≈ 3/4 de la hauteur
        float unitW = len / count;
        float yaw = Quaternion.LookRotation(inward).eulerAngles.y + BookcaseYaw;

        for (int r = 0; r < rows; r++)
            for (int i = 0; i < count; i++)
            {
                string model = (i + r) % 3 == 1 ? "P_Bookcase_02" : "P_Bookcase_01";
                Vector3 floor = a + dir * (unitW * (i + 0.5f)) + inward * (depth / 2f) + Vector3.up * (baseY + r * unitH);
                // largeur exacte (pour remplir le mur), hauteur exacte, profondeur fixe
                Place(model, parent, floor, yaw, new Vector3(unitW * 0.98f, unitH, depth), false);
            }

        GameObject col = new GameObject("Collision_Etageres");
        col.transform.SetParent(colliderParent, false);
        col.transform.position = (a + b) / 2 + Vector3.up * (baseY + height / 2) + inward * depth / 2;
        col.transform.rotation = Quaternion.LookRotation(inward);
        col.AddComponent<BoxCollider>().size = new Vector3(len, height, depth);
        col.isStatic = true;
    }

    // Remarque : avec rotation, la « largeur » mesurée est celle du monde ; on construit donc
    // à rotation 0 puis on tourne. Pour une bibliothèque face à ±X, on échange largeur et profondeur.
    public static Vector3 SizeFacing(Vector3 inward, float width, float height, float depth)
        => Mathf.Abs(inward.x) > 0.5f ? new Vector3(depth, height, width) : new Vector3(width, height, depth);

    // ---------------------------------------------------------------------
    //  Les accessoires, salle par salle
    // ---------------------------------------------------------------------
    public static void DressAll(Transform decor, Transform greybox)
    {
        Transform d = new GameObject("Modeles_StylizedLibrary").transform;
        d.SetParent(decor, false);

        // ---- Hall ----
        Place("P_Globe", d, new Vector3(4.6f, 0f, 12.2f), 200f, new Vector3(0, 1.5f, 0));
        Place("P_Telescope", d, new Vector3(5.5f, 4f, 21.6f), 160f, new Vector3(0, 1.5f, 0));
        Place("P_Clock", d, new Vector3(-5.6f, 4f, 23.1f), 180f, new Vector3(0, 2.2f, 0));
        Place("P_Armchair", d, new Vector3(-7f, 4f, 21.2f), 150f + ArmchairYaw, new Vector3(0, 1.1f, 0));
        Place("P_Pouf", d, new Vector3(-6f, 4f, 20.6f), 0f, new Vector3(0, 0.45f, 0));
        Place("P_Stack", d, new Vector3(7.5f, 3f, 15.5f), 30f, new Vector3(0, 0.45f, 0));
        Place("P_Stack", d, new Vector3(-8.6f, 0f, 2.2f), 10f, new Vector3(0, 0.6f, 0));
        Place("P_Stack", d, new Vector3(8.6f, 0f, 18.6f), 70f, new Vector3(0, 0.6f, 0));
        Place("P_Pot_02", d, new Vector3(-2.6f, 4f, 22.8f), 0f, new Vector3(0, 0.7f, 0));
        Place("P_Pot_04", d, new Vector3(2.6f, 4f, 22.8f), 0f, new Vector3(0, 0.7f, 0));
        Place("P_Carpet", d, new Vector3(-6.5f, 4.01f, 21.5f), 0f, new Vector3(2.8f, 0.02f, 2f), false);

        // ---- Chambre secrète (la lettre de « V. ») ----
        Place("P_Armchair", d, new Vector3(27f, 0f, 4.5f), 120f + ArmchairYaw, new Vector3(0, 1.1f, 0));
        Place("P_Gramophone", d, new Vector3(26f, 0f, 10.6f), 150f, new Vector3(0, 1f, 0));
        Place("P_Carpet", d, new Vector3(28f, 0.01f, 6f), 0f, new Vector3(4f, 0.02f, 3f), false);
        Place("P_Scroll_02", d, new Vector3(29.6f, 0.8f, 4.1f), 20f, new Vector3(0, 0.08f, 0));

        // ---- Archives : piles, parchemins et pots sur les îlots ----
        Place("P_Stack", d, new Vector3(26.4f, 0.6f, 21f), 0f, new Vector3(0, 0.4f, 0));
        Place("P_Scroll_04", d, new Vector3(22.2f, 0.6f, 27.9f), 40f, new Vector3(0, 0.12f, 0));
        Place("P_Pot_01", d, new Vector3(20.1f, 0.6f, 33.6f), 0f, new Vector3(0, 0.45f, 0));
        Place("P_Stack", d, new Vector3(29.6f, 0.6f, 31f), 60f, new Vector3(0, 0.4f, 0));
        Place("P_Book_03", d, new Vector3(19.5f, 3f, 38.4f), 15f, new Vector3(0, 0.08f, 0));
        Place("P_Pot_03", d, new Vector3(43.3f, 0.6f, 35f), 0f, new Vector3(0, 0.5f, 0));

        // ---- Salle de lecture : cheminée, gramophone, fauteuils ----
        Place("P_Fireplace", d, new Vector3(57f, 0f, 48.6f), 0f, new Vector3(0, 2.2f, 0));
        FireLight(d, new Vector3(57f, 0.6f, 49.3f));
        Place("P_Armchair", d, new Vector3(55.5f, 0f, 50.8f), 160f + ArmchairYaw, new Vector3(0, 1.1f, 0));
        Place("P_Armchair", d, new Vector3(58.5f, 0f, 50.8f), 200f + ArmchairYaw, new Vector3(0, 1.1f, 0));
        Place("P_Gramophone", d, new Vector3(82.8f, 0f, 70.8f), 225f, new Vector3(0, 1f, 0));
        foreach (Vector3 t in new[] { new Vector3(58, 0.8f, 55), new Vector3(70, 0.8f, 55), new Vector3(76, 0.8f, 60),
                                      new Vector3(58, 0.8f, 62), new Vector3(66, 0.8f, 63), new Vector3(74, 0.8f, 67) })
        {
            Place("P_Book_0" + (1 + Mathf.Abs((int)t.x) % 8), d, t + new Vector3(-0.8f, 0f, 0.2f), t.x * 7f, new Vector3(0, 0.07f, 0));
            Place("P_Stack", d, t + new Vector3(1.1f, 0f, -0.3f), t.z * 11f, new Vector3(0, 0.35f, 0));
        }

        // ---- Le pupitre : fauteuil de l'écrivain, livres, parchemins ----
        Place("P_Armchair", d, new Vector3(60f, 0f, 142.6f), 180f + ArmchairYaw, new Vector3(0, 1.2f, 0));
        Place("P_Stack", d, new Vector3(59f, 1.2f, 140.8f), 0f, new Vector3(0, 0.35f, 0));
        Place("P_Scroll_06", d, new Vector3(61f, 1.2f, 141.2f), 70f, new Vector3(0, 0.08f, 0));
        Place("P_Carpet", d, new Vector3(60f, 0.01f, 139f), 0f, new Vector3(5f, 0.02f, 4f), false);
        Place("P_Clock", d, new Vector3(67.2f, 0f, 145f), 180f, new Vector3(0, 2.2f, 0));
    }

    // Une vraie table du pack, à la place d'un bloc de table (le bloc garde sa collision)
    public static void ReplaceTable(Transform block, Transform parent)
    {
        Vector3 s = block.lossyScale, p = block.position;
        bool alongZ = s.z > s.x;
        Vector3 floor = new Vector3(p.x, p.y - s.y / 2f, p.z);
        GameObject t = Place("P_Table", parent, floor, alongZ ? 90f : 0f,
                             alongZ ? new Vector3(s.z, s.y, s.x) : new Vector3(s.x, s.y, s.z), false);
        if (t != null) block.GetComponent<MeshRenderer>().enabled = false;
    }

    static void FireLight(Transform parent, Vector3 pos)
    {
        GameObject lo = new GameObject("Feu_Lumiere");
        lo.transform.SetParent(parent, false);
        lo.transform.position = pos;
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.55f, 0.2f);
        l.range = 9f;
        l.intensity = 3.5f;
        l.shadows = LightShadows.Soft;
        CandleFlicker f = lo.AddComponent<CandleFlicker>();
        f.candleLight = l;
    }
}
