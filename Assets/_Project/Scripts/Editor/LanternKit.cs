// Fantôme d'Encre — intégration des packs « Laterns and candles » et « propsv2 »
// 1) convertit les matériaux Built-in du pack lanternes en URP (sinon : rose)
// 2) produit une planche de tous les modèles pour vérifier formes et orientations
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class LanternKit
{
    public const string LanternRoot = "Assets/Laterns and candles";
    public const string PropsRoot = "Assets/propsv2";

    public static bool Available => AssetDatabase.IsValidFolder(LanternRoot);
    public static bool PropsAvailable => AssetDatabase.IsValidFolder(PropsRoot);

    // ------------------------------------------------------------------ matériaux
    [MenuItem("Fantôme d'Encre/Outils/Convertir les lanternes en URP")]
    public static void ConvertMaterials()
    {
        if (!Available) { Debug.LogWarning("Pack lanternes absent"); return; }
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { LanternRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            string sn = m.shader.name;
            if (sn.StartsWith("Universal Render Pipeline") || sn.StartsWith("Sprites/")) continue;

            Texture main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            Texture emiMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
            Color emi = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.35f;
            bool glass = sn.Contains("Glass") || path.ToLower().Contains("glass");

            m.shader = lit;
            m.SetTexture("_BaseMap", main);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", Mathf.Clamp(gloss, 0.15f, 0.6f));
            if (bump != null) { m.SetTexture("_BumpMap", bump); m.EnableKeyword("_NORMALMAP"); }

            if (emiMap != null || emi.maxColorComponent > 0.01f)
            {
                m.SetTexture("_EmissionMap", emiMap);
                if (emi.maxColorComponent < 0.01f) emi = Color.white;
                m.SetColor("_EmissionColor", emi * 1.6f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (glass)
            {
                // verre ambré translucide (le shader GrabPass d'origine n'existe pas en URP)
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetColor("_BaseColor", new Color(1f, 0.78f, 0.45f, 0.35f));
                m.SetFloat("_Smoothness", 0.9f);
                m.SetColor("_EmissionColor", new Color(0.9f, 0.55f, 0.2f) * 0.6f);
                m.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[LanternKit] {n} matériaux convertis en URP");
    }

    // ------------------------------------------------------------------ planche
    [MenuItem("Fantôme d'Encre/Outils/Planche des modèles importés")]
    public static void PreviewSheet()
    {
        var list = new List<string>();
        foreach (var root in new[] { LanternRoot, PropsRoot })
        {
            if (!AssetDatabase.IsValidFolder(root)) continue;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
                list.Add(AssetDatabase.GUIDToAssetPath(g));
        }
        if (Available)
            foreach (var n in new[] { "chandelier", "Lustre", "LampPost_wall", "candlestick_wall", "LampPost", "CarvedPost" })
                list.Add($"{LanternRoot}/Meshes/{n}.fbx");

        var scene = EditorSceneManager.NewPreviewScene();
        var camGO = new GameObject("PreviewCam");
        SceneManager_Move(camGO, scene);
        var cam = camGO.AddComponent<Camera>();
        cam.scene = scene;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.22f, 0.2f, 0.24f);
        cam.fieldOfView = 30;
        var l1 = new GameObject("L1").AddComponent<Light>(); SceneManager_Move(l1.gameObject, scene);
        l1.type = LightType.Directional; l1.intensity = 1.4f; l1.transform.rotation = Quaternion.Euler(35, 30, 0);
        var l2 = new GameObject("L2").AddComponent<Light>(); SceneManager_Move(l2.gameObject, scene);
        l2.type = LightType.Directional; l2.intensity = 0.7f; l2.transform.rotation = Quaternion.Euler(20, 200, 0);

        const int T = 256; int cols = 8; int rows = Mathf.CeilToInt(list.Count / (float)cols);
        var sheet = new Texture2D(cols * T, rows * T, TextureFormat.RGB24, false);
        var rt = new RenderTexture(T, T, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var log = new StringBuilder();

        for (int i = 0; i < list.Count; i++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(list[i]);
            if (asset == null) continue;
            var go = (GameObject)Object.Instantiate(asset);
            SceneManager_Move(go, scene);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            var b = Bounds(go);
            // caméra de face (regarde vers +Z), légèrement au-dessus
            float r = Mathf.Max(b.extents.magnitude, 0.01f);
            cam.transform.position = b.center + new Vector3(0.0f, 0.35f, -1f).normalized * r * 4.2f;
            cam.transform.LookAt(b.center);
            cam.nearClipPlane = r * 0.05f; cam.farClipPlane = r * 20f;
            cam.Render();
            RenderTexture.active = rt;
            int cx = (i % cols) * T, cy = (rows - 1 - i / cols) * T;
            sheet.ReadPixels(new Rect(0, 0, T, T), cx, cy);
            RenderTexture.active = null;

            log.Append($"{i}\t{Path.GetFileNameWithoutExtension(list[i])}\tsize={b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\tcenter={b.center.x:F2},{b.center.y:F2},{b.center.z:F2}");
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                string nm = t.name.ToLower();
                if (nm.StartsWith("hook") || nm.StartsWith("reshetka") || nm.StartsWith("cube.001"))
                {
                    var rr = t.GetComponent<Renderer>();
                    if (rr) log.Append($"\t{t.name}@{rr.bounds.center.x:F2},{rr.bounds.center.y:F2},{rr.bounds.center.z:F2}");
                }
            }
            log.AppendLine();
            Object.DestroyImmediate(go);
        }
        sheet.Apply();
        Directory.CreateDirectory("Captures");
        File.WriteAllBytes("Captures/planche_modeles.png", sheet.EncodeToPNG());
        File.WriteAllText("Captures/planche_modeles.txt", log.ToString());
        cam.targetTexture = null; Object.DestroyImmediate(rt);
        EditorSceneManager.ClosePreviewScene(scene);
        Debug.Log($"[LanternKit] Planche : {list.Count} modèles → Captures/planche_modeles.png");
    }


    // =================================================================== placement
    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{LanternRoot}/Materials/{name}.mat");

    // Pose un modèle (prefab ou fbx) : hauteur voulue, dessous centré sur « bottom »
    public static GameObject Put(string assetPath, Transform parent, Vector3 bottom, Quaternion rot, float height, Material forceMat = null, string name = null)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (asset == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        if (name != null) g.name = name;
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        if (forceMat != null)
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var a = r.sharedMaterials; for (int i = 0; i < a.Length; i++) a[i] = forceMat; r.sharedMaterials = a; }
        var b = Bounds(g);
        g.transform.localScale *= height / Mathf.Max(0.001f, b.size.y);
        g.transform.rotation = rot;
        b = Bounds(g);
        g.transform.position += bottom - new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            if (r is SpriteRenderer) r.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    static Light WarmLight(Transform parent, Vector3 pos, float range, float intensity, string name = "Lumiere")
    {
        var lo = new GameObject(name);
        lo.transform.SetParent(parent, false);
        lo.transform.position = pos;
        var l = lo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color32(0xE6, 0xAD, 0x62, 255);
        l.range = range * 1.25f;
        l.intensity = intensity * 1.7f;
        l.shadows = LightShadows.None;
        return l;
    }

    static int Hash(Vector3 p) => Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f) * 31 + Mathf.RoundToInt(p.z * 5.1f) * 17 + Mathf.RoundToInt(p.y * 3f));

    // ---- bougie (remplace DecorKit.Candle) ----
    public static bool Candle(Transform parent, Vector3 basePos, bool withLight, float range, float intensity)
    {
        if (!Available) return false;
        var root = new GameObject("Bougie").transform;
        root.SetParent(parent, false);
        root.position = basePos;
        int h = Hash(basePos);
        string[] models = { "Candle1", "Candle2", "Candle3 1" };
        bool holder = withLight && h % 3 == 0;
        string path = holder ? $"{LanternRoot}/Prefabs/candlestick.prefab" : $"{LanternRoot}/Prefabs/{models[h % 3]}.prefab";
        Put(path, root, basePos, Quaternion.Euler(0f, h % 360, 0f), holder ? 0.34f : 0.32f);
        var f = root.gameObject.AddComponent<CandleFlicker>();
        if (withLight) f.candleLight = WarmLight(root, basePos + Vector3.up * 0.45f, range, intensity);
        return true;
    }

    // ---- lampadaire sculpté avec lanterne (remplace DecorKit.Candelabra) ----
    public static bool Candelabra(Transform parent, Vector3 floorPos, float height)
    {
        if (!Available) return false;
        var root = new GameObject("Lampadaire").transform;
        root.SetParent(parent, false);
        float yaw = (Hash(floorPos) % 4) * 90f + 45f;
        var g = Put($"{LanternRoot}/Prefabs/CarvedPost2.prefab", root, floorPos, Quaternion.Euler(0f, yaw, 0f), height * 1.5f);
        Vector3 lp = floorPos + Vector3.up * height * 1.2f;
        if (g != null)
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
                if (r.name.StartsWith("Glass")) lp = r.bounds.center;
        var f = root.gameObject.AddComponent<CandleFlicker>();
        f.candleLight = WarmLight(root, lp, 7f, 1.9f);
        return true;
    }

    // ---- applique : potence en fer forgé + lanterne suspendue (remplace DecorKit.Sconce) ----
    public static bool Sconce(Transform parent, Vector3 wallPos, Vector3 inward, float range, float intensity)
    {
        if (!Available) return false;
        inward.y = 0f; inward.Normalize();
        var root = new GameObject("Applique").transform;
        root.SetParent(parent, false);
        // la potence : son bras va vers +X dans le modèle → on le tourne vers la pièce
        Quaternion rot = Quaternion.Euler(0f, Mathf.Atan2(-inward.z, inward.x) * Mathf.Rad2Deg, 0f);   // +X du modèle → vers la pièce
        const float armLen = 0.7f;
        var bracket = Put($"{LanternRoot}/Meshes/CarvedPost.fbx", root, Vector3.zero, Quaternion.identity, 1f, Mat("CarvedLampPost"), "Potence");
        if (bracket != null)
        {
            var b0 = Bounds(bracket);
            float k = armLen / Mathf.Max(0.01f, b0.size.x);
            bracket.transform.localScale *= k;
            bracket.transform.rotation = rot;
            var b = Bounds(bracket);
            // plaque contre le mur, haut du bras à wallPos.y + 0.35
            Vector3 back = b.center - inward * Vector3.Dot(b.extents, new Vector3(Mathf.Abs(inward.x), 0, Mathf.Abs(inward.z)));
            bracket.transform.position += new Vector3(wallPos.x - back.x, wallPos.y + 0.35f - b.max.y, wallPos.z - back.z);
        }
        // lanterne accrochée au crochet (aux ~3/4 du bras)
        Vector3 hook = wallPos + inward * armLen * 0.74f + Vector3.up * 0.30f;
        var lan = Put($"{LanternRoot}/Prefabs/Latern5.prefab", root, Vector3.zero, Quaternion.LookRotation(inward), 0.42f);
        Vector3 lightPos = hook + Vector3.down * 0.25f;
        if (lan != null)
        {
            var bl = Bounds(lan);
            lan.transform.position += hook - new Vector3(bl.center.x, bl.max.y, bl.center.z);
            lightPos = Bounds(lan).center;
        }
        var f = root.gameObject.AddComponent<CandleFlicker>();
        f.candleLight = WarmLight(root, lightPos, range, intensity);
        return true;
    }

    // ---- grand lustre en fer forgé (remplace DecorKit.Chandelier) ----
    public static bool Chandelier(Transform parent, Vector3 center, float radius, float ceilingY)
    {
        if (!Available) return false;
        var root = new GameObject("Lustre").transform;
        root.SetParent(parent, false);
        var g = Put($"{LanternRoot}/Meshes/Lustre.fbx", root, Vector3.zero, Quaternion.identity, 1f, Mat("lustre"), "Lustre_Fer");
        if (g == null) { Object.DestroyImmediate(root.gameObject); return false; }

        // on mesure l'anneau dans le maillage : les sommets les plus éloignés de l'axe
        var pts = new List<Vector3>();
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = mf.sharedMesh; if (mesh == null) continue;
            foreach (var v in mesh.vertices) pts.Add(mf.transform.localToWorldMatrix.MultiplyPoint3x4(v));
        }
        var b = Bounds(g);
        float maxR = 0f;
        foreach (var p in pts) maxR = Mathf.Max(maxR, new Vector2(p.x - b.center.x, p.z - b.center.z).magnitude);
        if (maxR < 0.001f) maxR = b.extents.x;
        float ringY = 0f; int n = 0;
        foreach (var p in pts)
            if (new Vector2(p.x - b.center.x, p.z - b.center.z).magnitude > maxR * 0.8f) { ringY += p.y; n++; }
        ringY = n > 0 ? ringY / n : b.min.y + b.size.y * 0.15f;

        float k = radius / Mathf.Max(0.01f, maxR);
        g.transform.localScale *= k;
        // anneau à la hauteur « center »
        g.transform.position = new Vector3(center.x - b.center.x * k, center.y - ringY * k, center.z - b.center.z * k);
        var bw = Bounds(g);
        if (bw.max.y < ceilingY)   // compléter la chaîne jusqu'au plafond
        {
            var chain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chain.name = "Chaine"; chain.transform.SetParent(root, false);
            Object.DestroyImmediate(chain.GetComponent<Collider>());
            float len = ceilingY - bw.max.y;
            chain.transform.position = new Vector3(center.x, bw.max.y + len / 2f, center.z);
            chain.transform.localScale = new Vector3(0.06f, len / 2f, 0.06f);
            chain.GetComponent<MeshRenderer>().sharedMaterial = Mat("lustre");
        }
        // des bougies posées sur l'anneau
        int count = 12;
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / count;
            Candle(root, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.97f + Vector3.up * 0.04f, false, 0, 0);
        }
        var lo = new GameObject("Lumiere_Lustre");
        lo.transform.SetParent(root, false);
        lo.transform.position = center + Vector3.down * 0.3f;
        var l = lo.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color32(0xE6, 0xAD, 0x62, 255);
        l.range = 24f; l.intensity = 5.5f; l.shadows = LightShadows.Soft;
        root.gameObject.AddComponent<CandleFlicker>().candleLight = l;
        return true;
    }

    // =================================================================== props v2
    public static void DressProps(Transform decor)
    {
        if (!PropsAvailable) return;
        var d = new GameObject("Modeles_PropsV2").transform;
        d.SetParent(decor, false);
        string P(string n) => $"{PropsRoot}/{n}/{n}_low.prefab";

        // sur chaque vraie table : un parchemin, parfois un vase ou une chope
        int i = 0;
        var tables = new List<Transform>();
        foreach (var t in decor.GetComponentsInChildren<Transform>()) if (t.name == "P_Table") tables.Add(t);
        foreach (var t in tables)
        {
            var b = Bounds(t.gameObject);
            bool alongZ = b.size.z > b.size.x;
            Vector3 side = alongZ ? Vector3.right : Vector3.forward;
            Vector3 along = alongZ ? Vector3.forward : Vector3.right;
            Vector3 top = new Vector3(b.center.x, b.max.y, b.center.z);
            string[] scrolls = { "scroll1", "scroll2", "scroll3" };
            Put(P(scrolls[i % 3]), d, top + side * 0.22f + along * 0.1f, Quaternion.Euler(0f, 20f + i * 47f, 0f), 0.07f);
            if (i % 3 == 0) Put(P("vasse" + (1 + i % 3)), d, top - side * 0.2f - along * 0.05f, Quaternion.Euler(0f, i * 33f, 0f), 0.3f);
            else if (i % 3 == 1) Put(P("cup" + (1 + (i / 3) % 3)), d, top - side * 0.2f, Quaternion.Euler(0f, i * 61f, 0f), 0.14f);
            i++;
        }

        // Hall : grands vases au pied des piliers et étendards sous la galerie
        foreach (var x in new[] { -7.6f, 7.6f })
        {
            Put(P("vasse2"), d, new Vector3(x, 0f, 6.2f), Quaternion.Euler(0f, x * 10f, 0f), 0.9f);
            Put(P("vasse3"), d, new Vector3(x, 0f, 13.8f), Quaternion.Euler(0f, x * 20f, 0f), 0.8f);
        }
        // Archives : une charrette de livres abandonnée sur un îlot
        Put(P("cart1"), d, new Vector3(26.4f, 0.6f, 24.5f), Quaternion.Euler(0f, 35f, 0f), 0.9f);
        // Chambre secrète : chope et assiette du Bibliothécaire
        Put(P("cup3"), d, new Vector3(29.9f, 0.8f, 4.6f), Quaternion.Euler(0f, 200f, 0f), 0.14f);
        Put(P("plate2"), d, new Vector3(29.2f, 0.8f, 4.8f), Quaternion.identity, 0.07f);
        // Pupitre de l'écrivain : vases et parchemins au sol
        Put(P("vasse1"), d, new Vector3(56.4f, 0f, 144.4f), Quaternion.identity, 0.7f);
        Put(P("vasse3"), d, new Vector3(63.6f, 0f, 144.4f), Quaternion.Euler(0f, 90f, 0f), 0.8f);
        Put(P("scroll3"), d, new Vector3(58.3f, 0.02f, 138.2f), Quaternion.Euler(0f, 30f, 0f), 0.07f);
        Put(P("scroll1"), d, new Vector3(61.8f, 0.02f, 137.6f), Quaternion.Euler(0f, -50f, 0f), 0.07f);
        foreach (var t in d.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
    }

    static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene s)
        => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);

    public static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
