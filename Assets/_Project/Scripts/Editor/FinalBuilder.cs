// ============================================================================
//  FinalBuilder.cs  —  OUTIL D'ÉDITEUR : « ★ Finaliser le jeu »
//  Habille la greybox (étagères, marbre, bougies, vitraux, lune, brume, post-processing),
//  installe la narration, l'interface, le son, la pause, puis crée le menu principal.
//  À lancer APRÈS les étapes 5 → 8 (greybox, gameplay, ennemis, Bibliothécaire).
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FinalBuilder
{
    [MenuItem("Fantôme d'Encre/★ Finaliser le jeu (habillage + histoire + interface + son)", priority = 0)]
    static void BuildAll()
    {
        GameObject greybox = GameObject.Find("Greybox");
        GameObject plume = GameObject.Find("Plume");
        if (greybox == null || plume == null)
        {
            EditorUtility.DisplayDialog("Il manque quelque chose",
                "Lance d'abord : Construire la Greybox → Activer le gameplay → Créer les ennemis → Créer le Bibliothécaire.", "OK");
            return;
        }

        DecorKit.PrepareAll();
        DressLevel(greybox.transform);
        SetupAtmosphere(greybox.transform);
        SetupPlume(plume);
        EnsureChaseCamera(plume);
        SetupSystemsAndStory(greybox.transform);

        EditorSceneManager.MarkSceneDirty(greybox.scene);
        EditorSceneManager.SaveScene(greybox.scene);
        MenuSceneBuilder.Build();   // crée la scène du menu et règle l'ordre des scènes
        Debug.Log("★ Fantôme d'Encre finalisé ! Lance MenuPrincipal (ou la scène du niveau) et appuie sur Play.");
    }

    // =========================================================================
    //  1. HABILLAGE
    // =========================================================================
    static void DressLevel(Transform greybox)
    {
        Transform old = greybox.Find("Decor");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform decor = new GameObject("Decor").transform;
        decor.SetParent(greybox, false);

        foreach (Transform room in greybox)
        {
            if (!(room.name.StartsWith("S") || room.name.StartsWith("Couloir"))) continue;
            Transform sol = room.Find("Sol");
            if (sol == null) continue;

            Vector3 c = sol.position;
            Vector3 size = sol.lossyScale;
            float h = WallHeight(room);
            Transform roomDecor = new GameObject("Decor_" + room.name).transform;
            roomDecor.SetParent(decor, false);

            // --- Sol ---
            Material floor = room.name.StartsWith("S1") || room.name.StartsWith("S5") ? DecorKit.Marbre
                           : room.name.StartsWith("S2_Chambre") || room.name.StartsWith("S4") || room.name.StartsWith("S7") ? DecorKit.Bois
                           : DecorKit.Pierre;
            DecorKit.SetMat(sol.gameObject, floor, AutoTiling.Mode.Floor, floor == DecorKit.Marbre ? new Vector2(3f, 3f) : new Vector2(4f, 4f));

            // --- Blocs de la greybox → vrais matériaux ---
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
                Restyle(t);

            // --- Plafond ---
            if (h > 0f)
            {
                GameObject ceiling = DecorKit.Prim(PrimitiveType.Cube, "Plafond", roomDecor, new Vector3(c.x, h + 0.2f, c.z),
                                                   new Vector3(size.x + 1f, 0.4f, size.z + 1f), DecorKit.Plafond, null, true);
                DecorKit.SetMat(ceiling, DecorKit.Plafond, AutoTiling.Mode.Floor, new Vector2(4f, 4f));
                ceiling.isStatic = true;
            }

            // --- Étagères le long des murs (salles principales) ---
            bool shelves = room.name.StartsWith("S1") || room.name.StartsWith("S2_Chambre") || room.name.StartsWith("S3")
                        || room.name.StartsWith("S5") || room.name.StartsWith("S7");
            if (shelves) LineWithShelves(room, roomDecor, c, h);

            // --- Poussière dorée dans l'air ---
            if (!room.name.StartsWith("Couloir"))
            {
                GameObject dust = new GameObject("Poussiere");
                dust.transform.SetParent(roomDecor, false);
                dust.transform.position = new Vector3(c.x, Mathf.Min(h, 8f) / 2f, c.z);
                AmbientDust d = dust.AddComponent<AmbientDust>();
                d.size = new Vector3(size.x, Mathf.Min(h, 8f), size.z);
                if (room.name.StartsWith("S4")) d.color = new Color(0.6f, 0.8f, 1f, 0.25f);
            }

            // --- Sonde de reflets (pour le marbre et l'encre brillants) ---
            if (h > 0f) DecorKit.Probe(roomDecor, new Vector3(c.x, h / 2f, c.z), new Vector3(size.x, h, size.z));
        }

        DressHall(decor);
        DressArchives(decor);
        DressSecretRoom(decor);
        DressReadingRoom(decor);
        DressChase(decor);
        DressDesk(decor);
        if (StylizedKit.Available) StylizedKit.DressAll(decor, greybox);   // les modèles du pack Stylized Library
        LanternKit.DressProps(decor);                                         // les accessoires du pack props v2
    }

    static float WallHeight(Transform room)
    {
        float h = 0f;
        foreach (Transform t in room)
            if (t.name.StartsWith("Mur_") && !t.name.Contains("Linteau")) h = Mathf.Max(h, t.lossyScale.y);
        return h;
    }

    // Donne à chaque bloc gris son vrai matériau (d'après son nom)
    static void Restyle(Transform t)
    {
        GameObject g = t.gameObject;
        string n = t.name;
        if (g.GetComponent<MeshRenderer>() == null || n == "Sol") return;

        if (g.layer == LayerMask.NameToLayer("PhaseWall"))
        {
            DecorKit.SetMat(g, DecorKit.EtagereMagique, AutoTiling.Mode.Wall, new Vector2(2f, 0.9f));
            if (g.GetComponent<MagicShelfFX>() == null) g.AddComponent<MagicShelfFX>();
            return;
        }
        bool wall = (n == "Mur_Sud" || n == "Mur_Nord" || n == "Mur_Est" || n == "Mur_Ouest" || n.EndsWith("_Linteau"));
        if (wall) { DecorKit.SetMat(g, DecorKit.Pierre, AutoTiling.Mode.Wall, new Vector2(4f, 4f)); return; }

        if (n.StartsWith("Etagere_") || n.StartsWith("Mur_") || n.StartsWith("Esquive"))
        { DecorKit.SetMat(g, DecorKit.EtagerePleine, AutoTiling.Mode.Wall, new Vector2(2f, 0.9f)); return; }
        if (n.StartsWith("PileLivres") || n.StartsWith("PileHaute") || n.StartsWith("Ilot"))
        { DecorKit.SetMat(g, DecorKit.PileLivres, AutoTiling.Mode.Wall, new Vector2(2f, 1.2f)); return; }
        if (n.StartsWith("Table") || n == "Galerie" || n == "PetiteTable" || n == "Chariot" || n == "Pupitre"
            || n.StartsWith("Haie") || n.StartsWith("PlateformeMobile") || n == "Porte_Archives")
        { DecorKit.SetMat(g, DecorKit.Bois, AutoTiling.Mode.Wall, new Vector2(2f, 2f)); return; }
        if (n == "Encre" || n == "VagueEncre_Depart")
        {
            DecorKit.SetMat(g, DecorKit.Encre);
            if (g.GetComponent<InkSurface>() == null) g.AddComponent<InkSurface>();
            Hazard hz = g.GetComponent<Hazard>();
            if (hz != null)
            {
                SerializedObject so = new SerializedObject(hz);
                so.FindProperty("warning").stringValue = "L'encre est dangereuse ! Saute d'îlot en îlot (les bougies montrent le chemin).";
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return;
        }

        if (n.StartsWith("Page_") || n == "Lettre_V") { DecorKit.SetMat(g, DecorKit.Parchemin); return; }
        if (n == "Cle" || n == "EmplacementPages")     { DecorKit.SetMat(g, DecorKit.Or); return; }
        if (n.StartsWith("LivreBonus"))                { DecorKit.SetMat(g, DecorKit.LivreBonus); return; }
        if (n.StartsWith("GoutteEnergie"))             { DecorKit.SetMat(g, DecorKit.Energie); return; }
        if (n.StartsWith("Coeur"))                     { DecorKit.SetMat(g, DecorKit.CoeurRouge); return; }
        if (n.StartsWith("Checkpoint_"))
        {
            DecorKit.SetMat(g, DecorKit.Rune);
            t.localScale = new Vector3(2.2f, 0.02f, 2.2f);
            return;
        }
        if (n == "Depart" || n.StartsWith("EVT_") || n == "Victor_PositionFin")
            g.GetComponent<MeshRenderer>().enabled = false;   // marqueurs : invisibles
    }

    // Une rangée d'étagères devant chaque segment de mur (sauf autour des fenêtres)
    static void LineWithShelves(Transform room, Transform parent, Vector3 center, float h)
    {
        DecorKit.MeshBuilder wood = new DecorKit.MeshBuilder(), books = new DecorKit.MeshBuilder();
        Transform cols = new GameObject("Collisions").transform;
        cols.SetParent(parent, false);
        bool hall = room.name.StartsWith("S1");
        float shelfH = Mathf.Min(h - 0.4f, hall ? 3.4f : room.name.StartsWith("S3") ? 4.4f : room.name.StartsWith("S5") ? 4.2f : 5.5f);

        foreach (Transform w in room)
        {
            if (!(w.name == "Mur_Sud" || w.name == "Mur_Nord" || w.name == "Mur_Est" || w.name == "Mur_Ouest")) continue;
            Vector3 p = w.position, s = w.lossyScale;
            bool alongX = s.x > s.z;
            float half = 0.25f;
            Vector3 inward, a, b;
            if (alongX)
            {
                inward = center.z > p.z ? Vector3.forward : Vector3.back;
                float z = p.z + inward.z * half;
                a = new Vector3(p.x - s.x / 2 + 0.55f, 0f, z);
                b = new Vector3(p.x + s.x / 2 - 0.55f, 0f, z);
            }
            else
            {
                inward = center.x > p.x ? Vector3.right : Vector3.left;
                float x = p.x + inward.x * half;
                a = new Vector3(x, 0f, p.z - s.z / 2 + 0.55f);
                b = new Vector3(x, 0f, p.z + s.z / 2 - 0.55f);
            }

            // Laisser la place aux vitraux (fenêtre du pupitre : on coupe la rangée en deux)
            if (room.name.StartsWith("S7") && w.name == "Mur_Nord")
            {
                Run(wood, books, parent, cols, a, new Vector3(57.4f, 0, a.z), inward, 0f, shelfH);
                Run(wood, books, parent, cols, new Vector3(62.6f, 0, a.z), b, inward, 0f, shelfH);
                continue;
            }
            Run(wood, books, parent, cols, a, b, inward, 0f, shelfH);

            // Le hall : un 2e étage d'étagères au niveau de la galerie (sauf derrière le grand vitrail)
            if (hall)
            {
                if (w.name == "Mur_Nord")
                {
                    Run(wood, books, parent, cols, a, new Vector3(-3.4f, 0, a.z), inward, 4.0f, 5f);
                    Run(wood, books, parent, cols, new Vector3(3.4f, 0, a.z), b, inward, 4.0f, 5f);
                }
                else Run(wood, books, parent, cols, a, b, inward, 4.0f, 5f);
            }
        }
        DecorKit.FinishShelves(wood, books, parent, room.name);
    }

    const bool UsePackBookcases = false;

    // Une rangée d'étagères : vrais modèles du pack s'il est importé, sinon nos étagères procédurales
    static void Run(DecorKit.MeshBuilder wood, DecorKit.MeshBuilder books, Transform parent, Transform cols,
                    Vector3 a, Vector3 b, Vector3 inward, float baseY, float h)
    {
        // Les bibliothèques du pack sont VIDES : sur les murs, on garde nos étagères remplies de livres.
        // (Pour les essayer quand même : mettre UsePackBookcases à true.)
        if (UsePackBookcases && StylizedKit.Available) StylizedKit.ShelfRun(parent, cols, a, b, inward, baseY, h);
        else DecorKit.ShelfRun(wood, books, cols, a, b, inward, baseY, h);
    }

    // ---------- 1 · Hall « cathédrale » : galeries latérales sur arcades, piliers, grand escalier,
    //            tables de lecture, sphère armillaire, globe, buste, lustre, vitrail encadré ----------
    static void DressHall(Transform decor)
    {
        Transform d = new GameObject("Hall_Accessoires").transform;
        d.SetParent(decor, false);

        DecorKit.Chandelier(d, new Vector3(0f, 8.8f, 9f), 2.4f, 12f);
        DecorKit.Window(d, new Vector3(0f, 8f, 23.7f), Vector3.back, 4.6f, 7.6f, 12f);
        BuildWindowSilhouette(d);
        WindowFrame(d, new Vector3(0f, 8f, 23.6f), 4.6f, 7.6f);

        // --- Tapis jusqu'au pied de l'escalier ---
        GameObject carpet = DecorKit.Prim(PrimitiveType.Cube, "Tapis", d, new Vector3(0f, 0.015f, 6.8f), new Vector3(3f, 0.03f, 11.6f), DecorKit.Tapis);
        DecorKit.SetMat(carpet, DecorKit.Tapis, AutoTiling.Mode.Floor, new Vector2(3f, 6f));

        // --- Grand escalier (16 marches de 25 cm = 4 m : le CharacterController les monte tout seul) ---
        DecorKit.MeshBuilder stone = new DecorKit.MeshBuilder(), red = new DecorKit.MeshBuilder(), wood = new DecorKit.MeshBuilder();
        Transform stairCols = new GameObject("Escalier_Collisions").transform;
        stairCols.SetParent(d, false);
        for (int i = 0; i < 16; i++)
        {
            float top = 0.25f * (i + 1), z0 = 12.6f + 0.4f * i;
            Vector3 c = new Vector3(0f, top / 2f, z0 + 0.2f);
            stone.Box(c, new Vector3(3.4f, top, 0.4f), Quaternion.identity, new Vector2(2f, 2f));
            red.Box(new Vector3(0f, top + 0.012f, z0 + 0.2f), new Vector3(2.2f, 0.025f, 0.42f), Quaternion.identity, new Vector2(2.2f, 0.4f));
            GameObject col = new GameObject("Marche_" + i);
            col.transform.SetParent(stairCols, false);
            col.transform.position = c;
            col.AddComponent<BoxCollider>().size = new Vector3(3.4f, top, 0.4f);
            col.isStatic = true;
        }
        // rampes de l'escalier (balustres + main courante inclinée)
        float slope = Mathf.Atan2(4f, 6.4f) * Mathf.Rad2Deg;
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            for (int i = 0; i < 16; i += 2)
                wood.Box(new Vector3(sgn * 1.6f, 0.25f * (i + 1) + 0.45f, 12.8f + 0.4f * i), new Vector3(0.07f, 0.9f, 0.07f), Quaternion.identity, Vector2.one);
            wood.Box(new Vector3(sgn * 1.6f, 2.95f, 15.8f), new Vector3(0.12f, 0.08f, 7.6f), Quaternion.Euler(-slope, 0f, 0f), new Vector2(2f, 2f));
        }

        // --- Piliers + galeries latérales posées sur des arcades ---
        float[] pillarZ = { 3f, 11f, 16f };
        DecorKit.MeshBuilder arches = new DecorKit.MeshBuilder();
        for (int sgn = -1; sgn <= 1; sgn += 2)
        {
            float x = sgn * 8.4f;
            foreach (float z in pillarZ) Pillar(d, new Vector3(x, 0f, z), 2.4f);
            arches.Box(new Vector3(sgn * 8.85f, 3.8f, 11f), new Vector3(1.8f, 0.4f, 16f), Quaternion.identity, new Vector2(2f, 2f));
            DecorKit.ArchPanel(arches, new Vector3(x, 0, 3f),  new Vector3(x, 0, 11f), 2.6f, 3.6f, 0.85f, 0.5f);
            DecorKit.ArchPanel(arches, new Vector3(x, 0, 11f), new Vector3(x, 0, 16f), 2.6f, 3.6f, 0.75f, 0.5f);
            DecorKit.ArchPanel(arches, new Vector3(x, 0, 16f), new Vector3(x, 0, 19f), 2.6f, 3.6f, 0.6f, 0.5f);
            GameObject slab = new GameObject("GalerieLaterale_Collision");
            slab.transform.SetParent(d, false);
            slab.transform.position = new Vector3(sgn * 8.85f, 3.8f, 11f);
            slab.AddComponent<BoxCollider>().size = new Vector3(1.8f, 0.4f, 16f);
            // balustrade de la galerie latérale
            for (float z = 3.2f; z <= 18.9f; z += 0.6f)
                wood.Box(new Vector3(sgn * 7.98f, 4.45f, z), new Vector3(0.07f, 0.9f, 0.07f), Quaternion.identity, Vector2.one);
            wood.Box(new Vector3(sgn * 7.98f, 4.93f, 11f), new Vector3(0.14f, 0.08f, 16f), Quaternion.identity, new Vector2(2f, 2f));
            // appliques sur les piliers
            foreach (float z in pillarZ)
                DecorKit.Sconce(d, new Vector3(x - sgn * 0.33f, 1.9f, z), new Vector3(-sgn, 0f, 0f), 6f, 1.3f);
        }
        // Piliers et arcades sous la galerie du fond (on laisse le passage de l'escalier libre)
        Pillar(d, new Vector3(-4.6f, 0f, 19.3f), 2.4f);
        Pillar(d, new Vector3(4.6f, 0f, 19.3f), 2.4f);
        DecorKit.ArchPanel(arches, new Vector3(-8.4f, 0, 19.25f), new Vector3(-4.6f, 0, 19.25f), 2.6f, 3.55f, 0.7f, 0.5f);
        DecorKit.ArchPanel(arches, new Vector3(4.6f, 0, 19.25f), new Vector3(8.4f, 0, 19.25f), 2.6f, 3.55f, 0.7f, 0.5f);
        DecorKit.MeshObject("Arcades_Galeries", d, arches, DecorKit.BoisClair, "Hall_Arcades");
        DecorKit.MeshObject("Escalier", d, stone, DecorKit.PierreClaire, "Hall_Escalier");
        DecorKit.MeshObject("Escalier_Tapis", d, red, DecorKit.Tapis, "Hall_EscalierTapis");

        // Balustrade de la galerie du fond, ouverte au-dessus de l'escalier
        for (float x = -9.5f; x <= 9.51f; x += 0.6f)
            if (Mathf.Abs(x) > 1.8f) wood.Box(new Vector3(x, 4.45f, 19.15f), new Vector3(0.07f, 0.9f, 0.07f), Quaternion.identity, Vector2.one);
        wood.Box(new Vector3(-5.65f, 4.93f, 19.15f), new Vector3(7.7f, 0.08f, 0.14f), Quaternion.identity, new Vector2(2f, 2f));
        wood.Box(new Vector3(5.65f, 4.93f, 19.15f), new Vector3(7.7f, 0.08f, 0.14f), Quaternion.identity, new Vector2(2f, 2f));
        DecorKit.MeshObject("Balustrades", d, wood, DecorKit.BoisClair, "Hall_Balustrades");

        // --- Tables de lecture avec chaises, bougies et livres ouverts ---
        for (int sgn = -1; sgn <= 1; sgn += 2)
            ReadingTable(d, new Vector3(sgn * 4.6f, 0f, 6.5f), Vector3.forward, 4.5f);

        // --- Sphère armillaire et globe sur des socles ---
        Armillary(d, new Vector3(-4.6f, 0f, 12.2f));
        if (!StylizedKit.Available)
        {
        GameObject pedestal = DecorKit.Prim(PrimitiveType.Cylinder, "SocleGlobe", d, new Vector3(4.6f, 0.5f, 12.2f), new Vector3(0.5f, 0.5f, 0.5f), DecorKit.BoisClair, null, true);
        DecorKit.Prim(PrimitiveType.Sphere, "Globe", d, new Vector3(4.6f, 1.38f, 12.2f), Vector3.one * 0.75f, DecorKit.Globe, Quaternion.Euler(0, 0, 23f));
        DecorKit.Prim(PrimitiveType.Cylinder, "AxeGlobe", d, new Vector3(4.6f, 1.38f, 12.2f), new Vector3(0.03f, 0.48f, 0.03f), DecorKit.Laiton, Quaternion.Euler(0, 0, 23f));
        }

        // --- Buste sur la galerie, devant le vitrail ---
        DecorKit.Prim(PrimitiveType.Cube, "SocleBuste", d, new Vector3(0f, 4.6f, 22.6f), new Vector3(0.7f, 1.2f, 0.7f), DecorKit.PierreClaire, null, true);
        DecorKit.Prim(PrimitiveType.Cube, "Epaules", d, new Vector3(0f, 5.42f, 22.6f), new Vector3(0.75f, 0.4f, 0.4f), DecorKit.PierreClaire);
        DecorKit.Prim(PrimitiveType.Sphere, "TeteBuste", d, new Vector3(0f, 5.9f, 22.6f), new Vector3(0.38f, 0.48f, 0.42f), DecorKit.PierreClaire);

        // --- Bannières suspendues et chandeliers ---
        foreach (Vector3 p in new[] { new Vector3(-6f, 9f, 6f), new Vector3(6f, 9f, 6f), new Vector3(-6f, 9f, 14f), new Vector3(6f, 9f, 14f) })
        {
            DecorKit.Banner(d, p, Vector3.back);
            DecorKit.Prim(PrimitiveType.Cylinder, "Tringle", d, p + Vector3.up * 1.62f, new Vector3(0.05f, 0.9f, 0.05f), DecorKit.Laiton, Quaternion.Euler(0, 0, 90));
        }
        foreach (Vector3 p in new[] { new Vector3(-2.3f, 0, 12f), new Vector3(2.3f, 0, 12f), new Vector3(-6.2f, 0, 1.4f), new Vector3(6.2f, 0, 1.4f) })
            DecorKit.Candelabra(d, p);
        DecorKit.Candelabra(d, new Vector3(-8.5f, 4f, 22.5f), 1.4f);
        DecorKit.Candelabra(d, new Vector3(8.5f, 4f, 22.5f), 1.4f);
        DecorKit.Candelabra(d, new Vector3(-2.2f, 4f, 20f), 1.4f);
        DecorKit.Candelabra(d, new Vector3(2.2f, 4f, 20f), 1.4f);
        DecorKit.Candle(d, new Vector3(7f, 3f, 15f), false);   // une bougie sur la pile de livres
    }

    // Un pilier en pierre claire : base, fût, chapiteau (avec collision)
    static void Pillar(Transform parent, Vector3 floor, float height)
    {
        Transform p = new GameObject("Pilier").transform;
        p.SetParent(parent, false);
        DecorKit.Prim(PrimitiveType.Cube, "Base", p, floor + Vector3.up * 0.15f, new Vector3(0.9f, 0.3f, 0.9f), DecorKit.PierreClaire);
        GameObject shaft = DecorKit.Prim(PrimitiveType.Cylinder, "Fut", p, floor + Vector3.up * (0.3f + (height - 0.3f) / 2f),
                                         new Vector3(0.62f, (height - 0.3f) / 2f, 0.62f), DecorKit.PierreClaire, null, true);
        shaft.isStatic = true;
        DecorKit.Prim(PrimitiveType.Cube, "Chapiteau", p, floor + Vector3.up * (height + 0.1f), new Vector3(0.85f, 0.2f, 0.85f), DecorKit.PierreClaire);
    }

    // Une table de lecture avec 3 chaises de chaque côté, 2 bougies et des livres ouverts
    static void ReadingTable(Transform parent, Vector3 center, Vector3 along, float length)
    {
        Transform t = new GameObject("TableDeLecture").transform;
        t.SetParent(parent, false);
        GameObject top = DecorKit.Prim(PrimitiveType.Cube, "Plateau", t, center + Vector3.up * 0.78f, new Vector3(1.4f, 0.08f, length), DecorKit.Bois, null, true);
        GameObject legs = DecorKit.Prim(PrimitiveType.Cube, "Pieds", t, center + Vector3.up * 0.37f, new Vector3(1.1f, 0.74f, length - 0.4f), DecorKit.Bois, null, true);
        if (StylizedKit.Available)
        {
            // Deux vraies tables bout à bout + des fauteuils (les blocs gardent la collision)
            top.GetComponent<MeshRenderer>().enabled = false;
            legs.GetComponent<MeshRenderer>().enabled = false;
            for (int k = 0; k < 2; k++)
            {
                float z = center.z - length / 4f + k * length / 2f;
                StylizedKit.Place("P_Table", t, new Vector3(center.x, 0f, z), 90f, new Vector3(length / 2f - 0.05f, 0.82f, 1.4f), false);
                for (int s2 = -1; s2 <= 1; s2 += 2)
                    StylizedKit.Place("P_Armchair", t, new Vector3(center.x + s2 * 1.15f, 0f, z), (s2 < 0 ? 90f : 270f) + StylizedKit.ArmchairYaw, new Vector3(0, 1.05f, 0));
                StylizedKit.Place("P_Book_0" + (k + 2), t, new Vector3(center.x, 0.82f, z + 0.3f), 10f + k * 40f, new Vector3(0, 0.07f, 0));
            }
            DecorKit.Candle(t, new Vector3(center.x, 0.82f, center.z - length / 4f), true, 5f, 1.3f);
            DecorKit.Candle(t, new Vector3(center.x, 0.82f, center.z + length / 4f), true, 5f, 1.3f);
            return;
        }
        for (int i = 0; i < 3; i++)
        {
            float z = center.z - length / 2f + length * (i + 0.5f) / 3f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(center.x + s * 1.05f, 0f, z);
                DecorKit.Prim(PrimitiveType.Cube, "Assise", t, c + Vector3.up * 0.46f, new Vector3(0.48f, 0.08f, 0.48f), DecorKit.Velours);
                DecorKit.Prim(PrimitiveType.Cube, "Pied", t, c + Vector3.up * 0.21f, new Vector3(0.4f, 0.42f, 0.4f), DecorKit.Bois);
                DecorKit.Prim(PrimitiveType.Cube, "Dossier", t, c + new Vector3(s * 0.22f, 0.85f, 0f), new Vector3(0.06f, 0.72f, 0.46f), DecorKit.Velours);
            }
            DecorKit.Prim(PrimitiveType.Cube, "LivreOuvert", t, new Vector3(center.x, 0.835f, z), new Vector3(0.5f, 0.03f, 0.36f), DecorKit.Parchemin, Quaternion.Euler(0, 8f * (i - 1), 0));
        }
        DecorKit.Candle(t, new Vector3(center.x, 0.82f, center.z - length / 4f), true, 5f, 1.3f);
        DecorKit.Candle(t, new Vector3(center.x, 0.82f, center.z + length / 4f), true, 5f, 1.3f);
    }

    // Une sphère armillaire en laiton (3 anneaux) sur un socle
    static void Armillary(Transform parent, Vector3 floor)
    {
        DecorKit.Prim(PrimitiveType.Cylinder, "SocleArmillaire", parent, floor + Vector3.up * 0.5f, new Vector3(0.5f, 0.5f, 0.5f), DecorKit.BoisClair, null, true);
        DecorKit.MeshBuilder rings = new DecorKit.MeshBuilder();
        Vector3 c = floor + Vector3.up * 1.5f;
        rings.Torus(c, Quaternion.identity, 0.45f, 0.025f);
        rings.Torus(c, Quaternion.Euler(90f, 0f, 0f), 0.45f, 0.025f);
        rings.Torus(c, Quaternion.Euler(60f, 0f, 35f), 0.42f, 0.02f);
        rings.Torus(c, Quaternion.Euler(0f, 0f, 90f), 0.47f, 0.02f);
        rings.Box(floor + Vector3.up * 1.1f, new Vector3(0.05f, 0.4f, 0.05f), Quaternion.identity, Vector2.one);
        DecorKit.MeshObject("SphereArmillaire", parent, rings, DecorKit.Laiton, "Hall_Armillaire");
        DecorKit.Prim(PrimitiveType.Sphere, "Centre", parent, c, Vector3.one * 0.12f, DecorKit.Or);
    }

    // Cadre en pierre autour du grand vitrail
    static void WindowFrame(Transform parent, Vector3 center, float w, float h)
    {
        DecorKit.MeshBuilder f = new DecorKit.MeshBuilder();
        f.Box(center + new Vector3(-w / 2f - 0.2f, -h / 2f + (h - w / 2f) / 2f, 0f), new Vector3(0.4f, h - w / 2f, 0.3f), Quaternion.identity, new Vector2(2f, 2f));
        f.Box(center + new Vector3(w / 2f + 0.2f, -h / 2f + (h - w / 2f) / 2f, 0f), new Vector3(0.4f, h - w / 2f, 0.3f), Quaternion.identity, new Vector2(2f, 2f));
        f.Box(center + new Vector3(0f, -h / 2f - 0.15f, 0f), new Vector3(w + 0.8f, 0.3f, 0.4f), Quaternion.identity, new Vector2(2f, 2f));
        // l'arc du haut : 12 petits blocs le long d'un demi-cercle
        Vector3 arcCenter = center + new Vector3(0f, h / 2f - w / 2f, 0f);
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.PI * (i + 0.5f) / 12f;
            Vector3 p = arcCenter + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (w / 2f + 0.2f);
            f.Box(p, new Vector3(0.42f, w * Mathf.PI / 24f + 0.06f, 0.3f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), new Vector2(2f, 2f));
        }
        DecorKit.MeshObject("CadreVitrail", parent, f, DecorKit.PierreClaire, "Hall_CadreVitrail");
    }

    // L'ombre qui passe derrière le grand vitrail (séquence 1)
    static void BuildWindowSilhouette(Transform parent)
    {
        Transform s = new GameObject("OmbreVitrail").transform;
        s.SetParent(parent, false);
        s.position = new Vector3(-4f, 4.4f, 23.725f);
        Vector3 o = s.position;
        DecorKit.Prim(PrimitiveType.Capsule, "Corps", s, o + new Vector3(0, 1.3f, 0), new Vector3(0.95f, 1.3f, 0.01f), DecorKit.Ombre);
        DecorKit.Prim(PrimitiveType.Sphere, "Tete", s, o + new Vector3(0, 2.7f, 0), new Vector3(0.5f, 0.5f, 0.01f), DecorKit.Ombre);
        DecorKit.Prim(PrimitiveType.Cube, "Bec", s, o + new Vector3(0.35f, 2.62f, 0), new Vector3(0.5f, 0.12f, 0.01f), DecorKit.Ombre, Quaternion.Euler(0, 0, -15f));
        DecorKit.Prim(PrimitiveType.Cube, "ChapeauBord", s, o + new Vector3(0, 2.97f, 0), new Vector3(1.1f, 0.06f, 0.01f), DecorKit.Ombre);
        DecorKit.Prim(PrimitiveType.Cube, "ChapeauHaut", s, o + new Vector3(0, 3.15f, 0), new Vector3(0.5f, 0.32f, 0.01f), DecorKit.Ombre);
        DecorKit.Prim(PrimitiveType.Sphere, "Lanterne", s, o + new Vector3(0.55f, 1.55f, 0), new Vector3(0.22f, 0.3f, 0.01f), DecorKit.OmbreLanterne);
        s.gameObject.SetActive(false);
    }

    static void DressArchives(Transform decor)
    {
        Transform d = new GameObject("Archives_Accessoires").transform;
        d.SetParent(decor, false);
        DecorKit.Window(d, new Vector3(16.27f, 6.25f, 30f), Vector3.right, 2f, 3.3f, 9f);
        foreach (var (pos, inward) in new[] {
            (new Vector3(16.3f, 5f, 22f), Vector3.right), (new Vector3(16.3f, 5f, 37f), Vector3.right),
            (new Vector3(43.7f, 5f, 21f), Vector3.left),  (new Vector3(43.7f, 5f, 28f), Vector3.left),
            (new Vector3(43.7f, 5f, 38f), Vector3.left),  (new Vector3(25f, 5f, 39.7f), Vector3.back),
            (new Vector3(35f, 5f, 39.7f), Vector3.back) })
            DecorKit.Sconce(d, pos, inward, 7f, 1.5f);
        DecorKit.Candle(d, new Vector3(18.5f, 3f, 36.6f), true, 4f, 1.2f);   // près de la page 2
        // Une bougie sur chaque îlot : la lumière chaude montre où l'on peut se poser (chaud = sûr)
        foreach (Vector3 p in new[] { new Vector3(29.4f, 0.6f, 21f), new Vector3(23.9f, 0.6f, 26.2f), new Vector3(21.9f, 0.6f, 31.7f),
                                      new Vector3(34.4f, 0.6f, 26.2f), new Vector3(42.9f, 0.6f, 31.2f) })
            DecorKit.Candle(d, p, true, 4.5f, 1.5f);
    }

    static void DressSecretRoom(Transform decor)
    {
        Transform d = new GameObject("ChambreSecrete_Accessoires").transform;
        d.SetParent(decor, false);
        DecorKit.Candle(d, new Vector3(30.5f, 0.8f, 4.2f), true, 6f, 1.8f);
    }

    static void DressReadingRoom(Transform decor)
    {
        Transform d = new GameObject("Lecture_Accessoires").transform;
        d.SetParent(decor, false);
        if (StylizedKit.Available)   // les blocs « Table_ » deviennent de vraies tables
        {
            Transform room = decor.parent.Find("S5_SalleDeLecture");
            if (room != null)
                foreach (Transform b in room)
                    if (b.name.StartsWith("Table_")) StylizedKit.ReplaceTable(b, d);
        }
        DecorKit.Window(d, new Vector3(83.73f, 6.7f, 60f), Vector3.left, 2.6f, 4.3f, 10f);
        foreach (Vector3 t in new[] { new Vector3(58, 0.8f, 55), new Vector3(70, 0.8f, 55), new Vector3(76, 0.8f, 60),
                                      new Vector3(58, 0.8f, 62), new Vector3(66, 0.8f, 63), new Vector3(74, 0.8f, 67) })
        {
            DecorKit.Candle(d, t, true, 4.5f, 1.1f);
            DecorKit.Prim(PrimitiveType.Cube, "LivreOuvert", d, t + new Vector3(0.6f, 0.02f, 0f), new Vector3(0.5f, 0.03f, 0.36f), DecorKit.Parchemin);
            if (StylizedKit.Available)
            {
                StylizedKit.Place("P_Armchair", d, new Vector3(t.x - 0.6f, 0f, t.z - 1.1f), 0f + StylizedKit.ArmchairYaw, new Vector3(0, 1.05f, 0));
                StylizedKit.Place("P_Armchair", d, new Vector3(t.x + 0.6f, 0f, t.z + 1.1f), 180f + StylizedKit.ArmchairYaw, new Vector3(0, 1.05f, 0));
                continue;
            }
            for (int s = -1; s <= 1; s += 2)   // deux chaises de velours
            {
                Vector3 c = new Vector3(t.x + s * 0.6f, 0f, t.z + s * 1.05f);
                DecorKit.Prim(PrimitiveType.Cube, "Assise", d, c + Vector3.up * 0.46f, new Vector3(0.48f, 0.08f, 0.48f), DecorKit.Velours);
                DecorKit.Prim(PrimitiveType.Cube, "Dossier", d, c + new Vector3(0f, 0.85f, s * 0.22f), new Vector3(0.46f, 0.72f, 0.06f), DecorKit.Velours);
                DecorKit.Prim(PrimitiveType.Cube, "Pied", d, c + Vector3.up * 0.21f, new Vector3(0.4f, 0.42f, 0.4f), DecorKit.Bois);
            }
        }
    }

    static void DressChase(Transform decor)
    {
        Transform d = new GameObject("Poursuite_Accessoires").transform;
        d.SetParent(decor, false);
        for (int i = 0; i < 6; i++)
        {
            bool left = i % 2 == 0;
            DecorKit.Sconce(d, new Vector3(left ? 58.3f : 61.7f, 3.2f, 79f + i * 9f), left ? Vector3.right : Vector3.left, 7f, 1.6f);
        }
        // Les étagères qui tombent derrière Plume pendant la poursuite
        CreateFallingShelf(d, "EtagereQuiTombe_1", 98f);
        CreateFallingShelf(d, "EtagereQuiTombe_2", 113f);
    }

    static Transform CreateFallingShelf(Transform parent, string name, float z)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.position = new Vector3(58.3f, 0f, z);
        GameObject slab = DecorKit.Prim(PrimitiveType.Cube, "Etagere", pivot, new Vector3(58.55f, 2.5f, z), new Vector3(0.45f, 5f, 2f), DecorKit.EtagerePleine);
        DecorKit.SetMat(slab, DecorKit.EtagerePleine, AutoTiling.Mode.Wall, new Vector2(2f, 0.9f));
        return pivot;
    }

    static void DressDesk(Transform decor)
    {
        Transform d = new GameObject("Pupitre_Accessoires").transform;
        d.SetParent(decor, false);
        DecorKit.Window(d, new Vector3(60f, 4.6f, 145.73f), Vector3.back, 3.3f, 5.5f, 8f);
        DecorKit.Candle(d, new Vector3(59.2f, 1.2f, 141f), true, 6f, 2f);
        DecorKit.Candelabra(d, new Vector3(55f, 0f, 141f));
        DecorKit.Candelabra(d, new Vector3(65f, 0f, 141f));
        DecorKit.Prim(PrimitiveType.Cube, "LivreOuvert_G", d, new Vector3(59.85f, 1.23f, 141f), new Vector3(0.32f, 0.03f, 0.45f), DecorKit.Parchemin, Quaternion.Euler(0, 0, 6));
        DecorKit.Prim(PrimitiveType.Cube, "LivreOuvert_D", d, new Vector3(60.17f, 1.23f, 141f), new Vector3(0.32f, 0.03f, 0.45f), DecorKit.Parchemin, Quaternion.Euler(0, 0, -6));
        DecorKit.Prim(PrimitiveType.Cylinder, "Encrier", d, new Vector3(60.7f, 1.27f, 140.8f), new Vector3(0.1f, 0.07f, 0.1f), DecorKit.Encre);
    }

    // =========================================================================
    //  2. ATMOSPHÈRE
    // =========================================================================
    static void SetupAtmosphere(Transform greybox)
    {
        Light moon = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { moon = l; break; }
        Camera cam = Camera.main;
        Volume volume = Object.FindAnyObjectByType<Volume>();
        DecorKit.Atmosphere(moon, cam, volume);

        // La salle sans lumière (séquence 4)
        GameObject old = GameObject.Find("ZoneSombre");
        if (old != null) Object.DestroyImmediate(old);
        GameObject zone = new GameObject("ZoneSombre");
        zone.transform.SetParent(greybox, false);
        zone.transform.position = new Vector3(60f, 3f, 34f);
        BoxCollider bc = zone.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(24f, 6f, 20f);
        DarknessZone dz = zone.AddComponent<DarknessZone>();
        SerializedObject so = new SerializedObject(dz);
        so.FindProperty("moon").objectReferenceValue = moon;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =========================================================================
    //  3. PLUME : une lueur un peu plus forte pour une bibliothèque plus sombre
    // =========================================================================
    static void SetupPlume(GameObject plume)
    {
        Transform l = plume.transform.Find("Visuel/Lumiere");
        if (l != null)
        {
            Light light = l.GetComponent<Light>();
            light.range = 5f;
            light.intensity = 1.6f;
        }
        if (PrefabUtility.IsPartOfPrefabInstance(plume))
            PrefabUtility.ApplyPrefabInstance(plume, InteractionMode.AutomatedAction);
    }

    // La caméra de poursuite (filme Plume de face) — créée si elle n'existe pas encore
    static void EnsureChaseCamera(GameObject plume)
    {
        GameObject go = GameObject.Find("CM_Poursuite");
        if (go == null)
        {
            go = new GameObject("CM_Poursuite");
            CinemachineCamera cm = go.AddComponent<CinemachineCamera>();
            cm.Target.TrackingTarget = plume.transform;
            cm.Priority = 20;
            CinemachineFollow follow = go.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 2.5f, 7f);
            TrackerSettings ts = follow.TrackerSettings;
            ts.BindingMode = BindingMode.WorldSpace;
            ts.PositionDamping = new Vector3(0.5f, 0.5f, 0.5f);
            follow.TrackerSettings = ts;
            go.AddComponent<CinemachineRotationComposer>().TargetOffset = new Vector3(0f, 1.2f, 0f);
        }
        ChaseSequence chase = Object.FindAnyObjectByType<ChaseSequence>();
        if (chase != null)
        {
            SerializedObject so = new SerializedObject(chase);
            so.FindProperty("chaseCamera").objectReferenceValue = go;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // =========================================================================
    //  4. SYSTÈMES (interface, son, pause, histoire) ET ÉVÉNEMENTS
    // =========================================================================
    static void SetupSystemsAndStory(Transform greybox)
    {
        GameObject systems = GameObject.Find("Systemes");
        if (systems == null) systems = new GameObject("Systemes");
        if (systems.GetComponent<GameState>() == null) systems.AddComponent<GameState>();
        if (systems.GetComponent<AudioManager>() == null) systems.AddComponent<AudioManager>();
        if (systems.GetComponent<HUD>() == null) systems.AddComponent<HUD>();
        if (systems.GetComponent<PauseMenu>() == null) systems.AddComponent<PauseMenu>();
        StoryManager story = systems.GetComponent<StoryManager>();
        if (story == null) story = systems.AddComponent<StoryManager>();
        CursorLocker locker = systems.GetComponent<CursorLocker>();
        if (locker != null) Object.DestroyImmediate(locker);   // la pause gère maintenant la souris

        // Les zones d'histoire
        Transform hall = greybox.Find("S1_HallEndormi");
        Transform oldTrig = hall != null ? hall.Find("Declencheur_Vitrail") : null;
        if (oldTrig != null) Object.DestroyImmediate(oldTrig.gameObject);
        GameObject w = new GameObject("Declencheur_Vitrail");
        w.transform.SetParent(hall, false);
        w.transform.position = new Vector3(6.5f, 1.5f, 11f);
        w.AddComponent<BoxCollider>().size = new Vector3(5f, 3f, 6f);
        SetTrigger(w.AddComponent<StoryTrigger>(), StoryEventType.WindowShadow, null);

        foreach (Transform t in greybox.GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "EVT_Horloge_23h30":  MakeTrigger(t, StoryEventType.Clock2330, new Vector3(1, 1, 15), Vector3.zero, null); break;
                case "EVT_PasLourds":      MakeTrigger(t, StoryEventType.Footsteps, new Vector3(1, 1, 15), Vector3.zero, null); break;
                case "EVT_Revelation":     MakeTrigger(t, StoryEventType.Ending,    new Vector3(1, 1, 15), Vector3.zero, null); break;
                case "EVT_EtagereTombe_1": MakeTrigger(t, StoryEventType.FallingShelf, new Vector3(1, 30, 2), new Vector3(0, -15, 0), FindDeep(greybox, "EtagereQuiTombe_1")); break;
                case "EVT_EtagereTombe_2": MakeTrigger(t, StoryEventType.FallingShelf, new Vector3(1, 30, 2), new Vector3(0, -15, 0), FindDeep(greybox, "EtagereQuiTombe_2")); break;
            }
        }

        // Points de la révélation
        Transform desk = greybox.Find("S7_LePupitre");
        Transform plumeEnd = MakePoint(desk, "PointFin_Plume", new Vector3(60f, 0.05f, 138.6f));
        Transform victorEnd = MakePoint(desk, "PointFin_Victor", new Vector3(60f, 0f, 134.4f));

        GameObject chaseCam = null;
        ChaseSequence chase = Object.FindAnyObjectByType<ChaseSequence>();
        if (chase != null)
            chaseCam = new SerializedObject(chase).FindProperty("chaseCamera").objectReferenceValue as GameObject;

        SerializedObject so = new SerializedObject(story);
        so.FindProperty("windowSilhouette").objectReferenceValue = FindDeep(greybox, "OmbreVitrail");
        so.FindProperty("chaseCamera").objectReferenceValue = chaseCam;
        so.FindProperty("plumeEndPoint").objectReferenceValue = plumeEnd;
        so.FindProperty("victorEndPoint").objectReferenceValue = victorEnd;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MakeTrigger(Transform t, StoryEventType type, Vector3 size, Vector3 center, Transform target)
    {
        BoxCollider bc = t.GetComponent<BoxCollider>();
        if (bc == null) bc = t.gameObject.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = size;
        bc.center = center;
        StoryTrigger st = t.GetComponent<StoryTrigger>();
        if (st == null) st = t.gameObject.AddComponent<StoryTrigger>();
        SetTrigger(st, type, target);
        MeshRenderer r = t.GetComponent<MeshRenderer>();
        if (r != null) r.enabled = false;
    }

    static void SetTrigger(StoryTrigger st, StoryEventType type, Transform target)
    {
        SerializedObject so = new SerializedObject(st);
        so.FindProperty("eventType").enumValueIndex = (int)type;
        so.FindProperty("target").objectReferenceValue = target;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform MakePoint(Transform parent, string name, Vector3 pos)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = pos;
        t.rotation = Quaternion.identity;
        return t;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
