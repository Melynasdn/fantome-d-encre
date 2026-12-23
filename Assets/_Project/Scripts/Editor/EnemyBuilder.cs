// ============================================================================
//  EnemyBuilder.cs  —  OUTIL D'ÉDITEUR (étape 7)
//  1) Construit les modèles des ennemis et les enregistre en PREFABS
//  2) Les place dans la greybox à la place des post-it rouges
//  Menu : Fantôme d'Encre > Créer les ennemis (étape 7)
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class EnemyBuilder
{
    const string MatFolder = "Assets/_Project/Art/Materials/Enemies";
    const string PrefabFolder = "Assets/_Project/Prefabs/Enemies";

    [MenuItem("Fantôme d'Encre/Créer les ennemis (étape 7)")]
    static void Build()
    {
        EnsureFolder(MatFolder);
        EnsureFolder(PrefabFolder);

        Material ink      = Mat("M_Encre",              "#080D19", 0.92f, 0f);
        Material eyeWhite = Mat("M_Ennemi_YeuxBlancs",  "#F2F6FF", 0.5f,  1.5f);
        Material pupil    = Mat("M_Ennemi_Pupilles",    "#080D19", 0.9f,  0f);
        Material cover    = Mat("M_BookBat_Couverture", "#AA283C", 0.35f, 0f);
        Material pages    = Mat("M_BookBat_Pages",      "#F2E8D0", 0.2f,  0f);
        Material eyeGold  = Mat("M_BookBat_Yeux",       "#FFD060", 0.5f,  3f);

        int wallMask = LayerMask.GetMask("Default", "PhaseWall");

        GameObject blobPrefab = BuildInkBlob(ink, eyeWhite, pupil, wallMask);
        GameObject batPrefab  = BuildBookBat(cover, pages, eyeGold, wallMask);
        PlaceInGreybox(blobPrefab, batPrefab);
    }

    // ---------------- La tache d'encre : un corps luisant, deux flaques, de grands yeux ----------------
    static GameObject BuildInkBlob(Material ink, Material eyeWhite, Material pupil, int wallMask)
    {
        GameObject root = new GameObject("InkBlob");
        Transform v = Child("Visuel", root.transform);

        Shape(PrimitiveType.Sphere, "Corps",    v, new Vector3(0, 0.3f, 0),         new Vector3(0.9f, 0.6f, 0.9f),   ink);
        Shape(PrimitiveType.Sphere, "Flaque_1", v, new Vector3(0.3f, 0.1f, -0.2f),  new Vector3(0.35f, 0.2f, 0.35f), ink);
        Shape(PrimitiveType.Sphere, "Flaque_2", v, new Vector3(-0.28f, 0.08f, 0.1f),new Vector3(0.3f, 0.16f, 0.3f),  ink);
        for (int side = -1; side <= 1; side += 2)
        {
            string s = side < 0 ? "G" : "D";
            Shape(PrimitiveType.Sphere, "Oeil_" + s,    v, new Vector3(side * 0.15f, 0.42f, 0.37f), new Vector3(0.16f, 0.2f, 0.08f), eyeWhite);
            Shape(PrimitiveType.Sphere, "Pupille_" + s, v, new Vector3(side * 0.15f, 0.42f, 0.41f), new Vector3(0.07f, 0.1f, 0.04f), pupil);
        }

        Hazard hazard = root.AddComponent<Hazard>();
        SetHazard(hazard, knockback: true, respawnToSafe: false);
        InkBlob blob = root.AddComponent<InkBlob>();
        SerializedObject so = new SerializedObject(blob);
        so.FindProperty("obstacleMask").intValue = wallMask;
        so.ApplyModifiedPropertiesWithoutUndo();

        return SavePrefab(root, PrefabFolder + "/InkBlob.prefab");
    }

    // ---------------- Le livre-chauve-souris : un dos, deux couvertures-ailes, des yeux dorés ----------------
    static GameObject BuildBookBat(Material cover, Material pages, Material eyeGold, int wallMask)
    {
        GameObject root = new GameObject("BookBat");
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;              // mouvement fluide à l'écran
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;      // ne traverse pas les murs fins
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.radius = 0.3f;

        Transform v = Child("Visuel", root.transform);
        Shape(PrimitiveType.Cube, "Dos", v, Vector3.zero, new Vector3(0.16f, 0.5f, 0.1f), cover);
        Shape(PrimitiveType.Sphere, "Oeil_G", v, new Vector3(-0.04f, 0.1f, 0.055f), Vector3.one * 0.07f, eyeGold);
        Shape(PrimitiveType.Sphere, "Oeil_D", v, new Vector3( 0.04f, 0.1f, 0.055f), Vector3.one * 0.07f, eyeGold);

        for (int side = -1; side <= 1; side += 2)
        {
            Transform wing = Child(side < 0 ? "Aile_G" : "Aile_D", v);    // pivot = la charnière du livre
            wing.localPosition = new Vector3(side * 0.08f, 0f, 0f);
            Shape(PrimitiveType.Cube, "Couverture", wing, new Vector3(side * 0.19f, 0f, 0f),      new Vector3(0.36f, 0.5f, 0.03f),  cover);
            Shape(PrimitiveType.Cube, "Pages",      wing, new Vector3(side * 0.18f, 0f, -0.025f), new Vector3(0.32f, 0.44f, 0.03f), pages);
        }

        Hazard hazard = root.AddComponent<Hazard>();
        SetHazard(hazard, knockback: true, respawnToSafe: false);
        BookBat bat = root.AddComponent<BookBat>();
        SerializedObject so = new SerializedObject(bat);
        so.FindProperty("wallMask").intValue = wallMask;
        so.ApplyModifiedPropertiesWithoutUndo();

        return SavePrefab(root, PrefabFolder + "/BookBat.prefab");
    }

    // ---------------- Remplacer les post-it rouges par les vrais ennemis ----------------
    static void PlaceInGreybox(GameObject blobPrefab, GameObject batPrefab)
    {
        GameObject greybox = GameObject.Find("Greybox");
        if (greybox == null) { Debug.LogWarning("Pas de Greybox : prefabs créés, mais rien n'a été placé."); return; }

        Transform old = greybox.transform.Find("Ennemis");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        Transform container = new GameObject("Ennemis").transform;
        container.SetParent(greybox.transform, false);
        Undo.RegisterCreatedObjectUndo(container.gameObject, "Ennemis");

        Physics.SyncTransforms();   // pour que les rayons « voient » bien la greybox dans l'éditeur
        List<Transform> markers = new List<Transform>();
        foreach (Transform t in greybox.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("InkBlob_") || t.name.StartsWith("BookBat_")) markers.Add(t);

        int blobs = 0, bats = 0;
        foreach (Transform m in markers)
        {
            bool isBlob = m.name.StartsWith("InkBlob_");
            GameObject e = (GameObject)PrefabUtility.InstantiatePrefab(isBlob ? blobPrefab : batPrefab, container);
            e.name = "ENN_" + m.name;

            if (isBlob)
            {
                // Poser la tache SUR le sol qui est sous le post-it
                Vector3 pos = m.position;
                if (Physics.Raycast(m.position, Vector3.down, out RaycastHit hit, 5f, LayerMask.GetMask("Default")))
                    pos = hit.point;
                e.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f));   // patrouille selon X
                blobs++;
            }
            else
            {
                // Les chauves-souris à 3 m : sous le haut des murs (4 m), pour que les murs les bloquent
                Vector3 pos = m.position;
                pos.y = Mathf.Min(pos.y, 3f);
                e.transform.position = pos;
                bats++;
            }
            m.gameObject.SetActive(false);   // on cache le post-it (on ne le supprime pas)
        }

        EditorSceneManager.MarkSceneDirty(greybox.scene);
        Debug.Log("👾 Ennemis placés : " + blobs + " Ink Blobs, " + bats + " Book Bats.");
    }

    // =========================================================================
    //  OUTILS
    // =========================================================================
    static void SetHazard(Hazard hazard, bool knockback, bool respawnToSafe)
    {
        SerializedObject so = new SerializedObject(hazard);
        so.FindProperty("knockback").boolValue = knockback;
        so.FindProperty("respawnToSafe").boolValue = respawnToSafe;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);   // on supprime le brouillon de la scène
        return prefab;
    }

    static Transform Child(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());   // décoratif : pas de collision
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Material Mat(string name, string hex, float smoothness, float emission)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString(hex, out Color c);
        m.color = c;
        m.SetFloat("_Smoothness", smoothness);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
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
