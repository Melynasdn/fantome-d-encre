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

    // ---------- Captures « de cinéma » depuis l'éditeur (pas besoin de Play) ----------
    [MenuItem("Fantôme d'Encre/Outils/Captures des salles (éditeur)")]
    static void CaptureRooms()
    {
        Shot(new Vector3(0f, 2.1f, 0.7f),   new Vector3(0f, 4.2f, 18f),  "Hall");
        Shot(new Vector3(-7.5f, 5.6f, 20.5f), new Vector3(3f, 1.5f, 5f), "Hall_Galerie");
        Shot(new Vector3(28f, 3.2f, 17f),   new Vector3(31f, 0.5f, 30f), "Archives");
        Shot(new Vector3(66f, 3f, 49.2f),   new Vector3(68f, 1f, 64f),   "Lecture");
        Shot(new Vector3(60f, 2.2f, 133f),  new Vector3(60f, 2f, 146f),  "Pupitre");
    }

    static void Shot(Vector3 pos, Vector3 target, string name)
    {
        GameObject go = new GameObject("CaptureCam");
        Camera cam = go.AddComponent<Camera>();
        go.transform.position = pos;
        go.transform.LookAt(target);
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x07, 0x06, 0x0B, 255);
        UniversalAdditionalCameraData data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        Directory.CreateDirectory("Captures");
        RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes("Captures/salle_" + name + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(go);
        Debug.Log("📸 Captures/salle_" + name + ".png");
    }
}
