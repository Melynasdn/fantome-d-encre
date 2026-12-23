// ============================================================================
//  PhaseMaterialsBuilder.cs  —  OUTIL D'ÉDITEUR
//  Crée les matériaux cyan du pouvoir Phase et branche celui de Plume.
//  Menu : Fantôme d'Encre > Créer les matériaux Phase
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class PhaseMaterialsBuilder
{
    const string Folder = "Assets/_Project/Art/Materials";

    [MenuItem("Fantôme d'Encre/Créer les matériaux Phase")]
    static void Build()
    {
        Color cyan = new Color32(0x27, 0xC9, 0xDC, 255);   // #27C9DC « Magie Phase »

        Material plumePhase = CreateTransparent("M_Plume_Phase", cyan, 90);
        CreateTransparent("M_MurPhase", cyan, 120);

        // Brancher automatiquement le matériau dans PlumePhase (si Plume est dans la scène)
        GameObject plume = GameObject.Find("Plume");
        PlumePhase phase = plume != null ? plume.GetComponent<PlumePhase>() : null;
        if (phase != null)
        {
            SerializedObject so = new SerializedObject(phase);
            so.FindProperty("phaseMaterial").objectReferenceValue = plumePhase;
            so.ApplyModifiedProperties();
            Debug.Log("✨ M_Plume_Phase branché sur PlumePhase (pense à Overrides → Apply All)");
        }

        AssetDatabase.SaveAssets();
        Debug.Log("✨ Matériaux Phase créés dans " + Folder);
    }

    static Material CreateTransparent(string name, Color color, byte alpha)
    {
        string path = Folder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

        // Couleur de base avec transparence (alpha sur 255)
        Color baseColor = color;
        baseColor.a = alpha / 255f;
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", 0.8f);

        // Surface Type = Transparent (mélange "Alpha")
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;

        // Emission : le matériau "brille" (le bloom le fera rayonner plus tard)
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }
}
