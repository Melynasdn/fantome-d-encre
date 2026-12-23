// ============================================================================
//  MenuSceneBuilder.cs  —  OUTIL D'ÉDITEUR : construit la scène du menu principal
//  (Plume qui flotte devant un mur de livres, chandeliers, rayon de lune, poussière)
//  et règle l'ordre des scènes : 0 = MenuPrincipal, 1 = BibliothequeDeMinuit.
// ============================================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class MenuSceneBuilder
{
    const string MenuPath  = "Assets/_Project/Scenes/MenuPrincipal.unity";
    const string LevelPath = "Assets/_Project/Scenes/BibliothequeDeMinuit.unity";
    const string PlumePrefab = "Assets/_Project/Prefabs/Plume.prefab";

    [MenuItem("Fantôme d'Encre/Reconstruire le menu principal")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        DecorKit.PrepareAll();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- Caméra + post-processing ----
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(-0.2f, 1.75f, -4.6f);
        camGo.transform.LookAt(new Vector3(0.6f, 1.45f, 0.8f));
        cam.fieldOfView = 50f;

        GameObject volGo = new GameObject("Global Volume");
        Volume vol = volGo.AddComponent<Volume>();

        GameObject moonGo = new GameObject("Lune");
        Light moon = moonGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        DecorKit.Atmosphere(moon, cam, vol);
        RenderSettings.fogDensity = 0.03f;

        // ---- Le décor : sol de marbre, mur de livres, fenêtre, chandeliers ----
        Transform set = new GameObject("Decor").transform;
        GameObject floor = DecorKit.Prim(PrimitiveType.Cube, "Sol", set, new Vector3(0, -0.25f, 2f), new Vector3(16f, 0.5f, 12f), DecorKit.Marbre, null, true);
        DecorKit.SetMat(floor, DecorKit.Marbre, AutoTiling.Mode.Floor, new Vector2(3f, 3f));
        GameObject wall = DecorKit.Prim(PrimitiveType.Cube, "Mur", set, new Vector3(0, 4.5f, 5.25f), new Vector3(16f, 9f, 0.5f), DecorKit.Pierre, null, true);
        DecorKit.SetMat(wall, DecorKit.Pierre, AutoTiling.Mode.Wall, new Vector2(4f, 4f));

        DecorKit.MeshBuilder wood = new DecorKit.MeshBuilder(), books = new DecorKit.MeshBuilder();
        DecorKit.ShelfRun(wood, books, set, new Vector3(-7.5f, 0, 5f), new Vector3(-1.6f, 0, 5f), Vector3.back, 0f, 5.6f);
        DecorKit.ShelfRun(wood, books, set, new Vector3(3.2f, 0, 5f), new Vector3(7.5f, 0, 5f), Vector3.back, 0f, 5.6f);
        DecorKit.FinishShelves(wood, books, set, "Menu");
        DecorKit.Window(set, new Vector3(0.8f, 4.3f, 4.98f), Vector3.back, 3.4f, 5.6f, 7f);

        DecorKit.Candelabra(set, new Vector3(-3.2f, 0f, 2.4f));
        DecorKit.Candelabra(set, new Vector3(3.6f, 0f, 2.8f));
        GameObject table = DecorKit.Prim(PrimitiveType.Cube, "Table", set, new Vector3(-1.9f, 0.4f, 0.9f), new Vector3(1.6f, 0.8f, 0.9f), DecorKit.Bois, null, true);
        DecorKit.SetMat(table, DecorKit.Bois, AutoTiling.Mode.Wall, new Vector2(2f, 2f));
        DecorKit.Candle(set, new Vector3(-2.4f, 0.8f, 0.9f), true, 4f, 1.4f);
        DecorKit.Prim(PrimitiveType.Cube, "LivreOuvert", set, new Vector3(-1.7f, 0.82f, 0.85f), new Vector3(0.6f, 0.03f, 0.42f), DecorKit.Parchemin);

        GameObject dust = new GameObject("Poussiere");
        dust.transform.SetParent(set, false);
        dust.transform.position = new Vector3(0.5f, 2.5f, 2f);
        dust.AddComponent<AmbientDust>().size = new Vector3(9f, 5f, 6f);
        DecorKit.Probe(set, new Vector3(0, 3f, 2f), new Vector3(16f, 9f, 12f));

        // ---- Plume, qui flotte et cligne des yeux ----
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlumePrefab);
        if (prefab != null)
        {
            GameObject plume = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            plume.transform.SetPositionAndRotation(new Vector3(1.2f, 0.35f, 1.2f), Quaternion.Euler(0f, 195f, 0f));
        }

        // ---- Systèmes : musique + menu ----
        GameObject systems = new GameObject("Systemes");
        systems.AddComponent<AudioManager>();
        systems.AddComponent<MainMenu>();

        EditorSceneManager.SaveScene(scene, MenuPath);

        // ---- Ordre des scènes du jeu exporté ----
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(LevelPath, true)
        };

        EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
        Debug.Log("📜 Menu principal créé : " + MenuPath);
    }
}
