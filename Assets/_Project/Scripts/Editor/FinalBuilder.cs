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
                DecorKit.ShelfRun(wood, books, cols, a, new Vector3(57.4f, 0, a.z), inward, 0f, shelfH);
                DecorKit.ShelfRun(wood, books, cols, new Vector3(62.6f, 0, a.z), b, inward, 0f, shelfH);
                continue;
            }
            DecorKit.ShelfRun(wood, books, cols, a, b, inward, 0f, shelfH);

            // Le hall : un 2e étage d'étagères au niveau de la galerie (sauf derrière le grand vitrail)
            if (hall)
            {
                if (w.name == "Mur_Nord")
                {
                    DecorKit.ShelfRun(wood, books, cols, a, new Vector3(-3.4f, 0, a.z), inward, 4.0f, 5f);
                    DecorKit.ShelfRun(wood, books, cols, new Vector3(3.4f, 0, a.z), b, inward, 4.0f, 5f);
                }
                else DecorKit.ShelfRun(wood, books, cols, a, b, inward, 4.0f, 5f);
            }
        }
        DecorKit.FinishShelves(wood, books, parent, room.name);
    }

    // ---------- 1 · Hall : lustre, grand vitrail avec l'ombre, tapis, bannières, chandeliers, rambarde ----------
    static void DressHall(Transform decor)
    {
        Transform d = new GameObject("Hall_Accessoires").transform;
        d.SetParent(decor, false);

        DecorKit.Chandelier(d, new Vector3(0f, 8.8f, 9f), 2.2f, 12f);
        DecorKit.Window(d, new Vector3(0f, 8f, 23.7f), Vector3.back, 4.6f, 7.6f, 12f);
        BuildWindowSilhouette(d);

        GameObject carpet = DecorKit.Prim(PrimitiveType.Cube, "Tapis", d, new Vector3(0f, 0.015f, 9.5f), new Vector3(3f, 0.03f, 17f), DecorKit.Tapis);
        DecorKit.SetMat(carpet, DecorKit.Tapis, AutoTiling.Mode.Floor, new Vector2(3f, 6f));

        // Bannières suspendues au plafond, face à l'entrée
        foreach (Vector3 p in new[] { new Vector3(-6f, 9f, 6f), new Vector3(6f, 9f, 6f), new Vector3(-6f, 9f, 14f), new Vector3(6f, 9f, 14f) })
        {
            DecorKit.Banner(d, p, Vector3.back);
            DecorKit.Prim(PrimitiveType.Cylinder, "Tringle", d, p + Vector3.up * 1.62f, new Vector3(0.05f, 0.9f, 0.05f), DecorKit.Laiton, Quaternion.Euler(0, 0, 90));
        }

        foreach (Vector3 p in new[] { new Vector3(-8.3f, 0, 2.5f), new Vector3(8.3f, 0, 2.5f), new Vector3(-8.3f, 0, 13f), new Vector3(4.5f, 0, 18f) })
            DecorKit.Candelabra(d, p);
        DecorKit.Candelabra(d, new Vector3(-8.5f, 4f, 22.5f), 1.4f);
        DecorKit.Candelabra(d, new Vector3(8.5f, 4f, 22.5f), 1.4f);

        // Rambarde de la galerie
        for (float x = -9.5f; x <= 9.51f; x += 1f)
            DecorKit.Prim(PrimitiveType.Cylinder, "Barreau", d, new Vector3(x, 4.5f, 19.15f), new Vector3(0.07f, 0.5f, 0.07f), DecorKit.Bois);
        DecorKit.Prim(PrimitiveType.Cube, "MainCourante", d, new Vector3(0f, 5.02f, 19.15f), new Vector3(19.2f, 0.08f, 0.14f), DecorKit.Bois);
        DecorKit.Candle(d, new Vector3(7f, 3f, 15f), false);   // une bougie sur la pile de livres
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
        DecorKit.Window(d, new Vector3(83.73f, 6.7f, 60f), Vector3.left, 2.6f, 4.3f, 10f);
        foreach (Vector3 t in new[] { new Vector3(58, 0.8f, 55), new Vector3(70, 0.8f, 55), new Vector3(76, 0.8f, 60),
                                      new Vector3(58, 0.8f, 62), new Vector3(66, 0.8f, 63), new Vector3(74, 0.8f, 67) })
            DecorKit.Candle(d, t, true, 4.5f, 1.1f);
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
