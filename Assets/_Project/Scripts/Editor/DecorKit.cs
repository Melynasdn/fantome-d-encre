// ============================================================================
//  DecorKit.cs  —  OUTIL D'ÉDITEUR : la « boîte à outils » de l'habillage
//  Matériaux de la direction artistique, étagères de livres, bougies, vitraux,
//  bannières, post-processing… utilisée par FinalBuilder (niveau) et MenuSceneBuilder (menu).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;

public static class DecorKit
{
    public const string TexFolder = "Assets/_Project/Art/Textures";
    public const string MatFolder = "Assets/_Project/Art/Materials/Decor";
    public const string MeshFolder = "Assets/_Project/Art/Models/Decor";
    public const string ProfilePath = "Assets/_Project/Art/PP_BibliothequeMinuit.asset";

    // ---------- Les matériaux (créés une fois, réutilisés) ----------
    public static Material Marbre, Pierre, Bois, Livres, EtagerePleine, PileLivres, Tapis, Plafond,
                           Vitrail, NuitVitrail, Banniere, Faisceau, Encre, EtagereMagique, Bougie, Flamme,
                           Laiton, Parchemin, Or, LivreBonus, Energie, CoeurRouge, Rune, Ombre, OmbreLanterne,
                           PierreClaire, Velours, BoisClair, Globe;

    public static void PrepareAll()
    {
        ConfigureImports();
        EnsureFolder(MatFolder);
        EnsureFolder(MeshFolder);

        Marbre        = Lit("M_Marbre",        "T_Marbre",     Color.white, 0.75f);
        Pierre        = Lit("M_Pierre",        "T_Pierre",     new Color(0.85f, 0.83f, 0.95f), 0.12f);
        Bois          = Lit("M_BoisSombre",    "T_Bois",       Color.white, 0.35f);
        Livres        = Lit("M_Livres",        "T_Livres",     Color.white, 0.25f);
        EtagerePleine = Lit("M_EtagerePleine", "T_Livres",     new Color(0.9f, 0.88f, 0.85f), 0.25f);
        PileLivres    = Lit("M_PileLivres",    "T_PileLivres", Color.white, 0.25f);
        Tapis         = Lit("M_Tapis",         "T_Tapis",      Color.white, 0.05f);
        Plafond       = Lit("M_Plafond",       "T_Bois",       new Color(0.35f, 0.3f, 0.3f), 0.2f);
        Encre         = Lit("M_EncreLuisante", null, new Color32(0x08, 0x0D, 0x19, 255), 0.96f, new Color(0.03f, 0.06f, 0.18f));
        ConfigureInk(Encre);
        Bougie        = Lit("M_Bougie",        null, new Color32(0xF2, 0xE8, 0xD0, 255), 0.3f, new Color(0.25f, 0.18f, 0.1f));
        Flamme        = Lit("M_Flamme",        null, new Color(1f, 0.7f, 0.3f), 0.5f, new Color(4f, 2.4f, 0.9f));
        Laiton        = Lit("M_Laiton",        null, new Color32(0x8A, 0x6A, 0x3A, 255), 0.65f, Color.black, 0.85f);
        Parchemin     = Lit("M_ParcheminObjet",null, new Color32(0xF0, 0xE4, 0xC8, 255), 0.2f, new Color(0.6f, 0.5f, 0.3f));
        Or            = Lit("M_Or",            null, new Color32(0xE6, 0xAD, 0x62, 255), 0.8f, new Color(1.2f, 0.75f, 0.3f), 0.9f);
        LivreBonus    = Lit("M_LivreBonus",    null, new Color32(0x71, 0x3E, 0x32, 255), 0.4f, new Color(0.8f, 0.5f, 0.2f));
        Energie       = Lit("M_EnergieMagique",null, new Color32(0x27, 0xC9, 0xDC, 255), 0.8f, new Color(0.3f, 2.2f, 2.6f));
        CoeurRouge    = Lit("M_CoeurRouge",    null, new Color32(0xAA, 0x28, 0x3C, 255), 0.6f, new Color(1.5f, 0.3f, 0.4f));
        Ombre         = Lit("M_Ombre",         null, new Color(0.01f, 0.01f, 0.015f), 0f);
        OmbreLanterne = Lit("M_OmbreLanterne", null, new Color(0.8f, 0.9f, 1f), 0.5f, new Color(3f, 3.4f, 4f));
        PierreClaire  = Lit("M_PierreClaire",  "T_Pierre",     new Color(1.35f, 1.28f, 1.3f), 0.3f);
        Velours       = Lit("M_Velours",       null, new Color32(0x71, 0x1E, 0x2A, 255), 0.25f);
        BoisClair     = Lit("M_BoisClair",     "T_Bois",       new Color(1.6f, 1.25f, 1f), 0.45f);
        Globe         = Lit("M_Globe",         null, new Color32(0x2E, 0x4A, 0x6A, 255), 0.7f, new Color(0.02f, 0.04f, 0.08f));
        Marbre.SetFloat("_Smoothness", 0.88f);   // sol très brillant (reflets des bougies)
        NuitVitrail   = Lit("M_NuitVitrail",   null, new Color(0.02f, 0.03f, 0.08f), 0f, new Color(0.05f, 0.08f, 0.25f));

        Vitrail = Lit("M_Vitrail", "T_Vitrail", new Color(1f, 1f, 1f, 0.82f), 0.6f, new Color(1.6f, 1.6f, 1.9f), 0f, true);
        if (Vitrail.GetTexture("_EmissionMap") == null) Vitrail.SetTexture("_EmissionMap", Tex("T_Vitrail"));
        EtagereMagique = Lit("M_EtagereMagique", "T_Livres", new Color(0.35f, 0.95f, 1f, 0.6f), 0.7f, new Color(0.15f, 0.75f, 0.9f), 0f, true);
        // Étagère magique : les livres restent lisibles, la lueur cyan est uniforme (pas de vert)
        EtagereMagique.SetColor("_BaseColor", new Color(0.55f, 0.95f, 1f, 0.55f));
        EtagereMagique.SetTexture("_EmissionMap", null);
        EtagereMagique.SetColor("_EmissionColor", new Color(0.05f, 0.42f, 0.5f));
        EditorUtility.SetDirty(EtagereMagique);
        Rune = Lit("M_Rune", null, new Color(0.9f, 0.68f, 0.38f, 0.35f), 0.5f, new Color(0.9f, 0.6f, 0.25f), 0f, true);

        Banniere = Lit("M_Banniere", "T_Banniere", Color.white, 0.2f);
        Banniere.SetFloat("_AlphaClip", 1f);
        Banniere.SetFloat("_Cutoff", 0.5f);
        Banniere.EnableKeyword("_ALPHATEST_ON");
        Banniere.SetFloat("_Cull", 0f);   // visible des deux côtés

        Faisceau = ParticleMat(MatFolder + "/M_Faisceau.mat", Tex("T_Faisceau"), new Color(0.55f, 0.65f, 1f, 0.22f));

        // Le matériau des particules (chargé par le code du jeu dans Resources)
        EnsureFolder("Assets/_Project/Resources/VFX");
        ParticleMat("Assets/_Project/Resources/VFX/M_Particule.mat",
                    AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/VFX/T_Particule.png"), Color.white);

        AssetDatabase.SaveAssets();
    }

    // ---------- Réglages d'import (icônes = sprites, textures avec transparence…) ----------
    static void ConfigureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources/UI" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType == TextureImporterType.Sprite) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        foreach (string p in new[] { TexFolder + "/T_Vitrail.png", TexFolder + "/T_Banniere.png", TexFolder + "/T_Faisceau.png",
                                     "Assets/_Project/Resources/VFX/T_Particule.png" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null || ti.alphaIsTransparency) continue;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    // L'encre : texture de filets violets, peu brillante, lueur violette (règle DA : noir d'encre = danger)
    static void ConfigureInk(Material m)
    {
        m.SetTexture("_BaseMap", Tex("T_Encre"));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.55f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", Tex("T_Encre"));
        m.SetColor("_EmissionColor", new Color(1.3f, 0.9f, 2.2f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
    }

    public static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + "/" + name + ".png");

    // Matériau URP Lit (opaque ou transparent), créé seulement s'il n'existe pas
    public static Material Lit(string name, string tex, Color color, float smoothness, Color emission = default,
                               float metallic = 0f, bool transparent = false)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (tex != null) m.SetTexture("_BaseMap", Tex(tex));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (emission.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Matériau de particules additif (lumière qui s'ajoute : étincelles, rayons de lune)
    public static Material ParticleMat(string path, Texture2D tex, Color color)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);   // Additive
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    public static void SetMat(GameObject g, Material m, AutoTiling.Mode? tiling = null, Vector2 tileSize = default)
    {
        MeshRenderer r = g.GetComponent<MeshRenderer>();
        if (r == null) return;
        r.sharedMaterial = m;
        AutoTiling at = g.GetComponent<AutoTiling>();
        if (tiling.HasValue)
        {
            if (at == null) at = g.AddComponent<AutoTiling>();
            at.mode = tiling.Value;
            at.tileSize = tileSize;
            at.Apply();
        }
        else if (at != null) Object.DestroyImmediate(at);
    }

    // =========================================================================
    //  ÉTAGÈRES DE LIVRES : un seul mesh par salle, UV calculés en mètres
    // =========================================================================
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();

        // Une boîte orientée. tile = combien de mètres pour une répétition de texture (u, v)
        public void Box(Vector3 center, Vector3 size, Quaternion rot, Vector2 tile)
        {
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (Vector3 nl in normals)
            {
                Vector3 vAxis = Mathf.Abs(nl.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 uAxis = Vector3.Cross(nl, vAxis);                 // garantit des faces visibles de l'extérieur
                float hn = Mathf.Abs(Vector3.Dot(nl, size)) * 0.5f;
                float hu = Mathf.Abs(Vector3.Dot(uAxis, size)) * 0.5f;
                float hv = Mathf.Abs(Vector3.Dot(vAxis, size)) * 0.5f;
                int start = v.Count;
                for (int k = 0; k < 4; k++)
                {
                    float su = (k == 2 || k == 3) ? 1f : -1f;
                    float sv = (k == 1 || k == 2) ? 1f : -1f;
                    Vector3 local = nl * hn + uAxis * (su * hu) + vAxis * (sv * hv);
                    v.Add(center + rot * local);
                    n.Add(rot * nl);
                    uv.Add(new Vector2((su * 0.5f + 0.5f) * hu * 2f / tile.x, (sv * 0.5f + 0.5f) * hv * 2f / tile.y));
                }
                t.Add(start); t.Add(start + 1); t.Add(start + 2);
                t.Add(start); t.Add(start + 2); t.Add(start + 3);
            }
        }

        public bool Empty => v.Count == 0;

        // Un quadrilatère (a, b, c, d dans le sens des aiguilles d'une montre, vu de face)
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 nl = Vector3.Cross(b - a, c - a).normalized;
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(nl); n.Add(nl); n.Add(nl); n.Add(nl);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            t.Add(s); t.Add(s + 2); t.Add(s + 3);
        }

        // Un tore (anneau) : pour la sphère armillaire
        public void Torus(Vector3 center, Quaternion rot, float R, float r, int seg = 32, int sides = 8)
        {
            int s = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 ringCenter = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R;
                for (int j = 0; j <= sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    Vector3 nl = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    v.Add(center + rot * (ringCenter + nl * r));
                    n.Add(rot * nl);
                    uv.Add(new Vector2(i / (float)seg, j / (float)sides));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = s + i * (sides + 1) + j, a1 = a0 + sides + 1;
                    t.Add(a0); t.Add(a0 + 1); t.Add(a1);
                    t.Add(a1); t.Add(a0 + 1); t.Add(a1 + 1);
                }
        }


        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }

    // Une arcade : un bloc plat en haut et COURBE en bas, entre deux piliers
    public static void ArchPanel(MeshBuilder mb, Vector3 from, Vector3 to, float ySpring, float yTop, float rise, float depth)
    {
        Vector3 dir = to - from; dir.y = 0f;
        float span = dir.magnitude;
        dir.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, dir) * (depth / 2f);
        float R = (span * span / 4f + rise * rise) / (2f * rise);      // rayon de l'arc
        int segs = 16;
        System.Func<float, float> arcY = x => ySpring + rise - R + Mathf.Sqrt(Mathf.Max(0f, R * R - (x - span / 2f) * (x - span / 2f)));
        for (int i = 0; i < segs; i++)
        {
            float x0 = span * i / segs, x1 = span * (i + 1) / segs;
            Vector3 p0 = from + dir * x0, p1 = from + dir * x1;
            float y0 = arcY(x0), y1 = arcY(x1);
            Vector2 u0 = new Vector2(x0 / 2f, 0), u1 = new Vector2(x1 / 2f, 0);
            Vector3 b0 = new Vector3(p0.x, y0, p0.z), b1 = new Vector3(p1.x, y1, p1.z);
            Vector3 t0 = new Vector3(p0.x, yTop, p0.z), t1 = new Vector3(p1.x, yTop, p1.z);
            Vector2 tu0 = new Vector2(x0 / 2f, (yTop - y0) / 2f), tu1 = new Vector2(x1 / 2f, (yTop - y1) / 2f);
            mb.Quad(b0 + side, t0 + side, t1 + side, b1 + side, u0, tu0, tu1, u1);                  // face avant
            mb.Quad(b1 - side, t1 - side, t0 - side, b0 - side, u1, tu1, tu0, u0);                  // face arrière
            mb.Quad(b0 - side, b0 + side, b1 + side, b1 - side, new Vector2(x0 / 2f, 0), new Vector2(x0 / 2f, depth / 2f),
                    new Vector2(x1 / 2f, depth / 2f), new Vector2(x1 / 2f, 0));                    // dessous courbe
        }
    }

    // Un objet (mesh) à partir d'un MeshBuilder, enregistré dans Art/Models/Decor
    public static GameObject MeshObject(string name, Transform parent, MeshBuilder mb, Material mat, string key)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mb.ToMesh(key), MeshFolder + "/" + key + ".asset");
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        g.isStatic = true;
        return g;
    }

    // Une rangée d'étagères le long d'un mur (de a à b), face vers « inward »
    public static void ShelfRun(MeshBuilder wood, MeshBuilder books, Transform colliderParent,
                                Vector3 a, Vector3 b, Vector3 inward, float baseY, float height, float depth = 0.45f)
    {
        Vector3 dir = b - a; dir.y = 0f;
        float len = dir.magnitude;
        if (len < 1.2f || height < 1.2f) return;
        dir.Normalize();
        Quaternion rot = Quaternion.LookRotation(inward);   // l'avant de l'étagère regarde la salle
        int units = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
        float w = len / units;
        int rows = Mathf.Max(1, Mathf.FloorToInt((height - 0.3f) / 0.9f));
        float rowH = (height - 0.3f) / rows;
        Vector2 woodTile = new Vector2(2f, 2f);

        for (int i = 0; i < units; i++)
        {
            Vector3 c = a + dir * (w * (i + 0.5f)) + Vector3.up * baseY;
            Vector3 L(float x, float y, float z) => c + rot * new Vector3(x, y, z);   // repère local de l'étagère

            wood.Box(L(-w / 2 + 0.04f, height / 2, depth / 2), new Vector3(0.08f, height, depth), rot, woodTile);
            wood.Box(L(w / 2 - 0.04f, height / 2, depth / 2), new Vector3(0.08f, height, depth), rot, woodTile);
            wood.Box(L(0, height - 0.05f, depth / 2 + 0.02f), new Vector3(w, 0.1f, depth + 0.04f), rot, woodTile);
            wood.Box(L(0, 0.1f, depth / 2), new Vector3(w, 0.2f, depth), rot, woodTile);
            for (int r = 0; r < rows; r++)
            {
                float y = 0.2f + r * rowH;
                wood.Box(L(0, y, depth / 2), new Vector3(w - 0.16f, 0.05f, depth), rot, woodTile);
                float bh = rowH - 0.08f;
                books.Box(L(0, y + 0.025f + bh / 2, depth * 0.42f), new Vector3(w - 0.16f, bh, depth * 0.75f), rot, new Vector2(2f, bh));
            }
        }

        // Une seule collision pour toute la rangée
        GameObject col = new GameObject("Collision_Etageres");
        col.transform.SetParent(colliderParent, false);
        col.transform.position = (a + b) / 2 + Vector3.up * (baseY + height / 2) + inward * depth / 2;
        col.transform.rotation = Quaternion.LookRotation(inward);
        BoxCollider bc = col.AddComponent<BoxCollider>();
        bc.size = new Vector3(len, height, depth);
        col.isStatic = true;
    }

    public static void FinishShelves(MeshBuilder wood, MeshBuilder books, Transform parent, string key)
    {
        if (wood.Empty) return;
        AddMeshObject("Etageres_Bois", parent, SaveMesh(wood.ToMesh("Etageres_Bois_" + key), MeshFolder + "/Etageres_Bois_" + key + ".asset"), Bois);
        AddMeshObject("Etageres_Livres", parent, SaveMesh(books.ToMesh("Etageres_Livres_" + key), MeshFolder + "/Etageres_Livres_" + key + ".asset"), Livres);
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); return existing; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void AddMeshObject(string name, Transform parent, Mesh mesh, Material mat)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        g.isStatic = true;
    }

    // =========================================================================
    //  ACCESSOIRES
    // =========================================================================
    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 worldPos, Vector3 scale, Material m,
                                  Quaternion? rot = null, bool keepCollider = false)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.position = worldPos;
        g.transform.rotation = rot ?? Quaternion.identity;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    // Une bougie (avec ou sans lumière)
    public static void Candle(Transform parent, Vector3 basePos, bool withLight, float range = 5f, float intensity = 1.4f)
    {
        if (LanternKit.Candle(parent, basePos, withLight, range, intensity)) return;   // modèle du pack
        Transform root = new GameObject("Bougie").transform;
        root.SetParent(parent, false);
        root.position = basePos;
        Prim(PrimitiveType.Cylinder, "Cire", root, basePos + Vector3.up * 0.13f, new Vector3(0.08f, 0.13f, 0.08f), Bougie);
        GameObject flame = Prim(PrimitiveType.Sphere, "Flamme", root, basePos + Vector3.up * 0.32f, new Vector3(0.05f, 0.1f, 0.05f), Flamme);
        flame.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        CandleFlicker f = root.gameObject.AddComponent<CandleFlicker>();
        f.flame = flame.transform;
        if (withLight)
        {
            GameObject lo = new GameObject("Lumiere");
            lo.transform.SetParent(root, false);
            lo.transform.position = basePos + Vector3.up * 0.45f;
            Light l = lo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color32(0xE6, 0xAD, 0x62, 255);   // « Lumière bougie »
            l.range = range * 1.25f;
            l.intensity = intensity * 1.7f;   // lumière chaude plus généreuse (DA)
            l.shadows = LightShadows.None;
            f.candleLight = l;
        }
    }

    // Un grand chandelier sur pied (laiton, 3 bougies)
    public static void Candelabra(Transform parent, Vector3 floorPos, float height = 1.7f)
    {
        if (LanternKit.Candelabra(parent, floorPos, height)) return;
        Transform root = new GameObject("Candelabre").transform;
        root.SetParent(parent, false);
        Prim(PrimitiveType.Cylinder, "Pied", root, floorPos + Vector3.up * 0.04f, new Vector3(0.45f, 0.04f, 0.45f), Laiton);
        Prim(PrimitiveType.Cylinder, "Tige", root, floorPos + Vector3.up * height / 2, new Vector3(0.06f, height / 2, 0.06f), Laiton);
        Prim(PrimitiveType.Cube, "Bras", root, floorPos + Vector3.up * height, new Vector3(0.7f, 0.04f, 0.06f), Laiton);
        Candle(root, floorPos + new Vector3(-0.32f, height + 0.02f, 0f), false);
        Candle(root, floorPos + new Vector3(0f, height + 0.02f, 0f), true, 7f, 1.8f);
        Candle(root, floorPos + new Vector3(0.32f, height + 0.02f, 0f), false);
    }

    // Une applique murale (support + bougie + lumière)
    public static void Sconce(Transform parent, Vector3 wallPos, Vector3 inward, float range = 6f, float intensity = 1.6f)
    {
        if (LanternKit.Sconce(parent, wallPos, inward, range, intensity)) return;
        Transform root = new GameObject("Applique").transform;
        root.SetParent(parent, false);
        Prim(PrimitiveType.Cube, "Support", root, wallPos + inward * 0.15f, new Vector3(0.12f, 0.12f, 0.12f), Laiton, Quaternion.LookRotation(inward));
        Prim(PrimitiveType.Cube, "Coupelle", root, wallPos + inward * 0.25f + Vector3.down * 0.05f, new Vector3(0.22f, 0.04f, 0.22f), Laiton);
        Candle(root, wallPos + inward * 0.25f - Vector3.up * 0.03f, true, range, intensity);
    }

    // Lustre suspendu : couronne de bougies + grande lumière (avec ombres douces)
    public static void Chandelier(Transform parent, Vector3 center, float radius, float ceilingY)
    {
        if (LanternKit.Chandelier(parent, center, radius, ceilingY)) return;
        Transform root = new GameObject("Lustre").transform;
        root.SetParent(parent, false);
        int n = 12;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n, a2 = (i + 0.5f) * Mathf.PI * 2f / n;
            Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            Vector3 mid = center + new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2)) * radius;
            Prim(PrimitiveType.Cube, "Anneau", root, mid, new Vector3(radius * 2f * Mathf.PI / n + 0.05f, 0.06f, 0.08f), Laiton,
                 Quaternion.LookRotation(new Vector3(Mathf.Cos(a2), 0f, Mathf.Sin(a2))) * Quaternion.Euler(0f, 90f, 0f));
            Candle(root, p + Vector3.up * 0.03f, false);
        }
        float chain = ceilingY - center.y;
        Prim(PrimitiveType.Cylinder, "Chaine", root, center + Vector3.up * chain / 2, new Vector3(0.05f, chain / 2, 0.05f), Laiton);
        GameObject lo = new GameObject("Lumiere_Lustre");
        lo.transform.SetParent(root, false);
        lo.transform.position = center + Vector3.down * 0.3f;
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color32(0xE6, 0xAD, 0x62, 255);
        l.range = 24f;
        l.intensity = 5.5f;
        l.shadows = LightShadows.Soft;
        CandleFlicker f = root.gameObject.AddComponent<CandleFlicker>();
        f.candleLight = l;
    }

    // Vitrail : fond de nuit + verre coloré + rayon de lune (spot) + faisceaux visibles
    public static Transform Window(Transform parent, Vector3 center, Vector3 inward, float width, float height, float beamLength = 11f)
    {
        Transform root = new GameObject("Vitrail").transform;
        root.SetParent(parent, false);
        Quaternion face = Quaternion.LookRotation(-inward);   // la face visible d'un Quad regarde son −Z
        Prim(PrimitiveType.Quad, "Nuit", root, center - inward * 0.02f, new Vector3(width, height, 1f), NuitVitrail, face);
        GameObject glass = Prim(PrimitiveType.Quad, "Verre", root, center + inward * 0.02f, new Vector3(width, height, 1f), Vitrail, face);
        glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        // La lumière de la lune qui entre par la fenêtre
        Vector3 beamDir = (inward * 0.9f + Vector3.down).normalized;
        GameObject so = new GameObject("RayonDeLune");
        so.transform.SetParent(root, false);
        so.transform.position = center + inward * 0.4f;
        so.transform.rotation = Quaternion.LookRotation(beamDir);
        Light spot = so.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color32(0x9F, 0xB4, 0xFF, 255);
        spot.spotAngle = 55f;
        spot.range = beamLength + 6f;
        spot.intensity = 7f;
        spot.shadows = LightShadows.Soft;

        // Deux plans croisés avec un dégradé additif = un faux « volume » de lumière
        Vector3 beamCenter = center + inward * 0.3f + beamDir * (beamLength / 2f);
        Quaternion beamRot = Quaternion.LookRotation(beamDir) * Quaternion.Euler(90f, 0f, 0f);
        for (int k = 0; k < 2; k++)
        {
            GameObject q = Prim(PrimitiveType.Quad, "Faisceau_" + k, root, beamCenter, new Vector3(width * 0.8f, beamLength, 1f), Faisceau,
                                beamRot * Quaternion.Euler(0f, k * 90f, 0f));
            q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        return root;
    }

    public static void Banner(Transform parent, Vector3 pos, Vector3 inward, float width = 1.6f, float height = 3.2f)
    {
        GameObject b = Prim(PrimitiveType.Quad, "Banniere", parent, pos, new Vector3(width, height, 1f), Banniere, Quaternion.LookRotation(-inward));
        b.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }

    public static void Probe(Transform parent, Vector3 center, Vector3 size)
    {
        GameObject g = new GameObject("SondeReflets");
        g.transform.SetParent(parent, false);
        g.transform.position = center;
        ReflectionProbe p = g.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.OnAwake;          // calculée une fois au lancement
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        p.resolution = 128;
        p.size = size;
        p.boxProjection = true;
        p.intensity = 1f;
    }

    // =========================================================================
    //  ATMOSPHÈRE : lune, brume, post-processing
    // =========================================================================
    public static void Atmosphere(Light moon, Camera cam, Volume volume)
    {
        if (moon != null)
        {
            moon.name = "Lune";
            moon.color = new Color32(0x8F, 0xA3, 0xFF, 255);
            moon.intensity = 0.34f;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(0x3A, 0x30, 0x46, 255);   // violet nuit, réchauffé
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color32(0x0E, 0x0C, 0x14, 255);
        RenderSettings.fogDensity = 0.015f;

        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x07, 0x06, 0x0B, 255);
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
        if (volume != null)
        {
            volume.isGlobal = true;
            volume.sharedProfile = Profile();
        }
    }

    // Le « look » cinéma : bloom, tons ACES, vignette, grain…
    public static VolumeProfile Profile()
    {
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (p != null) { Tune(p); return p; }
        p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, ProfilePath);

        Bloom bloom = p.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.75f);

        Tonemapping tm = p.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);

        ColorAdjustments ca = p.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.45f);
        ca.contrast.Override(18f);
        ca.saturation.Override(6f);
        ca.colorFilter.Override(new Color(0.95f, 0.92f, 1f));

        Vignette v = p.Add<Vignette>(true);
        v.intensity.Override(0.38f);
        v.smoothness.Override(0.45f);
        v.color.Override(new Color(0.02f, 0.01f, 0.06f));

        FilmGrain fg = p.Add<FilmGrain>(true);
        fg.type.Override(FilmGrainLookup.Thin1);
        fg.intensity.Override(0.18f);

        ChromaticAberration chroma = p.Add<ChromaticAberration>(true);
        chroma.intensity.Override(0.06f);

        foreach (VolumeComponent c in p.components) AssetDatabase.AddObjectToAsset(c, p);   // enregistrer dans le fichier
        Tune(p);
        return p;
    }

    // Le « look » final : chaud et lumineux comme les illustrations de référence
    static void Tune(VolumeProfile p)
    {
        if (p.TryGet(out Bloom b)) { b.threshold.Override(0.8f); b.intensity.Override(1.9f); b.scatter.Override(0.78f); }
        if (p.TryGet(out ColorAdjustments ca))
        {
            ca.postExposure.Override(0.9f);
            ca.contrast.Override(14f);
            ca.saturation.Override(12f);
            ca.colorFilter.Override(new Color(1f, 0.95f, 0.9f));   // légèrement doré
        }
        if (p.TryGet(out Vignette v)) v.intensity.Override(0.32f);
        if (p.TryGet(out FilmGrain fg)) fg.intensity.Override(0.12f);
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
    }

    public static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
