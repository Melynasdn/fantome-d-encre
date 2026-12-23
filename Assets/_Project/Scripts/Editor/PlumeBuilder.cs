// ============================================================================
//  PlumeBuilder.cs  —  OUTIL D'ÉDITEUR (ne s'exécute jamais dans le jeu)
//  Construit le modèle 3D de Plume UNE SEULE FOIS, dans l'éditeur, et l'enregistre
//  en vrais fichiers (meshes, matériaux, prefab) qu'on peut voir et modifier.
//  Basé sur le PlumeController de notre équipe (corps en cloche, visage, bras, plume).
//  Menu : Fantôme d'Encre > Construire Plume
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PlumeBuilder
{
    // ---------- Dimensions du corps (reprises du script d'origine) ----------
    public const float BodyHeight = 1.8f;
    public const float MaxRadius  = 0.64f;
    public const int   Segments   = 64;   // nombre de "tranches" autour du corps
    public const int   Rings      = 40;   // nombre d'"étages" du bas vers le haut

    // ---------- Où ranger les fichiers créés ----------
    const string MatFolder  = "Assets/_Project/Art/Materials/Plume";
    const string MeshFolder = "Assets/_Project/Art/Models/Plume";
    const string PrefabPath = "Assets/_Project/Prefabs/Plume.prefab";

    [MenuItem("Fantôme d'Encre/Construire Plume")]
    static void Build()
    {
        // 1. Trouver l'objet Plume dans la scène
        GameObject plume = GameObject.Find("Plume");
        if (plume == null)
        {
            EditorUtility.DisplayDialog("Plume introuvable",
                "Crée d'abord un objet vide nommé « Plume » avec le script PlumeMovement.", "OK");
            return;
        }

        // Si Plume est déjà un prefab (2e construction), on le "déballe" pour pouvoir le modifier
        if (PrefabUtility.IsPartOfPrefabInstance(plume))
            PrefabUtility.UnpackPrefabInstance(plume, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        EnsureFolder(MatFolder);
        EnsureFolder(MeshFolder);

        // 2. Supprimer l'ancien visuel (la capsule de test, ou une ancienne version)
        for (int i = plume.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(plume.transform.GetChild(i).gameObject);

        // 3. Régler la "bulle" de collision : l'origine de Plume est à ses pieds
        CharacterController cc = plume.GetComponent<CharacterController>();
        if (cc == null) cc = Undo.AddComponent<CharacterController>(plume);
        cc.height = 1.8f;
        cc.radius = 0.45f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        // 4. Les matériaux (palette de la direction artistique)
        Material body    = GetOrCreateMaterial("M_Plume_Corps",        Hex("#D9D0C0"), 0.55f, 0.25f);
        Material halo    = GetOrCreateMaterial("M_Plume_Halo",         Hex("#C9D8FF", 0.14f), 0.8f, 0.5f, true);
        Material rim     = GetOrCreateMaterial("M_Plume_ContourYeux",  Hex("#7A86C8"), 0.4f, 0.3f);
        Material eye     = GetOrCreateMaterial("M_Plume_Yeux",         Hex("#080D19"), 0.95f, 0f);
        Material shine   = GetOrCreateMaterial("M_Plume_Reflets",      Color.white,    0.5f, 2f);
        Material mouth   = GetOrCreateMaterial("M_Plume_Bouche",       Hex("#4A4470"), 0.3f, 0f);
        Material quill   = GetOrCreateMaterial("M_Plume_PlumeEcriture",Hex("#E6AD62"), 0.6f, 0.6f);
        Material stem    = GetOrCreateMaterial("M_Plume_Tige",         Hex("#F5E6C8"), 0.6f, 0.3f);

        // 5. Le parent "Visuel" : tout ce qu'on VOIT (il pourra flotter sans bouger la collision)
        Transform visual = NewChild("Visuel", plume.transform);

        // 6. Le corps en cloche, enregistré comme fichier mesh
        Mesh bodyMesh = SaveMesh(BuildBodyMesh(), MeshFolder + "/Plume_Corps.asset");
        AddMeshObject("Corps", visual, bodyMesh, body, true);

        // 7. Le halo : le même corps, un peu plus grand et transparent
        Transform haloObj = AddMeshObject("Halo", visual, bodyMesh, halo, false).transform;
        haloObj.localPosition = new Vector3(0f, -0.03f, 0f);
        haloObj.localScale    = new Vector3(1.09f, 1.04f, 1.09f);

        // 8. Le visage (regroupé dans un parent "Visage"), tourné vers +Z = l'AVANT
        Transform face = NewChild("Visage", visual);
        BuildFace(face, eye, rim, shine, mouth);

        // 9. Les bras (un pivot à l'épaule + une sphère aplatie)
        BuildArm("Bras_G", -1f, visual, body);
        BuildArm("Bras_D",  1f, visual, body);

        // 10. La plume d'écrivain sur la tête (dorée : objet important de l'histoire)
        Transform quillRoot = NewChild("PlumeEcriture", visual);
        quillRoot.localPosition = new Vector3(0f, BodyHeight - 0.05f, 0f);
        quillRoot.localRotation = Quaternion.Euler(0f, 0f, -26f);
        AddMeshObject("Lame", quillRoot, SaveMesh(BuildFeatherMesh(false), MeshFolder + "/Plume_Lame.asset"), quill, false);
        AddMeshObject("Tige", quillRoot, SaveMesh(BuildFeatherMesh(true),  MeshFolder + "/Plume_Tige.asset"),  stem,  false);

        // 11. La petite lumière : Plume éclaire la bibliothèque sombre
        Transform lightObj = NewChild("Lumiere", visual);
        lightObj.localPosition = new Vector3(0f, 1.0f, 0.9f);
        Light l = lightObj.gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Hex("#C9D8FF");
        l.intensity = 1.2f;
        l.range = 4f;
        l.shadows = LightShadows.None;

        Undo.RegisterCreatedObjectUndo(visual.gameObject, "Construire Plume");

        // 12. Enregistrer Plume comme PREFAB (modèle réutilisable)
        PrefabUtility.SaveAsPrefabAssetAndConnect(plume, PrefabPath, InteractionMode.UserAction);
        EditorSceneManager.MarkSceneDirty(plume.scene);
        Selection.activeGameObject = plume;
        Debug.Log("👻 Plume construit ! Prefab : " + PrefabPath);
    }

    // =========================================================================
    //  LE CORPS : on fait "tourner" un profil autour de l'axe Y (comme un potier)
    // =========================================================================

    // Rayon du corps selon la hauteur : base un peu évasée, puis grand dôme rond
    public static float Profile(float height)
    {
        float v = Mathf.Clamp01(height / BodyHeight);   // 0 = bas, 1 = haut
        const float k = 0.5f;                           // moitié basse = "jupe", moitié haute = dôme
        if (v < k)
            return Mathf.Lerp(0.57f, MaxRadius, Mathf.SmoothStep(0f, 1f, v / k));
        float x = (v - k) / (1f - k);
        return MaxRadius * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)); // quart de cercle
    }

    static Mesh BuildBodyMesh()
    {
        Vector3[] vertices = new Vector3[Rings * Segments];
        int[] triangles = new int[(Rings - 1) * Segments * 6];

        // Les points : pour chaque étage, un cercle de 64 points
        for (int ring = 0; ring < Rings; ring++)
        {
            float height = ring / (float)(Rings - 1) * BodyHeight;
            float radius = Mathf.Max(Profile(height), 0.001f);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                vertices[ring * Segments + i] =
                    new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            }
        }

        // Les triangles : on relie chaque étage au suivant (2 triangles = 1 petit carré)
        int t = 0;
        for (int ring = 0; ring < Rings - 1; ring++)
        {
            for (int i = 0; i < Segments; i++)
            {
                int current   = ring * Segments + i;
                int next      = ring * Segments + (i + 1) % Segments;
                int upper     = current + Segments;
                int upperNext = next + Segments;
                triangles[t++] = current; triangles[t++] = upper; triangles[t++] = next;
                triangles[t++] = next;    triangles[t++] = upper; triangles[t++] = upperNext;
            }
        }

        Mesh mesh = new Mesh { name = "Plume_Corps" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // =========================================================================
    //  LE VISAGE (côté +Z, l'avant officiel de Unity)
    // =========================================================================

    // Point posé SUR la surface du corps, côté avant
    static Vector3 FacePoint(float x, float y, float lift)
    {
        float r = Profile(y);
        float z = Mathf.Sqrt(Mathf.Max(r * r - x * x, 0.0001f));   // + : devant
        return new Vector3(x, y, z + lift);
    }

    static void BuildFace(Transform face, Material eyeMat, Material rimMat, Material shineMat, Material mouthMat)
    {
        float eyeX = 0.29f, eyeY = 1.2f;
        Vector3 eyeScale = new Vector3(0.23f, 0.33f, 0.09f);
        Vector3 rimScale = new Vector3(0.265f, 0.365f, 0.08f);

        FaceSphere("ContourOeil_G", FacePoint(-eyeX, eyeY, 0.004f), rimScale, rimMat, face);
        FaceSphere("ContourOeil_D", FacePoint( eyeX, eyeY, 0.004f), rimScale, rimMat, face);
        FaceSphere("Oeil_G",        FacePoint(-eyeX, eyeY, 0.02f),  eyeScale, eyeMat, face);
        FaceSphere("Oeil_D",        FacePoint( eyeX, eyeY, 0.02f),  eyeScale, eyeMat, face);

        Vector3 big = new Vector3(0.065f, 0.085f, 0.02f);
        Vector3 small = new Vector3(0.028f, 0.036f, 0.015f);
        FaceSphere("Reflet_G_Grand", FacePoint(-eyeX + 0.045f, eyeY + 0.09f, 0.06f), big,   shineMat, face);
        FaceSphere("Reflet_G_Petit", FacePoint(-eyeX - 0.04f,  eyeY - 0.08f, 0.05f), small, shineMat, face);
        FaceSphere("Reflet_D_Grand", FacePoint( eyeX + 0.045f, eyeY + 0.09f, 0.06f), big,   shineMat, face);
        FaceSphere("Reflet_D_Petit", FacePoint( eyeX - 0.04f,  eyeY - 0.08f, 0.05f), small, shineMat, face);

        // Petit sourire : 7 petites perles en arc
        Transform smile = NewChild("Sourire", face);
        for (int i = -3; i <= 3; i++)
        {
            float k = i / 3f;
            float size = 0.026f * (1f - 0.25f * k * k);
            FaceSphere("Perle_" + (i + 3), FacePoint(i * 0.027f, 1.05f + 0.022f * k * k, 0.008f),
                       new Vector3(size, size, 0.014f), mouthMat, smile);
        }
    }

    static void FaceSphere(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        Transform t = Sphere(name, pos, scale, mat, parent).transform;
        // Orienter la sphère selon la courbure du corps (elle "colle" à la peau)
        Vector3 n = new Vector3(pos.x, 0f, pos.z);
        if (n.sqrMagnitude > 0.0001f) t.localRotation = Quaternion.LookRotation(n.normalized);
    }

    // =========================================================================
    //  BRAS ET PLUME
    // =========================================================================

    static void BuildArm(string name, float side, Transform visual, Material mat)
    {
        Transform pivot = NewChild(name, visual);                 // l'épaule (point de rotation)
        pivot.localPosition = new Vector3(side * 0.47f, 0.74f, 0f);
        pivot.localRotation = Quaternion.Euler(0f, 0f, side * -24f);
        Sphere(name + "_Forme", new Vector3(side * 0.2f, 0f, 0f), new Vector3(0.46f, 0.23f, 0.28f), mat, pivot);
    }

    // Plume courbe à deux faces (lame) ou tige fine au centre
    static Mesh BuildFeatherMesh(bool isStem)
    {
        int n = 14; float length = 0.44f; int half = (n + 1) * 2;
        Vector3[] verts = new Vector3[half * 2];
        Vector3[] normals = new Vector3[half * 2];
        int[] tris = new int[n * 12];

        for (int i = 0; i <= n; i++)
        {
            float s = i / (float)n, y = s * length, spineX = 0.07f * s * s;
            float w = isStem ? 0.006f * (1f - s * 0.5f) : 0.075f * Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.65f));
            float z = isStem ? 0.004f : 0f;
            Vector3 left = new Vector3(spineX - w, y, z), right = new Vector3(spineX + w, y, z);
            verts[i * 2] = left; verts[i * 2 + 1] = right;
            verts[half + i * 2] = left; verts[half + i * 2 + 1] = right;
            normals[i * 2] = normals[i * 2 + 1] = Vector3.back;
            normals[half + i * 2] = normals[half + i * 2 + 1] = Vector3.forward;
        }
        int t = 0;
        for (int i = 0; i < n; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris[t++] = a; tris[t++] = c; tris[t++] = d;
            tris[t++] = a; tris[t++] = d; tris[t++] = b;
            tris[t++] = half + a; tris[t++] = half + d; tris[t++] = half + c;
            tris[t++] = half + a; tris[t++] = half + b; tris[t++] = half + d;
        }
        Mesh mesh = new Mesh { name = isStem ? "Plume_Tige" : "Plume_Lame" };
        mesh.vertices = verts; mesh.normals = normals; mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    // =========================================================================
    //  OUTILS
    // =========================================================================

    static Transform NewChild(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static GameObject AddMeshObject(string name, Transform parent, Mesh mesh, Material mat, bool castShadows)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = obj.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return obj;
    }

    static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name;
        Object.DestroyImmediate(obj.GetComponent<Collider>());   // pas de collision : c'est décoratif
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        MeshRenderer r = obj.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return obj;
    }

    // Enregistre un mesh comme fichier .asset (s'il existe déjà, on le met à jour)
    static Mesh SaveMesh(Mesh mesh, string path)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Crée un matériau .mat SEULEMENT s'il n'existe pas : nos réglages manuels sont gardés
    static Material GetOrCreateMaterial(string name, Color color, float smoothness, float emission,
                                        bool transparent = false)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", smoothness);

        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        if (transparent)
        {
            mat.SetFloat("_Surface", 1f);   // 1 = Transparent
            mat.SetFloat("_Blend", 0f);     // 0 = Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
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

    static Color Hex(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        c.a = alpha;
        return c;
    }
}
