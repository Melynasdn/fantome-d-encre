// ============================================================================
//  DifficultyTuner.cs  —  OUTIL D'ÉDITEUR : rend le jeu plus juste et règle la caméra
//  Les valeurs réglées dans un prefab ou une scène ÉCRASENT celles du code :
//  cet outil les modifie directement dans les prefabs et dans la scène.
//  Menu : Fantôme d'Encre > Réglages : difficulté + caméra
// ============================================================================
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class DifficultyTuner
{
    [MenuItem("Fantôme d'Encre/Réglages : difficulté + caméra")]
    static void Apply()
    {
        // ---------- Ennemis (prefabs) ----------
        EditPrefab("Assets/_Project/Prefabs/Enemies/InkBlob.prefab", root =>
            Set(root.GetComponent<InkBlob>(), ("speed", 1.2f), ("turnPause", 0.7f), ("hitRadius", 0.6f)));

        EditPrefab("Assets/_Project/Prefabs/Enemies/BookBat.prefab", root =>
            Set(root.GetComponent<BookBat>(), ("detectRadius", 5.5f), ("maxSpeed", 1.8f), ("acceleration", 6f), ("hitRadius", 0.45f)));

        EditPrefab("Assets/_Project/Prefabs/Enemies/Bibliothecaire.prefab", root =>
            Set(root.GetComponent<Librarian>(), ("patrolSpeed", 1.3f), ("viewDistance", 7.5f), ("viewAngle", 26f),
                ("detectTime", 0.8f), ("huntSpeed", 2.8f), ("waitAtPoint", 2.5f)));

        // ---------- Plume (prefab) ----------
        EditPrefab("Assets/_Project/Prefabs/Plume.prefab", root =>
        {
            Set(root.GetComponent<PlumeHealth>(), ("invulnerableTime", 2.2f));
            Set(root.GetComponent<PlumePhase>(), ("rechargePerSecond", 1.5f));
            if (root.GetComponent<PlumeCameraFade>() == null) root.AddComponent<PlumeCameraFade>();
        });

        // ---------- Mêmes valeurs sur les ennemis déjà placés dans la scène ----------
        foreach (InkBlob b in Object.FindObjectsByType<InkBlob>(FindObjectsSortMode.None))
            Set(b, ("speed", 1.2f), ("turnPause", 0.7f), ("hitRadius", 0.6f));
        foreach (BookBat b in Object.FindObjectsByType<BookBat>(FindObjectsSortMode.None))
            Set(b, ("detectRadius", 5.5f), ("maxSpeed", 1.8f), ("acceleration", 6f), ("hitRadius", 0.45f));
        foreach (Librarian l in Object.FindObjectsByType<Librarian>(FindObjectsSortMode.None))
            Set(l, ("patrolSpeed", 1.3f), ("viewDistance", 7.5f), ("viewAngle", 26f), ("detectTime", 0.8f), ("huntSpeed", 2.8f), ("waitAtPoint", 2.5f));
        foreach (ChaseSequence c in Object.FindObjectsByType<ChaseSequence>(FindObjectsSortMode.None))
            Set(c, ("waveSpeed", 3.6f), ("startDelay", 2f));
        GameObject plume = GameObject.Find("Plume");
        if (plume != null)
        {
            Set(plume.GetComponent<PlumeHealth>(), ("invulnerableTime", 2.2f));
            Set(plume.GetComponent<PlumePhase>(), ("rechargePerSecond", 1.5f));
            if (plume.GetComponent<PlumeCameraFade>() == null) plume.AddComponent<PlumeCameraFade>();
        }

        // ---------- Caméra d'exploration ----------
        GameObject cam = GameObject.Find("CM_Exploration");
        if (cam != null)
        {
            foreach (Component c in cam.GetComponents<Component>())
            {
                if (c == null) continue;
                SerializedObject so = new SerializedObject(c);
                switch (c.GetType().Name)
                {
                    case "CinemachineOrbitalFollow":
                        Float(so, "Radius", 5.5f);                                    // un peu plus près
                        Vec2(so, "VerticalAxis.Range", new Vector2(-5f, 35f));        // reste sous les plafonds
                        Float(so, "VerticalAxis.Value", 15f);
                        Float(so, "VerticalAxis.Center", 15f);
                        break;
                    case "CinemachineDeoccluder":
                        Float(so, "MinimumDistanceFromTarget", 1.6f);                 // jamais DANS le fantôme
                        Int(so, "CollideAgainst", 1);                            // seulement la couche Default
                        Float(so, "AvoidObstacles.CameraRadius", 0.35f);
                        Float(so, "AvoidObstacles.MinimumOcclusionTime", 0.15f);      // ignore les passages de porte éclair
                        Float(so, "AvoidObstacles.SmoothingTime", 0.4f);              // pas d'aller-retour nerveux
                        Float(so, "AvoidObstacles.Damping", 0.6f);
                        Float(so, "AvoidObstacles.DampingWhenOccluded", 0.15f);
                        break;
                }
                so.ApplyModifiedProperties();
            }
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("⚖️ Difficulté adoucie et caméra réglée. Bonne partie !");
    }

    // ---------- Outils ----------
    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("Prefab introuvable : " + path); return; }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        edit(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void Set(Component c, params (string name, float value)[] values)
    {
        if (c == null) return;
        SerializedObject so = new SerializedObject(c);
        foreach (var (name, value) in values) Float(so, name, value);
        so.ApplyModifiedProperties();
    }

    static void Float(SerializedObject so, string path, float v)
    {
        SerializedProperty p = so.FindProperty(path);
        if (p != null) p.floatValue = v; else Debug.LogWarning("Réglage introuvable : " + path);
    }
    static void Int(SerializedObject so, string path, int v)
    {
        SerializedProperty p = so.FindProperty(path);
        if (p != null) p.intValue = v; else Debug.LogWarning("Réglage introuvable : " + path);
    }
    static void Vec2(SerializedObject so, string path, Vector2 v)
    {
        SerializedProperty p = so.FindProperty(path);
        if (p != null) p.vector2Value = v; else Debug.LogWarning("Réglage introuvable : " + path);
    }
}
