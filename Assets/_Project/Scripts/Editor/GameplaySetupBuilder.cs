// ============================================================================
//  GameplaySetupBuilder.cs  —  OUTIL D'ÉDITEUR (étape 6)
//  Transforme les « post-it » de la greybox en vrais objets de gameplay :
//  pages, clé, énergie, cœur, livres bonus, encre dangereuse, porte verrouillée, checkpoints.
//  À relancer après chaque « Construire la Greybox ».
//  Menu : Fantôme d'Encre > Activer le gameplay (étape 6)
// ============================================================================
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class GameplaySetupBuilder
{
    static readonly string[] Memories =
    {
        "Je m'appelais Élias Moreau. J'écrivais la nuit, toujours ici…",
        "Ce soir-là, V. est venu me voir. Il voulait lire la fin…",
        "Il a lu la fin. Puis il a refermé la porte à clé. Et la bougie…"
    };

    [MenuItem("Fantôme d'Encre/Activer le gameplay (étape 6)")]
    static void Build()
    {
        GameObject greybox = GameObject.Find("Greybox");
        GameObject plume = GameObject.Find("Plume");
        if (greybox == null || plume == null)
        {
            EditorUtility.DisplayDialog("Il manque quelque chose", "Il faut la Greybox et Plume dans la scène.", "OK");
            return;
        }

        // 1. Le cerveau de la partie sur « Systemes »
        GameObject systems = GameObject.Find("Systemes");
        if (systems == null) systems = new GameObject("Systemes");
        if (systems.GetComponent<GameState>() == null) Undo.AddComponent<GameState>(systems);

        // 2. Les cœurs sur Plume (et on enregistre dans le prefab)
        if (plume.GetComponent<PlumeHealth>() == null) Undo.AddComponent<PlumeHealth>(plume);
        if (PrefabUtility.IsPartOfPrefabInstance(plume))
            PrefabUtility.ApplyPrefabInstance(plume, InteractionMode.AutomatedAction);

        // 3. Les post-it deviennent de vrais objets
        int count = 0;
        foreach (Transform t in greybox.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.StartsWith("Page_"))
            {
                int index = Mathf.Clamp(int.Parse(n.Substring(5)) - 1, 0, Memories.Length - 1);
                MakeCollectible(t, CollectibleType.Page, Memories[index]); count++;
            }
            else if (n == "Cle")                    { MakeCollectible(t, CollectibleType.Key, ""); count++; }
            else if (n.StartsWith("GoutteEnergie")) { MakeCollectible(t, CollectibleType.Energy, ""); count++; }
            else if (n.StartsWith("Coeur"))         { MakeCollectible(t, CollectibleType.Heart, ""); count++; }
            else if (n.StartsWith("LivreBonus"))    { MakeCollectible(t, CollectibleType.BonusBook, ""); count++; }
            else if (n == "Encre" && t.GetComponent<Hazard>() == null) { Undo.AddComponent<Hazard>(t.gameObject); count++; }
        }

        // 4. La porte verrouillée à la sortie des archives (il faut la clé)
        Transform archives = greybox.transform.Find("S3_ArchivesInondees");
        if (archives != null && archives.Find("Porte_Archives") == null)
        {
            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Porte_Archives";
            door.transform.SetParent(archives, false);
            door.transform.position = new Vector3(44f, 1.75f, 34f);
            door.transform.localScale = new Vector3(0.4f, 3.5f, 3f);
            door.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Greybox/GB_Objet.mat");
            BoxCollider zone = door.AddComponent<BoxCollider>();   // 2e collider : la zone devant/derrière
            zone.isTrigger = true;
            zone.size = new Vector3(10f, 1f, 1.2f);                // 4 m d'épaisseur une fois mis à l'échelle
            door.AddComponent<Door>();
            Undo.RegisterCreatedObjectUndo(door, "Porte");
        }

        // 5. Les checkpoints à l'entrée de chaque salle
        Vector3[] checkpoints =
        {
            new Vector3(11.5f, 0.05f, 7f),   // couloir des Murmures
            new Vector3(28f,   0.05f, 17.5f),// archives
            new Vector3(49.5f, 0.05f, 34f),  // salle sans lumière
            new Vector3(66f,   0.05f, 49.5f),// salle de lecture
            new Vector3(60f,   0.05f, 74.5f),// début de la poursuite
            new Vector3(60f,   0.05f, 133.5f)// pupitre
        };
        Transform cpRoot = greybox.transform.Find("Checkpoints");
        if (cpRoot != null) Undo.DestroyObjectImmediate(cpRoot.gameObject);
        cpRoot = new GameObject("Checkpoints").transform;
        cpRoot.SetParent(greybox.transform, false);
        Undo.RegisterCreatedObjectUndo(cpRoot.gameObject, "Checkpoints");
        Material green = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Greybox/GB_Depart.mat");
        for (int i = 0; i < checkpoints.Length; i++)
        {
            GameObject cp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cp.name = "Checkpoint_" + (i + 1);
            cp.transform.SetParent(cpRoot, false);
            cp.transform.position = checkpoints[i];
            cp.transform.localScale = new Vector3(3f, 0.1f, 1.5f);
            cp.GetComponent<MeshRenderer>().sharedMaterial = green;
            BoxCollider box = cp.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1f, 30f, 1f);   // 3 m de haut une fois à l'échelle
            box.center = new Vector3(0f, 15f, 0f);
            cp.AddComponent<Checkpoint>();
        }

        EditorSceneManager.MarkSceneDirty(greybox.scene);
        Debug.Log("🗝️ Gameplay activé : " + count + " objets, 1 porte, " + checkpoints.Length + " checkpoints.");
    }

    static void MakeCollectible(Transform t, CollectibleType type, string memory)
    {
        GameObject g = t.gameObject;
        if (g.GetComponent<Collectible>() != null) return;

        // Un collider trigger d'environ 0,6 m de rayon, quelle que soit la taille du marqueur
        SphereCollider sphere = Undo.AddComponent<SphereCollider>(g);
        sphere.isTrigger = true;
        Vector3 s = t.lossyScale;
        sphere.radius = 0.6f / Mathf.Max(s.x, s.y, s.z);

        Collectible c = Undo.AddComponent<Collectible>(g);
        SerializedObject so = new SerializedObject(c);   // remplir les champs privés [SerializeField]
        so.FindProperty("type").enumValueIndex = (int)type;
        so.FindProperty("memoryText").stringValue = memory;
        so.ApplyModifiedProperties();
    }
}
