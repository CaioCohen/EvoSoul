using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds the independent Stage 02 Draconic Vale without editing Stage 01.</summary>
public static class BuildCelestialGardenStage02
{
    private const string Directory = "Assets/Art/Environment/CelestialGarden/";
    private const string ScenePath = "Assets/Scenes/CelestialGardenStage02.unity";

    private static GameObject Asset(string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Directory + name + ".fbx");
        if (asset == null) throw new Exception("Missing Draconic Vale asset: " + name);
        return asset;
    }

    private static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 position, float yaw = 0f)
    {
        var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
        return item;
    }

    private static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/lumigota_animated.fbx")
        .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__") && c.name.EndsWith(name));

    public static string Main()
    {
        var original = SceneManager.GetActiveScene();
        if (original.path != "Assets/Scenes/BercarioStage01.unity" || original.isDirty)
            throw new Exception("Open a clean BercarioStage01 scene before building Draconic Vale.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new Exception("Draconic Vale already exists; refusing to overwrite it.");

        var stageGameplay = original.GetRootGameObjects().First(o => o.name == "StageGameplay");
        var nurseryNpc = original.GetRootGameObjects().First(o => o.name == "NurseryDroplets").transform.GetChild(0).gameObject;
        var drakeling = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/lumigota_animated.fbx");
        if (drakeling == null) throw new Exception("Missing animated Drakeling Slime.");
        var walk = Clip("Walk");
        var attack = Clip("Attack");
        var death = Clip("Death");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var world = new GameObject("CelestialGardenWorld");
        var terrainAsset = Asset("celestial_terrain");
        var terrain = Place(terrainAsset, world.transform, "CelestialTerrain", Vector3.zero);
        var groundFilter = terrain.GetComponentsInChildren<MeshFilter>().OrderByDescending(m => m.sharedMesh != null ? m.sharedMesh.vertexCount : 0).First();
        var ground = groundFilter.gameObject.AddComponent<MeshCollider>(); ground.sharedMesh = groundFilter.sharedMesh;

        CreateCloudSea(world.transform);
        CreateBoundaries(world.transform);
        var decor = new GameObject("ValeDecoration").transform; decor.SetParent(world.transform, false);
        CreateDecoration(decor);
        ConfigureTreeTrunkColliders(decor);
        CreateLighting(world.transform);

        var gameplay = UnityEngine.Object.Instantiate(stageGameplay);
        gameplay.name = "StageGameplay";
        SceneManager.MoveGameObjectToScene(gameplay, scene);
        var advance = gameplay.GetComponent<StageEvolutionAdvanceHook>();
        if (advance != null) UnityEngine.Object.DestroyImmediate(advance);
        var ledger = gameplay.GetComponent<StageEnergyLedger>();
        ledger.ConfigureStage(2, StageEvolutionLineage.Celestial);
        var player = gameplay.GetComponentInChildren<VirginDropPlayerController>(true);
        player.transform.position = new Vector3(0f, .02f, -3f);
        foreach (var renderer in player.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        var visual = Place(drakeling, player.transform, "LumigotaVisual", player.transform.position);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = drakeling.transform.localRotation;
        var hoverPivot = new GameObject("LumigotaHoverPivot").transform;
        hoverPivot.SetParent(player.transform, false);
        hoverPivot.localPosition = Vector3.up * .35f;
        visual.transform.SetParent(hoverPivot, true);
        visual.transform.localPosition = Vector3.zero;
        player.Configure(visual.transform, visual.GetComponentInChildren<Animator>(), walk, attack);
        var camera = gameplay.GetComponentInChildren<ThirdPersonFollowCamera>(true);
        camera.Configure(player.transform);
        var interaction = player.GetComponent<StageNpcInteractionController>();
        var sequence = gameplay.AddComponent<StageEvolutionSequence>();
        sequence.Configure(ledger, player, visual.transform, camera.GetComponent<Camera>(), camera,
            new Behaviour[] { interaction, player.GetComponent<StageFruitInteractionController>(), player.GetComponent<StageInteractionSelector>() },
            Array.Empty<StageEvolutionSequence.Form>(), null);

        CreateRestorableBushes(world.transform, ground);
        CreateDrakelingNpcs(nurseryNpc, drakeling, walk, death, ground);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save Draconic Vale.");
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        EditorSceneManager.CloseScene(original, true);
        return "Saved Draconic Vale Stage 02 with 10 orange-to-green bushes and a 10 Drakeling NPC cap.";
    }

    private static void CreateCloudSea(Transform world)
    {
        var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "CelestialCloudSea";
        sea.transform.SetParent(world, false);
        sea.transform.position = new Vector3(0f, -6f, 0f);
        sea.transform.localScale = new Vector3(200f, 1f, 200f);
        UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
        sea.GetComponent<MeshRenderer>().sharedMaterial = CreateCloudMaterial();
    }

    private static Material CreateCloudMaterial()
    {
        var path = Directory + "CelestialClouds.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float a = x * Mathf.PI * 2f / size, b = y * Mathf.PI * 2f / size;
            float u = Mathf.Cos(a), v = Mathf.Sin(a), w = Mathf.Cos(b), z = Mathf.Sin(b);
            float n = Mathf.PerlinNoise(3f + u * .8f + w * .5f, 4f + v * .8f + z * .5f);
            n = Mathf.SmoothStep(.34f, .72f, n);
            tex.SetPixel(x, y, Color.Lerp(new Color(.62f,.76f,.89f), new Color(.98f,.98f,1f), n));
        }
        tex.Apply();
        System.IO.File.WriteAllBytes(Directory + "CelestialCloudPattern.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(Directory + "CelestialCloudPattern.png", ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Directory + "CelestialCloudPattern.png");
        importer.wrapMode = TextureWrapMode.Repeat; importer.SaveAndReimport();
        mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture"));
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Directory + "CelestialCloudPattern.png");
        mat.mainTextureScale = new Vector2(16f,16f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    public static string ApplyCloudSea()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new Exception("Open CelestialGardenStage02 first.");
        var world = GameObject.Find("CelestialGardenWorld");
        if (world == null) throw new Exception("CelestialGardenWorld not found.");
        var old = world.transform.Find("ValeOcean");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var previous = world.transform.Find("CelestialCloudSea");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        CreateCloudSea(world.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Celestial ocean replaced by a 2 km textured cloud layer; island boundaries unchanged.";
    }

    // Deliberately use a Unity primitive for the playable island. It avoids
    // FBX axis conversion affecting collision while all visible garden props
    // remain sourced from the Blender asset kit.
    private static MeshCollider CreateTerrain(Transform world)
    {
        var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        island.name = "ValeTerrain";
        island.transform.SetParent(world, false);
        island.transform.position = new Vector3(0f, -.7f, 0f);
        // Stage 01-scale playable land: broad enough for exploration, with the
        // ocean remaining purely visual beyond the physical perimeter.
        island.transform.localScale = new Vector3(96f, .7f, 72f);
        var materialPath = Directory + "CelestialGrass.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.color = new Color(.20f, .48f, .19f, 1f);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        island.GetComponent<MeshRenderer>().sharedMaterial = material;
        var primitiveCollider = island.GetComponent<Collider>();
        UnityEngine.Object.DestroyImmediate(primitiveCollider);
        var meshCollider = island.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = island.GetComponent<MeshFilter>().sharedMesh;
        return meshCollider;
    }

    private static void CreateBoundaries(Transform world)
    {
        var holder = new GameObject("IslandBoundaries").transform; holder.SetParent(world, false);
        for (int i = 0; i < 24; i++)
        {
            float angle = i * 15f * Mathf.Deg2Rad;
            float nextAngle = (i + 1) * 15f * Mathf.Deg2Rad;
            var a = new Vector3(Mathf.Cos(angle) * 46f, 1f, Mathf.Sin(angle) * 34f);
            var b = new Vector3(Mathf.Cos(nextAngle) * 46f, 1f, Mathf.Sin(nextAngle) * 34f);
            var boundary = new GameObject("Boundary_" + i); boundary.transform.SetParent(holder, false);
            boundary.transform.SetPositionAndRotation((a + b) * .5f, Quaternion.LookRotation(b - a));
            boundary.AddComponent<BoxCollider>().size = new Vector3(.6f, 3f, Vector3.Distance(a, b) + .5f);
        }
    }

    private static void CreateDecoration(Transform decor)
    {
        var assets = new[] { "celestial_tree", "celestial_tree", "celestial_stones", "celestial_bush", "celestial_flower", "celestial_crystal" };
        var random = new System.Random(96173);
        for (int i = 0; i < 42; i++)
        {
            string asset = assets[i % assets.Length];
            float angle = (float)(random.NextDouble() * Mathf.PI * 2d);
            float radius = asset == "celestial_tree" ? Mathf.Lerp(20f, 32f, (float)random.NextDouble()) : Mathf.Lerp(10f, 29f, (float)random.NextDouble());
            var p = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius * .72f);
            if (p.sqrMagnitude < 64f) { i--; continue; }
            float yaw = (float)(random.NextDouble() * 360d);
            var placed = Place(Asset(asset), decor, asset + "_" + i, p, yaw);
            if (asset == "celestial_tree") { var colliderHost = new GameObject("TrunkCollider"); colliderHost.transform.SetParent(placed.transform.parent, false); colliderHost.transform.position = p + Vector3.up * 1.1f; var c = colliderHost.AddComponent<CapsuleCollider>(); c.radius = .35f; c.height = 2.2f; }
        }
    }

    private static Material Material(string name, Color color)
    {
        var path = Directory + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    private static Material BarkMaterial() => Material("DraconicBark", new Color(.25f,.15f,.06f));
    private static Material LeafMaterial() => Material("DraconicLeaf", new Color(.20f,.58f,.16f));
    private static Material RockMaterial() => Material("DraconicRock", new Color(.30f,.37f,.34f));
    private static Material FlowerMaterial() => Material("DraconicFlower", new Color(1f,.72f,.12f));

    private static void CreateCompleteTree(Transform parent, string name, Vector3 position, float yaw)
    {
        var root = new GameObject(name); root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f,yaw,0f));
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "TreeTrunk"; trunk.transform.SetParent(root.transform, false);
        trunk.transform.localPosition = Vector3.up * 2f; trunk.transform.localScale = new Vector3(.55f,2f,.55f);
        trunk.GetComponent<MeshRenderer>().sharedMaterial = BarkMaterial();
        UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());
        var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.name = "TreeCanopy"; crown.transform.SetParent(root.transform, false);
        crown.transform.localPosition = Vector3.up * 4.5f; crown.transform.localScale = new Vector3(2.35f,1.65f,2.35f);
        crown.GetComponent<MeshRenderer>().sharedMaterial = LeafMaterial();
        UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());
        var crown2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown2.name = "TreeCanopyTop"; crown2.transform.SetParent(root.transform, false);
        crown2.transform.localPosition = Vector3.up * 5.8f; crown2.transform.localScale = new Vector3(1.5f,1.1f,1.5f);
        crown2.GetComponent<MeshRenderer>().sharedMaterial = LeafMaterial();
        UnityEngine.Object.DestroyImmediate(crown2.GetComponent<Collider>());
    }

    private static void CreateSimpleProp(Transform parent, string name, Vector3 position, float yaw, PrimitiveType type, Vector3 scale, Material material)
    {
        var prop = GameObject.CreatePrimitive(type);
        prop.name = name; prop.transform.SetParent(parent, false);
        Quaternion rotation = Quaternion.Euler(0f,yaw,0f);
        Vector3 heightOffset = Vector3.up * (scale.y * .5f);
        // A decorative log is horizontal; other primitive props stand upright.
        if (type == PrimitiveType.Cylinder)
        {
            rotation *= Quaternion.Euler(0f,0f,90f);
            heightOffset = Vector3.up * scale.x;
        }
        prop.transform.SetPositionAndRotation(position + heightOffset, rotation);
        prop.transform.localScale = scale; prop.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(prop.GetComponent<Collider>());
    }

    private static void ConfigureTreeTrunkColliders(Transform decor)
    {
        foreach (var tree in decor.Cast<Transform>().Where(t => t.name.StartsWith("drk_tree")))
        foreach (var renderer in tree.GetComponentsInChildren<Renderer>(true).Where(r => r.name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            var c = renderer.gameObject.AddComponent<CapsuleCollider>();
            var b = renderer.bounds; var s = renderer.transform.lossyScale;
            c.center = renderer.transform.InverseTransformPoint(b.center); c.direction = 1; c.isTrigger = false;
            c.height = Mathf.Max(.2f, b.size.y / Mathf.Max(.0001f, Mathf.Abs(s.y)));
            c.radius = Mathf.Max(.05f, Mathf.Min(b.size.x / Mathf.Max(.0001f, Mathf.Abs(s.x)), b.size.z / Mathf.Max(.0001f, Mathf.Abs(s.z))) * .32f);
        }
    }

    private static void CreateLighting(Transform world)
    {
        var sun = new GameObject("ValeSun").AddComponent<Light>(); sun.transform.SetParent(world, false);
        sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(.96f, .92f, .78f); sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
    }

    private static void CreateRestorableBushes(Transform world, Collider ground)
    {
        var holder = new GameObject("CelestialFruitPlants").transform; holder.SetParent(world, false);
        for (int i = 0; i < 10; i++)
        {
            float angle = i * 137.50776f * Mathf.Deg2Rad, radius = 8f + (i % 3) * 6f;
            var pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            var bush = new GameObject("FruitPlant_" + (i + 1).ToString("00")); bush.transform.SetParent(holder, false); bush.transform.position = pos;
            var orange = Place(Asset("celestial_fruitplant_leaves"), bush.transform, "Orange", pos, i * 29f);
            var green = Place(Asset("celestial_fruitplant_fruited"), bush.transform, "Green", pos, i * 29f);
            var hit = bush.AddComponent<SphereCollider>(); hit.center = new Vector3(0f, .55f, 0f); hit.radius = .65f;
            bush.AddComponent<CelestialFruitPlant>().Configure(orange, green);
        }
    }

    private static void CreateDrakelingNpcs(GameObject originalNpc, GameObject drakeling, AnimationClip walk, AnimationClip death, Collider ground)
    {
        var template = UnityEngine.Object.Instantiate(originalNpc); template.name = "LumigotaNpcTemplate";
        SceneManager.MoveGameObjectToScene(template, SceneManager.GetActiveScene()); template.SetActive(false);
        var oldVisual = template.transform.Find("VisualBody"); if (oldVisual != null) UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);
        var oldPuddle = template.transform.Find("PuddleVisual"); if (oldPuddle != null) UnityEngine.Object.DestroyImmediate(oldPuddle.gameObject);
        var visual = Place(drakeling, template.transform, "LumigotaVisual", template.transform.position);
        visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = drakeling.transform.localRotation;
        var npc = template.GetComponent<StageDropletNpcTarget>(); npc.ConfigurePresentation(visual.transform, null, walk, death); npc.ConfigureGroundCollider(ground);
        var data = new SerializedObject(npc); data.FindProperty("fadeRenderers").arraySize = 0; data.FindProperty("wanderSpeed").floatValue = .72f; data.FindProperty("wanderRadius").floatValue = 1.7f; data.FindProperty("hoverHeight").floatValue = .35f; data.ApplyModifiedPropertiesWithoutUndo();
        var spawner = new GameObject("LumigotaNpcSpawner").AddComponent<ProfaneNpcSpawner>(); spawner.Configure(template, 10, 15f);
    }
}

