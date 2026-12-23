// ============================================================================
//  LibrarianBuilder.cs  —  OUTIL D'ÉDITEUR (étape 8)
//  1) Construit la silhouette du Bibliothécaire (médecin de peste : chapeau, masque à bec,
//     long manteau, lanterne) et l'enregistre en prefab.
//  2) Le place dans la salle de lecture avec son chemin de ronde.
//  3) Installe la séquence de poursuite dans le couloir.
//  Menu : Fantôme d'Encre > Créer le Bibliothécaire (étape 8)
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class LibrarianBuilder
{
    const string MatFolder = "Assets/_Project/Art/Materials/Enemies";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Bibliothecaire.prefab";

    [MenuItem("Fantôme d'Encre/Créer le Bibliothécaire (étape 8)")]
    static void Build()
    {
        GameObject greybox = GameObject.Find("Greybox");
        if (greybox == null) { EditorUtility.DisplayDialog("Pas de Greybox", "Construis d'abord la greybox.", "OK"); return; }
        EnsureFolder(MatFolder);
        EnsureFolder("Assets/_Project/Prefabs/Enemies");

        Material coat    = Mat("M_Biblio_Manteau",  "#1A1822", 0.3f, 0f);
        Material hat     = Mat("M_Biblio_Chapeau",  "#121016", 0.2f, 0f);
        Material mask    = Mat("M_Biblio_Masque",   "#3A2E2A", 0.6f, 0f);
        Material glow    = Mat("M_Biblio_Lanterne", "#CFE3FF", 0.5f, 4f);
        int wallMask = LayerMask.GetMask("Default", "PhaseWall");

        GameObject prefab = BuildPrefab(coat, hat, mask, glow, wallMask);

        // ---------- Placer dans la salle de lecture ----------
        Transform room = greybox.transform.Find("S5_SalleDeLecture");
        Transform path = room != null ? room.Find("CheminDeRonde") : null;
        if (room == null || path == null) { Debug.LogError("Salle de lecture ou CheminDeRonde introuvable."); return; }

        Transform oldInstance = room.Find("ENN_Bibliothecaire");
        if (oldInstance != null) Undo.DestroyObjectImmediate(oldInstance.gameObject);
        Transform marker = room.Find("Bibliothecaire");
        if (marker != null) marker.gameObject.SetActive(false);

        GameObject librarianObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, room);
        librarianObj.name = "ENN_Bibliothecaire";
        Vector3 start = path.GetChild(0).position;
        start.y = 0f;
        librarianObj.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.right));
        Undo.RegisterCreatedObjectUndo(librarianObj, "Bibliothécaire");

        Librarian librarian = librarianObj.GetComponent<Librarian>();
        SerializedObject so = new SerializedObject(librarian);
        SerializedProperty wp = so.FindProperty("waypoints");
        wp.arraySize = path.childCount;
        for (int i = 0; i < path.childCount; i++) wp.GetArrayElementAtIndex(i).objectReferenceValue = path.GetChild(i);
        so.ApplyModifiedProperties();
        foreach (Renderer r in path.GetComponentsInChildren<Renderer>()) r.enabled = false;   // cacher les points

        // ---------- La séquence de poursuite ----------
        GameObject oldChase = GameObject.Find("SequencePoursuite");
        if (oldChase != null) Undo.DestroyObjectImmediate(oldChase);

        GameObject chase = new GameObject("SequencePoursuite");
        chase.transform.SetParent(greybox.transform, false);
        chase.transform.position = new Vector3(60f, 1.5f, 74f);
        BoxCollider box = chase.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(4f, 3f, 1.5f);
        ChaseSequence seq = chase.AddComponent<ChaseSequence>();
        Undo.RegisterCreatedObjectUndo(chase, "Poursuite");

        Transform wave = FindDeep(greybox.transform, "VagueEncre_Depart");
        GameObject cam = GameObject.Find("CM_Poursuite");
        SerializedObject cso = new SerializedObject(seq);
        cso.FindProperty("inkWave").objectReferenceValue = wave;
        cso.FindProperty("librarian").objectReferenceValue = librarian;
        cso.FindProperty("chaseCamera").objectReferenceValue = cam;
        cso.ApplyModifiedProperties();
        if (wave != null) wave.localScale = new Vector3(4.5f, 7f, 1.5f);   // une vague un peu plus épaisse

        if (cam == null)
            Debug.LogWarning("CM_Poursuite introuvable : crée la caméra de poursuite, puis relance ce menu (ou glisse-la dans SequencePoursuite).");

        EditorSceneManager.MarkSceneDirty(greybox.scene);
        Selection.activeGameObject = librarianObj;
        Debug.Log("🏮 Bibliothécaire installé (ronde de " + path.childCount + " points) + séquence de poursuite.");
    }

    // ---------------- La silhouette (environ 3,2 m avec le chapeau) ----------------
    static GameObject BuildPrefab(Material coat, Material hat, Material mask, Material glow, int wallMask)
    {
        GameObject root = new GameObject("Bibliothecaire");
        Transform v = Child("Visuel", root.transform, Vector3.zero);

        Shape(PrimitiveType.Capsule,  "Manteau",       v, new Vector3(0, 1.3f, 0),     new Vector3(0.95f, 1.3f, 0.75f), Vector3.zero, coat);
        Shape(PrimitiveType.Cylinder, "BasDuManteau",  v, new Vector3(0, 0.35f, 0),    new Vector3(1.2f, 0.35f, 1f),    Vector3.zero, coat);
        Shape(PrimitiveType.Sphere,   "Tete",          v, new Vector3(0, 2.72f, 0),    new Vector3(0.5f, 0.5f, 0.5f),   Vector3.zero, mask);
        Shape(PrimitiveType.Capsule,  "Bec",           v, new Vector3(0, 2.62f, 0.38f),new Vector3(0.16f, 0.3f, 0.16f), new Vector3(70, 0, 0), mask);
        Shape(PrimitiveType.Cylinder, "Chapeau_Bord",  v, new Vector3(0, 2.97f, 0),    new Vector3(1f, 0.02f, 1f),      Vector3.zero, hat);
        Shape(PrimitiveType.Cylinder, "Chapeau_Haut",  v, new Vector3(0, 3.13f, 0),    new Vector3(0.45f, 0.15f, 0.45f),Vector3.zero, hat);
        Shape(PrimitiveType.Sphere,   "Oeil_G",        v, new Vector3(-0.1f, 2.78f, 0.21f), Vector3.one * 0.07f, Vector3.zero, glow);
        Shape(PrimitiveType.Sphere,   "Oeil_D",        v, new Vector3( 0.1f, 2.78f, 0.21f), Vector3.one * 0.07f, Vector3.zero, glow);
        Shape(PrimitiveType.Capsule,  "Bras",          v, new Vector3(0.42f, 1.85f, 0.3f), new Vector3(0.16f, 0.4f, 0.16f), new Vector3(60, 0, 0), coat);

        // La lanterne : un petit cube lumineux + une lumière ponctuelle + le SPOT de détection
        Transform lanternRoot = Child("Lanterne", v, new Vector3(0.45f, 1.55f, 0.75f));
        Shape(PrimitiveType.Cube, "Verre", lanternRoot, Vector3.zero, new Vector3(0.18f, 0.25f, 0.18f), Vector3.zero, glow);
        Light halo = lanternRoot.gameObject.AddComponent<Light>();
        halo.type = LightType.Point;
        halo.color = new Color(0.81f, 0.89f, 1f);
        halo.range = 3f;
        halo.intensity = 1.5f;

        Transform spotObj = Child("Spot", lanternRoot, Vector3.zero);
        spotObj.localRotation = Quaternion.Euler(18f, 0f, 0f);   // légèrement vers le sol
        Light spot = spotObj.gameObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.intensity = 8f;
        spot.shadows = LightShadows.Soft;   // les meubles projettent une ombre = cachettes VISIBLES

        Librarian lib = root.AddComponent<Librarian>();
        SerializedObject so = new SerializedObject(lib);
        so.FindProperty("lantern").objectReferenceValue = spot;
        so.FindProperty("wallMask").intValue = wallMask;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // =========================================================================
    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static Transform Child(string name, Transform parent, Vector3 localPos)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    static void Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(euler);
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
