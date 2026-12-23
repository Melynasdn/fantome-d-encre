// ============================================================================
//  PhaseTestBuilder.cs  —  OUTIL D'ÉDITEUR
//  Crée les couches Player / PhaseWall (si besoin) et le terrain de test du Phase :
//  un mur magique traversable et un mur de pierre solide.
//  Menu : Fantôme d'Encre > Terrain de test Phase
// ============================================================================
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PhaseTestBuilder
{
    [MenuItem("Fantôme d'Encre/Terrain de test Phase")]
    static void Build()
    {
        // 1. S'assurer que les couches existent
        int playerLayer = EnsureLayer("Player");
        int wallLayer   = EnsureLayer("PhaseWall");

        // 2. Plume sur la couche Player (seulement le parent)
        GameObject plume = GameObject.Find("Plume");
        if (plume != null && plume.layer != playerLayer)
        {
            Undo.RecordObject(plume, "Layer Plume");
            plume.layer = playerLayer;
        }

        // 3. Les deux murs de test
        Material murPhase = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_MurPhase.mat");
        if (murPhase == null)
            Debug.LogWarning("M_MurPhase introuvable : lance d'abord « Créer les matériaux Phase ».");

        CreateWall("MurPhase_Test",  new Vector3(0f, 1.5f, -6f), wallLayer, murPhase);
        CreateWall("MurPierre_Test", new Vector3(8f, 1.5f, -6f), 0, null);   // 0 = Default

        if (plume != null) EditorSceneManager.MarkSceneDirty(plume.scene);
        Debug.Log("🧱 Terrain de test Phase prêt ! (Plume → Player, murs créés)");
    }

    static void CreateWall(string name, Vector3 position, int layer, Material mat)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old);   // on remplace l'ancien s'il existe

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = new Vector3(6f, 3f, 2f);
        wall.layer = layer;
        if (mat != null) wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Undo.RegisterCreatedObjectUndo(wall, "Créer " + name);
    }

    // Ajoute une couche dans Tags & Layers si elle n'existe pas, et renvoie son numéro
    static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;

        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i < layers.arraySize; i++)   // 0–7 sont réservées par Unity
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                Debug.Log("Couche « " + layerName + " » créée (n°" + i + ")");
                return i;
            }
        }
        Debug.LogError("Plus de place pour une nouvelle couche !");
        return 0;
    }
}
