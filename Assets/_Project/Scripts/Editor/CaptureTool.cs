// ============================================================================
//  CaptureTool.cs  —  OUTIL D'ÉDITEUR : prend une photo de ce que voit la caméra
//  (utile pour vérifier le rendu ou faire des captures pour le rapport).
//  Menu : Fantôme d'Encre > Outils > Capture d'écran
// ============================================================================
using System.IO;
using UnityEngine;
using UnityEditor;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CaptureTool
{
    [MenuItem("Fantôme d'Encre/Outils/Capture d'écran (caméra)")]
    static void CaptureCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) { Debug.LogWarning("Pas de caméra principale."); return; }
        Directory.CreateDirectory("Captures");
        RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        RenderTexture prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        string path = "Captures/camera_" + System.DateTime.Now.ToString("HHmmss") + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Debug.Log("📸 Capture : " + Path.GetFullPath(path));
    }

    [MenuItem("Fantôme d'Encre/Outils/Capture d'écran (avec interface)")]
    static void CaptureGameView()
    {
        Directory.CreateDirectory("Captures");
        string path = "Captures/jeu_" + System.DateTime.Now.ToString("HHmmss") + ".png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("📸 Capture demandée : " + Path.GetFullPath(path));
    }

    // ---------- Caméra d'exploration : bien placée DERRIÈRE Plume au départ ----------
    [MenuItem("Fantôme d'Encre/Outils/Placer la caméra derrière Plume")]
    public static void CameraBehind()
    {
        foreach (CinemachineOrbitalFollow o in Object.FindObjectsByType<CinemachineOrbitalFollow>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(o, "Caméra");
            o.HorizontalAxis.Value = o.HorizontalAxis.Value == 0f ? 180f : 0f;
            EditorUtility.SetDirty(o);
            Debug.Log("Caméra : angle horizontal = " + o.HorizontalAxis.Value);
        }
    }

    // ---------- Visite (en Play) : téléporte Plume pour faire des captures ----------
    [MenuItem("Fantôme d'Encre/Outils/Visite : Hall")]      static void V1() => Visit(new Vector3(0f, 0.1f, 4f), 0f);
    [MenuItem("Fantôme d'Encre/Outils/Visite : Galerie")]   static void V2() => Visit(new Vector3(-4f, 4.1f, 21f), 180f);
    [MenuItem("Fantôme d'Encre/Outils/Visite : Archives")]  static void V3() => Visit(new Vector3(28f, 0.2f, 18f), 0f);
    [MenuItem("Fantôme d'Encre/Outils/Visite : Lecture")]   static void V4() => Visit(new Vector3(66f, 0.1f, 50f), 0f);
    [MenuItem("Fantôme d'Encre/Outils/Visite : Poursuite")] static void V5() => Visit(new Vector3(60f, 0.1f, 76f), 0f);
    [MenuItem("Fantôme d'Encre/Outils/Visite : Pupitre")]   static void V6() => Visit(new Vector3(60f, 0.1f, 134f), 0f);

    static void Visit(Vector3 pos, float yaw)
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p == null || !Application.isPlaying) { Debug.LogWarning("À utiliser en mode Play."); return; }
        CharacterController cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        cc.enabled = true;
    }

    // ---------- Régler la luminosité générale (ambiance + exposition) ----------
    [MenuItem("Fantôme d'Encre/Outils/Ambiance : plus clair")]  static void Brighter() => Brightness(+1);
    [MenuItem("Fantôme d'Encre/Outils/Ambiance : plus sombre")] static void Darker()   => Brightness(-1);

    static void Brightness(int dir)
    {
        float k = dir > 0 ? 1.35f : 1f / 1.35f;
        RenderSettings.ambientLight *= k;
        RenderSettings.fogDensity = Mathf.Clamp(RenderSettings.fogDensity / k, 0.004f, 0.05f);
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DecorKit.ProfilePath);
        if (p != null && p.TryGet(out ColorAdjustments ca))
        {
            ca.postExposure.Override(ca.postExposure.value + 0.25f * dir);
            EditorUtility.SetDirty(p);
        }
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) l.intensity *= k;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Ambiance : " + RenderSettings.ambientLight + "  exposition : " + (p != null && p.TryGet(out ColorAdjustments c2) ? c2.postExposure.value : 0f));
    }
}
