// ============================================================================
//  GreyboxBuilder.cs  —  OUTIL D'ÉDITEUR
//  Construit la maquette en blocs (greybox) des 7 salles de « La Bibliothèque de Minuit ».
//  Toutes les mesures respectent les métriques de Plume :
//    saut simple ≈ 1,6 m de haut / 3,6 m de long — double saut ≈ 3 m — Phase ≈ 3 s.
//  Menu : Fantôme d'Encre > Construire la Greybox
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class GreyboxBuilder
{
    const float T = 0.5f;            // épaisseur des murs
    const float DoorHeight = 3.5f;   // hauteur des portes
    const string MatFolder = "Assets/_Project/Art/Materials/Greybox";

    struct Door { public char side; public float pos, width; }
    static Door D(char side, float pos, float width) => new Door { side = side, pos = pos, width = width };

    static Material solid, floorMat, wood, ink, enemy, item, energy, start, moving, evt, lore, phase;
    static int phaseLayer;

    [MenuItem("Fantôme d'Encre/Construire la Greybox")]
    static void Build()
    {
        CreateMaterials();
        phaseLayer = LayerMask.NameToLayer("PhaseWall");
        if (phaseLayer < 0) { Debug.LogError("Couche PhaseWall manquante : lance « Terrain de test Phase »."); return; }

        // Remplacer l'ancienne greybox si elle existe
        GameObject old = GameObject.Find("Greybox");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // Ranger (désactiver) les objets de test des étapes précédentes
        foreach (string n in new[] { "Sol_Test", "MurPhase_Test", "MurPierre_Test", "Plateforme_Haute",
                                     "Plateforme_Vide1", "Plateforme_Vide2", "Cube", "Plane" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) { Undo.RecordObject(g, "Ranger tests"); g.SetActive(false); }
        }

        Transform root = new GameObject("Greybox").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Greybox");

        BuildHall(root);
        BuildCorridorAndSecretRoom(root);
        BuildArchives(root);
        BuildDarkRoom(root);
        BuildReadingRoom(root);
        BuildChase(root);
        BuildDesk(root);

        // Placer Plume au départ
        GameObject plume = GameObject.Find("Plume");
        if (plume != null)
        {
            Undo.RecordObject(plume.transform, "Plume au départ");
            plume.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 3f), Quaternion.identity);
        }

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("🧱 Greybox construite : 7 salles !");
    }

    // =========================================================================
    //  1 · LE HALL ENDORMI — apprendre à bouger et sauter, voir l'ombre au vitrail
    // =========================================================================
    static void BuildHall(Transform root)
    {
        Transform r = Room(root, "S1_HallEndormi", -10, 0, 10, 24, 12, "", D('E', 7, 3));
        Block(r, "Galerie",       new Vector3(0, 3.75f, 21.5f), new Vector3(20, 0.5f, 5), wood);
        Block(r, "PileLivres_1m", new Vector3(7, 0.5f, 9),      new Vector3(2, 1, 2), wood);
        Block(r, "PileLivres_2m", new Vector3(7, 1f, 12),       new Vector3(2, 2, 2), wood);
        Block(r, "PileLivres_3m", new Vector3(7, 1.5f, 15),     new Vector3(2, 3, 2), wood);

        Marker(r, "Depart",             PrimitiveType.Cylinder, new Vector3(0, 0.05f, 3),    new Vector3(1.5f, 0.05f, 1.5f), start);
        Marker(r, "EVT_VitrailOmbre",   PrimitiveType.Cube,     new Vector3(0, 8, 23.7f),    new Vector3(6, 6, 0.1f), evt);
        Marker(r, "Page_1",             PrimitiveType.Cube,     new Vector3(-7, 4.6f, 21),   new Vector3(0.5f, 0.7f, 0.1f), item);
        Marker(r, "LivreBonus_1",       PrimitiveType.Cube,     new Vector3(8, 4.3f, 22.5f), new Vector3(0.3f, 0.4f, 0.1f), item);
    }

    // =========================================================================
    //  2 · LE COULOIR DES MURMURES + CHAMBRE SECRÈTE — découvrir le Phase (obligatoire)
    // =========================================================================
    static void BuildCorridorAndSecretRoom(Transform root)
    {
        Transform c = Room(root, "S2_CouloirMurmures", 10, 5.5f, 24, 8.5f, 4, "EW");
        PhaseBlock(c, "MurDesMurmures", new Vector3(19, 2, 7), new Vector3(2, 4, 3));

        Transform s = Room(root, "S2_ChambreSecrete", 24, 2, 32, 12, 5, "", D('W', 7, 3), D('N', 28, 3));
        Block(s, "PetiteTable", new Vector3(30, 0.4f, 4), new Vector3(1.5f, 0.8f, 1), wood);
        Marker(s, "Lettre_V",     PrimitiveType.Cube, new Vector3(30, 0.83f, 4),    new Vector3(0.4f, 0.02f, 0.3f), lore);
        Marker(s, "LivreBonus_2", PrimitiveType.Cube, new Vector3(26, 0.3f, 10.5f), new Vector3(0.3f, 0.4f, 0.1f), item);

        Room(root, "Couloir_2_3", 26.5f, 12, 29.5f, 16, 4, "NS");
    }

    // =========================================================================
    //  3 · LES ARCHIVES INONDÉES — encre, îlots, boîte-étagère de la clé, page 2
    // =========================================================================
    static void BuildArchives(Transform root)
    {
        Transform r = Room(root, "S3_ArchivesInondees", 16, 16, 44, 40, 8, "", D('S', 28, 3), D('E', 34, 3));

        // Le sol d'encre (danger) — une bande sûre à l'entrée (z 16 → 19)
        Block(r, "Encre", new Vector3(30, 0.05f, 29.5f), new Vector3(28, 0.1f, 21), ink);

        // Les îlots (0,6 m de haut) — écarts ≤ 3 m
        Block(r, "Ilot_1",      new Vector3(28, 0.3f, 22),     new Vector3(4, 0.6f, 3), wood);
        Block(r, "Ilot_2",      new Vector3(23, 0.3f, 27),     new Vector3(3, 0.6f, 3), wood);
        Block(r, "Ilot_3",      new Vector3(21, 0.3f, 32.5f),  new Vector3(3, 0.6f, 3), wood);
        Block(r, "Ilot_Cle",    new Vector3(32, 0.3f, 28.5f),  new Vector3(6, 0.6f, 6), wood);
        Block(r, "Ilot_Sortie", new Vector3(41, 0.3f, 33),     new Vector3(6, 0.6f, 5), wood);
        Block(r, "PlateformeMobile_1", new Vector3(36.5f, 0.5f, 29), new Vector3(2, 0.3f, 2), moving);

        // Page 2 tout en haut d'une pile de livres : il faut le double saut (2,4 m)
        Block(r, "PileHaute_Page2", new Vector3(18.5f, 1.5f, 37.5f), new Vector3(3, 3, 3), wood);
        Marker(r, "Page_2", PrimitiveType.Cube, new Vector3(18.5f, 3.6f, 37.5f), new Vector3(0.5f, 0.7f, 0.1f), item);

        // La boîte-étagère fermée : on y entre et on en sort grâce au Phase
        PhaseBlock(r, "BoiteCle_Nord",  new Vector3(32, 2.1f, 30.25f),  new Vector3(4, 3, 0.5f));
        PhaseBlock(r, "BoiteCle_Sud",   new Vector3(32, 2.1f, 26.75f),  new Vector3(4, 3, 0.5f));
        PhaseBlock(r, "BoiteCle_Ouest", new Vector3(30.25f, 2.1f, 28.5f), new Vector3(0.5f, 3, 3));
        PhaseBlock(r, "BoiteCle_Est",   new Vector3(33.75f, 2.1f, 28.5f), new Vector3(0.5f, 3, 3));
        PhaseBlock(r, "BoiteCle_Toit",  new Vector3(32, 3.85f, 28.5f),  new Vector3(4, 0.5f, 4));
        Marker(r, "Cle", PrimitiveType.Cube, new Vector3(32, 1.3f, 28.5f), new Vector3(0.3f, 0.6f, 0.1f), item);

        Marker(r, "InkBlob_1",       PrimitiveType.Capsule, new Vector3(29.5f, 1.1f, 22.5f), new Vector3(0.8f, 0.5f, 0.8f), enemy);
        Marker(r, "InkBlob_2",       PrimitiveType.Capsule, new Vector3(40, 1.1f, 33),       new Vector3(0.8f, 0.5f, 0.8f), enemy);
        Marker(r, "GoutteEnergie_1", PrimitiveType.Sphere,  new Vector3(23, 1.1f, 27),       Vector3.one * 0.4f, energy);
        Marker(r, "EVT_Horloge_23h30", PrimitiveType.Cube,  new Vector3(28, 2, 17.5f),       new Vector3(3, 4, 0.2f), evt);

        Room(root, "Couloir_3_4", 44, 32.5f, 48, 35.5f, 4, "EW");
    }

    // =========================================================================
    //  4 · LA SALLE SANS LUMIÈRE — labyrinthe, raccourcis Phase, chauves-souris
    // =========================================================================
    static void BuildDarkRoom(Transform root)
    {
        Transform r = Room(root, "S4_SalleSansLumiere", 48, 24, 72, 44, 6, "", D('W', 34, 3), D('N', 66, 3));

        // Grand mur central (x = 60) avec un raccourci Phase ; le long chemin passe en haut (z 40–44)
        Block(r, "Mur_Centre_Sud",   new Vector3(60, 2, 28.5f), new Vector3(T, 4, 9), solid);
        PhaseBlock(r, "Raccourci_1", new Vector3(60, 2, 34.5f), new Vector3(1, 4, 3));
        Block(r, "Mur_Centre_Nord",  new Vector3(60, 2, 38),    new Vector3(T, 4, 4), solid);

        // Mur devant la sortie (z = 38) avec un second raccourci Phase
        Block(r, "Mur_Sortie_Ouest", new Vector3(64, 2, 38),    new Vector3(2, 4, T), solid);
        PhaseBlock(r, "Raccourci_2", new Vector3(66.5f, 2, 38), new Vector3(3, 4, 1));
        Block(r, "Mur_Sortie_Est",   new Vector3(70, 2, 38),    new Vector3(4, 4, T), solid);

        // Cul-de-sac au sud-ouest (récompense : un cœur) et mur qui guide depuis l'entrée
        Block(r, "Mur_CulDeSac", new Vector3(52, 2, 30),    new Vector3(8, 4, T), solid);
        Block(r, "Mur_Guide",    new Vector3(53, 2, 40.5f), new Vector3(T, 4, 7), solid);
        Marker(r, "Coeur_Cache", PrimitiveType.Sphere, new Vector3(50, 0.6f, 26), Vector3.one * 0.5f, item);

        Marker(r, "BookBat_1", PrimitiveType.Sphere, new Vector3(55, 5, 34), Vector3.one * 0.6f, enemy);
        Marker(r, "BookBat_2", PrimitiveType.Sphere, new Vector3(64, 5, 32), Vector3.one * 0.6f, enemy);
        Marker(r, "BookBat_3", PrimitiveType.Sphere, new Vector3(67, 5, 41), Vector3.one * 0.6f, enemy);
        Marker(r, "BookBat_4", PrimitiveType.Sphere, new Vector3(51, 5, 40), Vector3.one * 0.6f, enemy);
        Marker(r, "GoutteEnergie_2", PrimitiveType.Sphere, new Vector3(57, 1, 27), Vector3.one * 0.4f, energy);
        Marker(r, "EVT_PasLourds", PrimitiveType.Cube, new Vector3(66, 2, 42.5f), new Vector3(3, 4, 0.2f), evt);

        Room(root, "Couloir_4_5", 64.5f, 44, 67.5f, 48, 4, "NS");
    }

    // =========================================================================
    //  5 · LA SALLE DE LECTURE — infiltration : la ronde du Bibliothécaire
    // =========================================================================
    static void BuildReadingRoom(Transform root)
    {
        Transform r = Room(root, "S5_SalleDeLecture", 52, 48, 84, 72, 9, "", D('S', 66, 3), D('N', 60, 4));

        Vector3 table = new Vector3(3, 0.8f, 1.5f);
        Block(r, "Table_1", new Vector3(58, 0.4f, 55), table, wood);
        Block(r, "Table_2", new Vector3(70, 0.4f, 55), table, wood);
        Block(r, "Table_3", new Vector3(76, 0.4f, 60), table, wood);
        Block(r, "Table_4", new Vector3(58, 0.4f, 62), table, wood);
        Block(r, "Table_5", new Vector3(66, 0.4f, 63), table, wood);
        Block(r, "Table_6", new Vector3(74, 0.4f, 67), table, wood);

        // Étagères solides = cachettes sûres ; étagères Phase = cachettes limitées à 3 s
        Block(r, "Etagere_1", new Vector3(62, 2, 58), new Vector3(1, 4, 4), solid);
        Block(r, "Etagere_2", new Vector3(72, 2, 62), new Vector3(1, 4, 4), solid);
        Block(r, "Etagere_3", new Vector3(56, 2, 67), new Vector3(1, 4, 4), solid);
        PhaseBlock(r, "EtagerePhase_1", new Vector3(68, 2, 52.5f), new Vector3(1.2f, 4, 3));
        PhaseBlock(r, "EtagerePhase_2", new Vector3(64, 2, 67),    new Vector3(1.2f, 4, 3));
        PhaseBlock(r, "EtagerePhase_3", new Vector3(79, 2, 57),    new Vector3(1.2f, 4, 3));

        // Le Bibliothécaire (3 m) et son chemin de ronde (4 points en boucle)
        Marker(r, "Bibliothecaire", PrimitiveType.Capsule, new Vector3(56, 1.5f, 52), new Vector3(1.2f, 1.5f, 1.2f), enemy);
        Transform path = new GameObject("CheminDeRonde").transform;
        path.SetParent(r, false);
        Vector3[] waypoints = { new Vector3(56, 0.3f, 52), new Vector3(80, 0.3f, 52),
                                new Vector3(80, 0.3f, 68), new Vector3(56, 0.3f, 68) };
        for (int i = 0; i < waypoints.Length; i++)
            Marker(path, "Point_" + (i + 1), PrimitiveType.Sphere, waypoints[i], Vector3.one * 0.4f, enemy);

        Block(r, "Chariot", new Vector3(78, 0.5f, 66), new Vector3(1.5f, 1, 0.8f), wood);
        Marker(r, "Page_3",            PrimitiveType.Cube, new Vector3(78, 1.15f, 66), new Vector3(0.5f, 0.02f, 0.7f), item);
        Marker(r, "EVT_LivreQuiTombe", PrimitiveType.Cube, new Vector3(78, 2, 64.5f),  new Vector3(3, 4, 0.2f), evt);
    }

    // =========================================================================
    //  6 · LE COULOIR DE LA POURSUITE — 60 m, la vague d'encre, les 12 coups
    // =========================================================================
    static void BuildChase(Transform root)
    {
        Transform r = Room(root, "S6_CouloirPoursuite", 58, 72, 62, 132, 7, "NS");

        Marker(r, "VagueEncre_Depart", PrimitiveType.Cube, new Vector3(60, 3.5f, 73), new Vector3(4, 7, 1), ink);
        Block(r, "Haie_1",            new Vector3(60, 0.5f, 82),   new Vector3(4, 1, 0.6f), wood);
        PhaseBlock(r, "MurPhase_1",   new Vector3(60, 3.5f, 90),   new Vector3(4, 7, 1.5f));
        Block(r, "Esquive_Gauche",    new Vector3(59, 1.5f, 98),   new Vector3(2, 3, 1), solid);
        Marker(r, "EVT_EtagereTombe_1", PrimitiveType.Cube, new Vector3(60, 5, 101), new Vector3(4, 0.2f, 1), evt);
        Block(r, "Esquive_Droite",    new Vector3(61, 1.5f, 104),  new Vector3(2, 3, 1), solid);
        Block(r, "Haie_2_Haute",      new Vector3(60, 0.75f, 112), new Vector3(4, 1.5f, 0.6f), wood);
        Marker(r, "EVT_EtagereTombe_2", PrimitiveType.Cube, new Vector3(60, 5, 116), new Vector3(4, 0.2f, 1), evt);
        PhaseBlock(r, "MurPhase_2",   new Vector3(60, 3.5f, 120),  new Vector3(4, 7, 1.5f));
    }

    // =========================================================================
    //  7 · LE PUPITRE — la révélation
    // =========================================================================
    static void BuildDesk(Transform root)
    {
        Transform r = Room(root, "S7_LePupitre", 52, 132, 68, 146, 8, "", D('S', 60, 4));
        Block(r, "Pupitre", new Vector3(60, 0.6f, 141), new Vector3(2.5f, 1.2f, 1.2f), wood);
        Marker(r, "EmplacementPages",   PrimitiveType.Cube,   new Vector3(60, 1.21f, 141), new Vector3(1, 0.02f, 0.7f), item);
        Marker(r, "Victor_PositionFin", PrimitiveType.Sphere, new Vector3(60, 0.3f, 135),  Vector3.one * 0.5f, enemy);
        Marker(r, "EVT_Revelation",     PrimitiveType.Cube,   new Vector3(60, 2, 138),     new Vector3(4, 4, 0.2f), evt);
    }

    // =========================================================================
    //  OUTILS DE CONSTRUCTION
    // =========================================================================

    // Une salle : sol + 4 murs (avec des ouvertures de porte). "open" = côtés sans mur (ex : "NS")
    static Transform Room(Transform root, string name, float x0, float z0, float x1, float z1,
                          float h, string open, params Door[] doors)
    {
        Transform r = new GameObject(name).transform;
        r.SetParent(root, false);

        Block(r, "Sol", new Vector3((x0 + x1) / 2, -0.25f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.5f, z1 - z0), floorMat);

        if (!open.Contains("S")) WallLine(r, "Mur_Sud",   true,  x0 - T / 2, x1 + T / 2, z0, h, Gaps(doors, 'S'));
        if (!open.Contains("N")) WallLine(r, "Mur_Nord",  true,  x0 - T / 2, x1 + T / 2, z1, h, Gaps(doors, 'N'));
        if (!open.Contains("W")) WallLine(r, "Mur_Ouest", false, z0, z1, x0, h, Gaps(doors, 'W'));
        if (!open.Contains("E")) WallLine(r, "Mur_Est",   false, z0, z1, x1, h, Gaps(doors, 'E'));
        return r;
    }

    static List<Vector2> Gaps(Door[] doors, char side)
    {
        List<Vector2> gaps = new List<Vector2>();
        foreach (Door d in doors) if (d.side == side) gaps.Add(new Vector2(d.pos, d.width));
        gaps.Sort((a, b) => a.x.CompareTo(b.x));
        return gaps;
    }

    // Un mur droit découpé autour des portes (avec un linteau au-dessus de chaque porte)
    static void WallLine(Transform parent, string name, bool alongX, float a, float b, float fixedCoord,
                         float h, List<Vector2> gaps)
    {
        float cursor = a;
        foreach (Vector2 g in gaps)
        {
            float g0 = g.x - g.y / 2, g1 = g.x + g.y / 2;
            Segment(parent, name, alongX, cursor, g0, fixedCoord, 0, h);
            if (h > DoorHeight) Segment(parent, name + "_Linteau", alongX, g0, g1, fixedCoord, DoorHeight, h);
            cursor = g1;
        }
        Segment(parent, name, alongX, cursor, b, fixedCoord, 0, h);
    }

    static void Segment(Transform parent, string name, bool alongX, float s0, float s1, float fixedCoord, float y0, float y1)
    {
        if (s1 - s0 < 0.01f) return;
        float mid = (s0 + s1) / 2, len = s1 - s0;
        Vector3 center = alongX ? new Vector3(mid, (y0 + y1) / 2, fixedCoord) : new Vector3(fixedCoord, (y0 + y1) / 2, mid);
        Vector3 size   = alongX ? new Vector3(len, y1 - y0, T)               : new Vector3(T, y1 - y0, len);
        Block(parent, name, center, size, solid);
    }

    // Un bloc solide (avec collision)
    static GameObject Block(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = center;
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.isStatic = true;   // ne bouge jamais : Unity peut optimiser l'éclairage
        return g;
    }

    // Un mur traversable : couche PhaseWall + matériau cyan
    static void PhaseBlock(Transform parent, string name, Vector3 center, Vector3 size)
    {
        GameObject g = Block(parent, name, center, size, phase);
        g.layer = phaseLayer;
    }

    // Un marqueur « post-it » : visible, mais SANS collision
    static void Marker(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ---------- Matériaux du code couleur ----------
    static void CreateMaterials()
    {
        EnsureFolder(MatFolder);
        floorMat = Mat("GB_Sol",       "#6E6E73");
        solid    = Mat("GB_Mur",       "#9A9AA0");
        wood     = Mat("GB_Bois",      "#8A6E55");
        ink      = Mat("GB_Encre",     "#0B0F1E");
        enemy    = Mat("GB_Ennemi",    "#D23C3C");
        item     = Mat("GB_Objet",     "#FFD060");
        energy   = Mat("GB_Energie",   "#7FF0FF");
        start    = Mat("GB_Depart",    "#4CC870");
        moving   = Mat("GB_Mobile",    "#F08C28");
        evt      = Mat("GB_Evenement", "#3C64DC");
        lore     = Mat("GB_Lore",      "#F2F2F2");
        phase    = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_MurPhase.mat");
        if (phase == null) phase = Mat("GB_Phase", "#27C9DC");
    }

    static Material Mat(string name, string hex)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString(hex, out Color c);
        m.color = c;
        m.SetFloat("_Smoothness", 0.2f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void EnsureFolder(string path)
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
