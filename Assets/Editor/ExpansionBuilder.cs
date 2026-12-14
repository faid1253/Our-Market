using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the first-market expansion (expansion-spec.md) into the open
/// scene: materials, item models, item / crop / recipe / animal data, and
/// the scene objects (Market Hall, fields, machines, pens, displays, the
/// helper), then wires them into the existing systems (spawner, save,
/// side panel, progression).
///
/// Repeatable: assets are created once and updated in place (GUIDs kept);
/// the scene root "Expansion" is rebuilt from scratch each run. Existing
/// tomato-market objects are only referenced, never rebuilt. Must run
/// outside Play Mode.
/// PLACEHOLDER ART: every model is made from Unity primitives.
/// </summary>
public static class ExpansionBuilder
{
    private const string MatDir = "Assets/Materials/Expansion";
    private const string PrefabDir = "Assets/Prefabs/Items";
    private const string ItemDir = "Assets/ScriptableObjects/Items";
    private const string CropDir = "Assets/ScriptableObjects/Crops";
    private const string RecipeDir = "Assets/ScriptableObjects/Recipes";
    private const string AnimalDir = "Assets/ScriptableObjects/Animals";

    private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    private static readonly Dictionary<string, ItemDefinition> items = new Dictionary<string, ItemDefinition>();
    private static StringBuilder log;

    // Scene references gathered once per build.
    private static MarketEconomy economy;
    private static GameObject templateMarker;
    private static GameObject templateZone;
    private static Font font;

    [MenuItem("Our Market/Build Expansion Content")]
    public static void BuildMenu() => Debug.Log(BuildAll());

    public static string BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return "ABORTED: exit Play Mode first.";

        log = new StringBuilder();
        mats.Clear();
        items.Clear();
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        EnsureFolder("Assets/Materials", "Expansion");
        EnsureFolder("Assets/Prefabs", "Items");
        EnsureFolder("Assets/ScriptableObjects", "Recipes");
        EnsureFolder("Assets/ScriptableObjects", "Animals");

        BuildMaterials();
        BuildItems();
        CropDefinition corn = Crop("CornCrop", "corn_plant", items["corn"], 22f, 22f, 4);
        CropDefinition wheat = Crop("WheatCrop", "wheat_plant", items["wheat"], 18f, 18f, 4);

        RecipeDefinition flour = Recipe("Recipe_Flour", "flour", "Flour", new[] { Amt("wheat", 2) }, new[] { Amt("flour", 2) }, 6f, "", "Milling");
        RecipeDefinition bread = Recipe("Recipe_Bread", "bread", "Bread", new[] { Amt("flour", 2) }, new[] { Amt("bread", 2) }, 8f, "Water (free tap)", "Baking");
        RecipeDefinition feed = Recipe("Recipe_Feed", "animal_feed", "Animal feed", new[] { Amt("corn", 2) }, new[] { Amt("animal_feed", 3) }, 5f, "", "Pressing");
        RecipeDefinition butter = Recipe("Recipe_Butter", "butter", "Butter", new[] { Amt("milk", 2) }, new[] { Amt("butter", 1) }, 7f, "", "Churning");
        RecipeDefinition cheese = Recipe("Recipe_Cheese", "cheese", "Cheese", new[] { Amt("milk", 3) }, new[] { Amt("cheese", 1) }, 10f, "", "Making cheese");

        AnimalDefinition chicken = Animal("Chicken", "chicken", "Chicken", AnimalLook.Chicken, items["animal_feed"], 3, items["egg"], 12f, 1.5f, 0.9f, 1f);
        AnimalDefinition cow = Animal("Cow", "cow", "Cow", AnimalLook.Cow, items["animal_feed"], 2, items["milk"], 18f, 2.5f, 0.6f, 1f);

        AssetDatabase.SaveAssets();

        BuildScene(corn, wheat, flour, bread, feed, butter, cheese, chicken, cow);

        return log.ToString();
    }

    // =====================================================================
    // Materials
    // =====================================================================

    private static void BuildMaterials()
    {
        Mat("Corn", new Color(0.98f, 0.82f, 0.22f));
        Mat("Husk", new Color(0.50f, 0.74f, 0.32f));
        Mat("CornStalk", new Color(0.36f, 0.64f, 0.28f));
        Mat("Wheat", new Color(0.93f, 0.77f, 0.38f));
        Mat("WheatGreen", new Color(0.58f, 0.76f, 0.36f));
        Mat("WheatTie", new Color(0.55f, 0.35f, 0.18f));
        Mat("Sack", new Color(0.96f, 0.93f, 0.85f));
        Mat("SackBand", new Color(0.30f, 0.52f, 0.86f));
        Mat("FeedBag", new Color(0.74f, 0.56f, 0.33f));
        Mat("FeedBand", new Color(0.36f, 0.62f, 0.30f));
        Mat("Egg", new Color(0.99f, 0.94f, 0.84f));
        Mat("Milk", new Color(0.97f, 0.97f, 0.97f), 0.4f);
        Mat("MilkCap", new Color(0.25f, 0.50f, 0.92f), 0.3f);
        Mat("Bread", new Color(0.84f, 0.56f, 0.26f));
        Mat("BreadCrust", new Color(0.60f, 0.36f, 0.15f));
        Mat("Butter", new Color(0.99f, 0.92f, 0.55f));
        Mat("Wrapper", new Color(0.97f, 0.97f, 0.95f));
        Mat("Cheese", new Color(1.00f, 0.77f, 0.24f));
        Mat("Metal", new Color(0.72f, 0.75f, 0.78f), 0.55f);
        Mat("Brick", new Color(0.74f, 0.39f, 0.28f));
        Mat("OvenGlow", new Color(0.30f, 0.11f, 0.06f));
        Mat("Fridge", new Color(0.95f, 0.97f, 1.00f), 0.35f);
        Mat("FridgeTrim", new Color(0.55f, 0.78f, 0.96f), 0.3f);
        Mat("Fence", new Color(0.82f, 0.64f, 0.42f));
        Mat("Straw", new Color(0.94f, 0.83f, 0.46f));
        Mat("Pasture", new Color(0.47f, 0.79f, 0.36f));
        Mat("CoopGround", new Color(0.80f, 0.70f, 0.48f));
        Mat("Roof", new Color(0.80f, 0.32f, 0.26f));
        Mat("Water", new Color(0.36f, 0.62f, 0.96f), 0.5f);
        Mat("MillGreen", new Color(0.42f, 0.64f, 0.48f));
        Mat("Dark", new Color(0.22f, 0.16f, 0.12f));
        Mat("Cream", new Color(0.98f, 0.94f, 0.84f));

        // Existing project materials reused.
        Existing("WoodHoney", "Assets/Materials/Mat_WoodHoney.mat");
        Existing("WoodDark", "Assets/Materials/Mat_WoodDark.mat");
        Existing("Wood", "Assets/Materials/Mat_Wood.mat");
        Existing("Stone", "Assets/Materials/Mat_Stone.mat");
        Existing("Dirt", "Assets/Materials/Mat_Dirt.mat");
        Existing("Plant", "Assets/Materials/Mat_Plant.mat");
        Existing("SignBoard", "Assets/Materials/Mat_SignBoard.mat");
        Existing("BarBg", "Assets/Materials/Mat_BuildBarBg.mat");
        Existing("BarFill", "Assets/Materials/Mat_BuildFill.mat");
        Existing("Leaf", "Assets/Materials/Mat_Leaf.mat");
        Existing("Flower", "Assets/Materials/Mat_Flower.mat");
    }

    private static Material Mat(string key, Color color, float gloss = 0.12f)
    {
        string path = MatDir + "/Mat_" + key + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(m);
        mats[key] = m;
        return m;
    }

    private static void Existing(string key, string path)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { log.AppendLine("WARN missing material " + path); m = Mat(key, Color.magenta); }
        mats[key] = m;
    }

    // =====================================================================
    // Items: prefab views + definitions
    // =====================================================================

    private static void BuildItems()
    {
        Item("corn", "Corn", ItemCategory.Produce, 0.2f, 6, root =>
        {
            P(PrimitiveType.Capsule, "Cob", root, Vector3.zero, new Vector3(0.17f, 0.2f, 0.17f), "Corn", new Vector3(0, 0, 90));
            P(PrimitiveType.Cube, "HuskA", root, new Vector3(-0.17f, 0.03f, 0.04f), new Vector3(0.2f, 0.05f, 0.12f), "Husk", new Vector3(0, 20, 15));
            P(PrimitiveType.Cube, "HuskB", root, new Vector3(-0.17f, -0.02f, -0.05f), new Vector3(0.2f, 0.05f, 0.12f), "Husk", new Vector3(0, -20, -10));
        });
        Item("wheat", "Wheat", ItemCategory.Produce, 0.2f, 3, root =>
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 o = new Vector3(0f, Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f);
                P(PrimitiveType.Cylinder, "Stalk" + i, root, o, new Vector3(0.03f, 0.2f, 0.03f), "Wheat", new Vector3(0, 0, 90));
                P(PrimitiveType.Sphere, "Head" + i, root, o * 1.5f + new Vector3(0.2f, 0f, 0f), new Vector3(0.12f, 0.06f, 0.06f), "Wheat");
            }
            P(PrimitiveType.Cylinder, "Tie", root, Vector3.zero, new Vector3(0.15f, 0.025f, 0.15f), "WheatTie", new Vector3(0, 0, 90));
        });
        Item("flour", "Flour", ItemCategory.Ingredient, 0.32f, 11, root =>
        {
            P(PrimitiveType.Cube, "Sack", root, Vector3.zero, new Vector3(0.34f, 0.28f, 0.26f), "Sack");
            P(PrimitiveType.Cube, "Band", root, Vector3.zero, new Vector3(0.345f, 0.08f, 0.265f), "SackBand");
            P(PrimitiveType.Sphere, "Knot", root, new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.07f, 0.1f), "Sack");
        });
        Item("animal_feed", "Animal feed", ItemCategory.Ingredient, 0.32f, 0, root =>
        {
            P(PrimitiveType.Cube, "Bag", root, Vector3.zero, new Vector3(0.36f, 0.28f, 0.26f), "FeedBag");
            P(PrimitiveType.Cube, "Band", root, Vector3.zero, new Vector3(0.365f, 0.08f, 0.265f), "FeedBand");
            P(PrimitiveType.Sphere, "Knot", root, new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.07f, 0.1f), "FeedBag");
        });
        Item("egg", "Egg", ItemCategory.AnimalProduct, 0.2f, 9, root =>
        {
            P(PrimitiveType.Sphere, "Egg", root, Vector3.zero, new Vector3(0.15f, 0.19f, 0.15f), "Egg");
        });
        Item("milk", "Milk", ItemCategory.AnimalProduct, 0.4f, 12, root =>
        {
            P(PrimitiveType.Cylinder, "Bottle", root, Vector3.zero, new Vector3(0.15f, 0.15f, 0.15f), "Milk");
            P(PrimitiveType.Cylinder, "Neck", root, new Vector3(0f, 0.17f, 0f), new Vector3(0.09f, 0.03f, 0.09f), "Milk");
            P(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, 0.21f, 0f), new Vector3(0.095f, 0.015f, 0.095f), "MilkCap");
            P(PrimitiveType.Cylinder, "Label", root, Vector3.zero, new Vector3(0.155f, 0.04f, 0.155f), "MilkCap");
        });
        Item("bread", "Bread", ItemCategory.PreparedGood, 0.24f, 24, root =>
        {
            P(PrimitiveType.Capsule, "Loaf", root, Vector3.zero, new Vector3(0.22f, 0.22f, 0.2f), "Bread", new Vector3(0, 0, 90));
            for (int i = 0; i < 3; i++)
                P(PrimitiveType.Cube, "Score" + i, root, new Vector3(-0.1f + i * 0.1f, 0.095f, 0f), new Vector3(0.025f, 0.02f, 0.14f), "BreadCrust", new Vector3(0, 25, 0));
        });
        Item("butter", "Butter", ItemCategory.PreparedGood, 0.14f, 30, root =>
        {
            P(PrimitiveType.Cube, "Block", root, Vector3.zero, new Vector3(0.28f, 0.11f, 0.16f), "Butter");
            P(PrimitiveType.Cube, "Wrap", root, Vector3.zero, new Vector3(0.12f, 0.115f, 0.165f), "Wrapper");
        });
        Item("cheese", "Cheese", ItemCategory.PreparedGood, 0.2f, 45, root =>
        {
            P(PrimitiveType.Cylinder, "Wheel", root, Vector3.zero, new Vector3(0.32f, 0.08f, 0.32f), "Cheese");
            P(PrimitiveType.Cube, "Cut", root, new Vector3(0.09f, 0f, 0.09f), new Vector3(0.12f, 0.161f, 0.12f), "Cream", new Vector3(0, 45, 0));
        });

        items["tomato"] = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/Tomato.asset");
    }

    private static void Item(string id, string display, ItemCategory category, float stackHeight, int price, System.Action<Transform> build)
    {
        string assetName = ToPascal(id);
        string prefabPath = PrefabDir + "/" + assetName + ".prefab";

        GameObject temp = new GameObject(assetName);
        build(temp.transform);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
        Object.DestroyImmediate(temp);

        string path = ItemDir + "/" + assetName + ".asset";
        ItemDefinition def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (def == null)
        {
            def = ScriptableObject.CreateInstance<ItemDefinition>();
            AssetDatabase.CreateAsset(def, path);
        }
        SerializedObject so = new SerializedObject(def);
        so.FindProperty("itemId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("category").enumValueIndex = (int)category;
        so.FindProperty("visualPrefab").objectReferenceValue = prefab;
        so.FindProperty("stackHeight").floatValue = stackHeight;
        so.FindProperty("saleValue").intValue = price;
        so.ApplyModifiedPropertiesWithoutUndo();
        items[id] = def;
    }

    private static string ToPascal(string id)
    {
        string[] parts = id.Split('_');
        StringBuilder sb = new StringBuilder();
        foreach (string p in parts) if (p.Length > 0) sb.Append(char.ToUpperInvariant(p[0])).Append(p.Substring(1));
        return sb.ToString();
    }

    // =====================================================================
    // Crops, recipes, animals
    // =====================================================================

    private static CropDefinition Crop(string assetName, string cropId, ItemDefinition item, float grow, float regrow, int yield)
    {
        string path = CropDir + "/" + assetName + ".asset";
        CropDefinition c = AssetDatabase.LoadAssetAtPath<CropDefinition>(path);
        if (c == null) { c = ScriptableObject.CreateInstance<CropDefinition>(); AssetDatabase.CreateAsset(c, path); }
        SerializedObject so = new SerializedObject(c);
        so.FindProperty("cropId").stringValue = cropId;
        so.FindProperty("producedItem").objectReferenceValue = item;
        so.FindProperty("plantDwell").floatValue = 0.4f;
        so.FindProperty("growthTime").floatValue = grow;
        so.FindProperty("regrowTime").floatValue = regrow;
        so.FindProperty("harvestDwell").floatValue = 0.25f;
        so.FindProperty("harvestInterval").floatValue = 0.2f;
        so.FindProperty("yieldPerCycle").intValue = yield;
        so.FindProperty("regrows").boolValue = true;
        so.FindProperty("seedlingFraction").floatValue = 0.25f;
        so.FindProperty("ripeningFraction").floatValue = 0.7f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return c;
    }

    private static ItemAmount Amt(string id, int count) => new ItemAmount { item = items[id], count = count };

    private static RecipeDefinition Recipe(string assetName, string id, string display, ItemAmount[] inputs, ItemAmount[] outputs,
        float duration, string utility, string verb)
    {
        string path = RecipeDir + "/" + assetName + ".asset";
        RecipeDefinition r = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(path);
        if (r == null) { r = ScriptableObject.CreateInstance<RecipeDefinition>(); AssetDatabase.CreateAsset(r, path); }
        SerializedObject so = new SerializedObject(r);
        so.FindProperty("recipeId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        SetAmounts(so.FindProperty("inputs"), inputs);
        SetAmounts(so.FindProperty("outputs"), outputs);
        so.FindProperty("duration").floatValue = duration;
        so.FindProperty("utilityNote").stringValue = utility;
        so.FindProperty("workingVerb").stringValue = verb;
        so.ApplyModifiedPropertiesWithoutUndo();
        return r;
    }

    private static void SetAmounts(SerializedProperty list, ItemAmount[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("item").objectReferenceValue = values[i].item;
            e.FindPropertyRelative("count").intValue = values[i].count;
        }
    }

    private static AnimalDefinition Animal(string assetName, string id, string display, AnimalLook look, ItemDefinition feedItem,
        int cyclesPerFeed, ItemDefinition produced, float seconds, float eat, float walk, float scale)
    {
        string path = AnimalDir + "/" + assetName + ".asset";
        AnimalDefinition a = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(path);
        if (a == null) { a = ScriptableObject.CreateInstance<AnimalDefinition>(); AssetDatabase.CreateAsset(a, path); }
        SerializedObject so = new SerializedObject(a);
        so.FindProperty("speciesId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("look").enumValueIndex = (int)look;
        so.FindProperty("feedItem").objectReferenceValue = feedItem;
        so.FindProperty("cyclesPerFeed").intValue = cyclesPerFeed;
        so.FindProperty("producedItem").objectReferenceValue = produced;
        so.FindProperty("productionSeconds").floatValue = seconds;
        so.FindProperty("eatSeconds").floatValue = eat;
        so.FindProperty("walkSpeed").floatValue = walk;
        so.FindProperty("bodyScale").floatValue = scale;
        so.ApplyModifiedPropertiesWithoutUndo();
        return a;
    }

    // =====================================================================
    // Scene
    // =====================================================================

    private class Pad
    {
        public ConstructionZone Zone;
        public GameObject Root;
        public GameObject Built;
    }

    private static void BuildScene(CropDefinition cornCrop, CropDefinition wheatCrop, RecipeDefinition flour, RecipeDefinition bread,
        RecipeDefinition feed, RecipeDefinition butter, RecipeDefinition cheese, AnimalDefinition chicken, AnimalDefinition cow)
    {
        var scene = EditorSceneManager.GetActiveScene();

        GameObject old = SceneRoot("Expansion");
        if (old != null) Object.DestroyImmediate(old);

        economy = Object.FindObjectOfType<MarketEconomy>();
        GameObject garden2 = SceneRoot("Build_GardenBed2");
        templateMarker = garden2.transform.Find("Marker").gameObject;
        templateZone = garden2.transform.Find("FundingZone").gameObject;

        GameObject root = new GameObject("Expansion");
        Transform wp = Child(root.transform, "CustomerWaypoints");
        Transform lanes = Child(root.transform, "HelperLanes");

        // ---- world size and decor that moves out of the way ----
        GameObject floor = SceneRoot("MarketFloor");
        floor.transform.localScale = new Vector3(7f, 1f, 7f);
        MoveTree(new Vector3(15f, 0f, 5f), new Vector3(24f, 0f, 4.5f));
        MoveTree(new Vector3(15.5f, 0f, -3f), new Vector3(25f, 0f, -6f));
        MoveTree(new Vector3(9f, 0f, 8.5f), new Vector3(7f, 0f, 11.6f));

        // ---- customer waypoints ----
        Transform doorOut = Point(wp, "HallDoorOut", new Vector3(2.2f, 0.1f, 3.2f));
        Transform doorIn = Point(wp, "HallDoorIn", new Vector3(2.2f, 0.1f, 5.0f));
        Transform aisle = Point(wp, "HallAisle", new Vector3(2.2f, 0.1f, 8.8f));
        Transform front1 = Point(wp, "ShopFrontEast", new Vector3(2.2f, 0.1f, -4.6f));
        Transform front2 = Point(wp, "ShopFrontWest", new Vector3(-3.0f, 0.1f, -4.6f));
        Transform[] frontApproach = { doorOut, doorIn };
        Transform[] frontLeave = { doorIn, doorOut, front1, front2 };
        Transform[] backApproach = { doorOut, doorIn, aisle };
        Transform[] backLeave = { aisle, doorIn, doorOut, front1, front2 };

        // ---- Market Hall ----
        Pad hall = MakePad(root.transform, "market_hall", "Market Hall", 120, new Vector3(1.6f, 0f, 2.9f), "Build_MarketHall");
        BuildHall(hall);

        // ---- fields ----
        Pad cornField = MakePad(root.transform, "corn_field", "Corn Field", 80, new Vector3(15.0f, 0f, 4.3f), "Build_CornField");
        GardenBed cornBed = BuildField(cornField, "garden_corn_1", cornCrop, new Vector3(15.0f, 0f, 1.0f), CropLook.Stalks, "CornStalk", "Husk", "Corn", 1.6f, 1.1f);
        Pad wheatField = MakePad(root.transform, "wheat_field", "Wheat Field", 160, new Vector3(15.0f, 0f, -7.0f), "Build_WheatField");
        GardenBed wheatBed = BuildField(wheatField, "garden_wheat_1", wheatCrop, new Vector3(15.0f, 0f, -3.6f), CropLook.Grain, "WheatGreen", "WheatGreen", "Wheat", 0.9f, 1.0f);

        // ---- displays (Market Hall) ----
        const float frontZ = 7.1f, backZ = 11.1f;
        Pad cornBinPad = MakePad(root.transform, "corn_bin", "Corn Bin", 100, new Vector3(-3.6f, 0f, frontZ - 1.5f), "Build_CornBin");
        DisplayShelf cornBin = BuildDisplay(cornBinPad, "shelf_corn_1", "Corn bin", items["corn"], 16, new Vector3(-3.6f, 0f, frontZ),
            DisplayStyle.Crate, 4, 0.42f, 0.2f, 0.1f, Vector3.zero, frontApproach, frontLeave, 1f, 2);
        Pad flourPad = MakePad(root.transform, "flour_shelf", "Flour Shelf", 180, new Vector3(-1.2f, 0f, frontZ - 1.5f), "Build_FlourShelf");
        DisplayShelf flourShelf = BuildDisplay(flourPad, "shelf_flour_1", "Flour shelf", items["flour"], 12, new Vector3(-1.2f, 0f, frontZ),
            DisplayStyle.Shelving, 4, 0.44f, 0f, 0.4f, Vector3.zero, frontApproach, frontLeave, 0.8f, 2);
        Pad breadPad = MakePad(root.transform, "bread_case", "Bread Case", 220, new Vector3(4.0f, 0f, frontZ - 1.5f), "Build_BreadCase");
        DisplayShelf breadCase = BuildDisplay(breadPad, "shelf_bread_1", "Bread case", items["bread"], 12, new Vector3(4.0f, 0f, frontZ),
            DisplayStyle.Bakery, 4, 0.44f, 0.3f, 0.06f, Vector3.zero, frontApproach, frontLeave, 1f, 2);
        Pad eggPad = MakePad(root.transform, "egg_rack", "Egg Rack", 260, new Vector3(-3.6f, 0f, backZ - 1.5f), "Build_EggRack");
        DisplayShelf eggRack = BuildDisplay(eggPad, "shelf_egg_1", "Egg rack", items["egg"], 12, new Vector3(-3.6f, 0f, backZ),
            DisplayStyle.EggTray, 6, 0.26f, 0.3f, 0.05f, Vector3.zero, backApproach, backLeave, 1f, 2);
        Pad milkPad = MakePad(root.transform, "milk_cooler", "Milk Cooler", 450, new Vector3(-1.2f, 0f, backZ - 1.5f), "Build_MilkCooler");
        DisplayShelf milkCooler = BuildDisplay(milkPad, "shelf_milk_1", "Milk cooler", items["milk"], 12, new Vector3(-1.2f, 0f, backZ),
            DisplayStyle.Fridge, 6, 0.28f, 0f, 0.6f, Vector3.zero, backApproach, backLeave, 1f, 2);
        Pad butterPad = MakePad(root.transform, "butter_case", "Butter Case", 350, new Vector3(1.2f, 0f, backZ - 1.5f), "Build_ButterCase");
        DisplayShelf butterCase = BuildDisplay(butterPad, "shelf_butter_1", "Butter case", items["butter"], 12, new Vector3(1.2f, 0f, backZ),
            DisplayStyle.Chilled, 4, 0.38f, 0.28f, 0.04f, Vector3.zero, backApproach, backLeave, 0.7f, 1);
        Pad cheesePad = MakePad(root.transform, "cheese_case", "Cheese Case", 400, new Vector3(3.6f, 0f, backZ - 1.5f), "Build_CheeseCase");
        DisplayShelf cheeseCase = BuildDisplay(cheesePad, "shelf_cheese_1", "Cheese case", items["cheese"], 12, new Vector3(3.6f, 0f, backZ),
            DisplayStyle.Deli, 4, 0.4f, 0.3f, 0.06f, Vector3.zero, backApproach, backLeave, 0.7f, 1);

        // ---- machines ----
        Pad millPad = MakePad(root.transform, "grain_mill", "Grain Mill", 300, new Vector3(19.5f, 0f, -6.6f), "Build_GrainMill");
        ProcessingStation mill = BuildMachine(millPad, "station_grain_mill", "Grain mill", MachineKind.GrainMill, new Vector3(19.5f, 0f, -3.6f), new[] { flour }, 6, 6, "Wheat in", "Flour out");
        Pad ovenPad = MakePad(root.transform, "bakery_oven", "Bakery Oven", 450, new Vector3(8.2f, 0f, 4.8f), "Build_Oven");
        ProcessingStation oven = BuildMachine(ovenPad, "station_oven", "Bakery oven", MachineKind.Oven, new Vector3(8.2f, 0f, 6.0f), new[] { bread }, 6, 6, "Flour in", "Bread out");
        Pad feedPad = MakePad(root.transform, "feed_mill", "Feed Mill", 350, new Vector3(19.5f, 0f, -1.2f), "Build_FeedMill");
        ProcessingStation feedMill = BuildMachine(feedPad, "station_feed_mill", "Feed mill", MachineKind.FeedMill, new Vector3(19.5f, 0f, 1.2f), new[] { feed }, 6, 6, "Corn in", "Feed out");
        Pad dairyPad = MakePad(root.transform, "dairy_processor", "Dairy Processor", 1200, new Vector3(18.9f, 0f, 3.2f), "Build_DairyProcessor");
        ProcessingStation dairy = BuildMachine(dairyPad, "station_dairy", "Dairy processor", MachineKind.Dairy, new Vector3(18.9f, 0f, 5.6f), new[] { butter, cheese }, 6, 4, "Milk in", "Dairy out");

        // ---- animals ----
        Pad coopPad = MakePad(root.transform, "chicken_coop", "Chicken Coop", 550, new Vector3(12.5f, 0f, 6.0f), "Build_ChickenCoop");
        AnimalPen coop = BuildPen(coopPad, "pen_chickens", "Chicken coop", chicken, 2, new Vector3(12.5f, 0f, 9.5f), new Vector2(5f, 4f), false);
        Pad cowPad = MakePad(root.transform, "cow_pasture", "Cow Pasture", 950, new Vector3(21.5f, 0f, 6.6f), "Build_CowPasture");
        AnimalPen pasture = BuildPen(cowPad, "pen_cows", "Cow pasture", cow, 1, new Vector3(21.5f, 0f, 10.5f), new Vector2(6f, 5f), true);

        // ---- helper ----
        GardenBed tomato1 = FindGarden("garden_tomato_1");
        GardenBed tomato2 = FindGarden("garden_tomato_2");
        DisplayShelf tomatoShelf = FindShelf("shelf_tomato_1");
        Pad hutPad = MakePad(root.transform, "helper_hut", "Helper's Hut", 300, new Vector3(6.2f, 0f, -6.8f), "Build_HelperHut");
        HelperWorker helper = BuildHelper(hutPad, lanes, tomato1, tomato2, tomatoShelf, cornBed, cornBin);

        // ---- progression graph (ordered: requirements first) ----
        ExpansionProgression expansion = root.AddComponent<ExpansionProgression>();
        var entries = new List<(Pad pad, Pad[] req, string announce, string built, Transform target)>
        {
            (cornField, new Pad[0], "New: a corn field! Stand on the marker to build it", "Corn grows on tall stalks - pick the cobs when they turn yellow", null),
            (hall, new[] { cornField }, "Your market needs more room - build the Market Hall", "The Market Hall is open! New displays go here", null),
            (cornBinPad, new[] { hall }, "Build a corn bin in the Market Hall", "Stock corn in the corn bin - customers will buy it", null),
            (wheatField, new[] { cornBinPad }, "New: a wheat field!", "Wheat turns golden when ripe - pick the bundles", null),
            (millPad, new[] { wheatField }, "Build a grain mill to turn wheat into flour", "Put 2 wheat in the mill, then collect the flour", null),
            (flourPad, new[] { millPad }, "Build a flour shelf in the Market Hall", "Stock flour sacks on the flour shelf", null),
            (ovenPad, new[] { flourPad }, "Build a bakery oven", "Bring 2 flour to the oven - water comes free from the tap", null),
            (breadPad, new[] { ovenPad }, "Build a bread case for fresh bread", "Fresh bread sells well - stock the bread case", null),
            (hutPad, new[] { breadPad }, "Hire a helper: build the Helper's Hut", "Pip is here! Give Pip a job in the Upgrades panel", null),
            (feedPad, new[] { breadPad }, "Build a feed mill: corn becomes animal feed", "Put 2 corn in the feed mill to make 3 feed bags", null),
            (coopPad, new[] { feedPad }, "Build a chicken coop", "Fill the trough with feed, then collect the eggs", null),
            (eggPad, new[] { coopPad }, "Build an egg rack in the Market Hall", "Stock eggs on the egg rack", null),
            (cowPad, new[] { eggPad }, "Build a cow pasture", "Cows eat feed too - then collect their milk", null),
            (milkPad, new[] { cowPad }, "Build a milk cooler in the Market Hall", "Stock milk bottles in the cooler", null),
            (dairyPad, new[] { milkPad }, "Build a dairy processor", "Milk becomes butter or cheese - choose which in Upgrades", null),
            (butterPad, new[] { dairyPad }, "Build a butter case", "Stock butter in the butter case", null),
            (cheesePad, new[] { dairyPad }, "Build a cheese case", "Stock cheese in the cheese case", null),
        };

        MarketProgression starter = Object.FindObjectOfType<MarketProgression>();
        GuideView guide = Object.FindObjectOfType<GuideView>();
        SerializedObject eso = new SerializedObject(expansion);
        eso.FindProperty("starter").objectReferenceValue = starter;
        eso.FindProperty("guide").objectReferenceValue = guide;
        SerializedProperty list = eso.FindProperty("entries");
        list.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("pad").objectReferenceValue = entries[i].pad.Zone;
            SerializedProperty req = e.FindPropertyRelative("requires");
            req.arraySize = entries[i].req.Length;
            for (int k = 0; k < entries[i].req.Length; k++)
                req.GetArrayElementAtIndex(k).objectReferenceValue = entries[i].req[k].Zone;
            e.FindPropertyRelative("announceTip").stringValue = entries[i].announce;
            e.FindPropertyRelative("builtTip").stringValue = entries[i].built;
            e.FindPropertyRelative("builtTipTarget").objectReferenceValue = entries[i].target;
        }
        eso.ApplyModifiedPropertiesWithoutUndo();

        // Pads start hidden; the graph shows them.
        foreach (var e in entries) e.pad.Root.SetActive(false);

        // ---- wire existing systems ----
        var allPads = new List<ConstructionZone>();
        foreach (var e in entries) allPads.Add(e.pad.Zone);
        var displays = new List<DisplayShelf> { cornBin, flourShelf, breadCase, eggRack, milkCooler, butterCase, cheeseCase };
        var stations = new List<ProcessingStation> { mill, oven, feedMill, dairy };
        var pens = new List<AnimalPen> { coop, pasture };
        var newGardens = new List<GardenBed> { cornBed, wheatBed };
        var newItems = new List<ItemDefinition>();
        foreach (var kv in items) if (kv.Key != "tomato") newItems.Add(kv.Value);

        CustomerSpawner spawner = Object.FindObjectOfType<CustomerSpawner>();
        SerializedObject sso = new SerializedObject(spawner);
        SetObjects(sso.FindProperty("additionalShelves"), displays.ToArray());
        sso.FindProperty("customerCap").intValue = 8;
        sso.ApplyModifiedPropertiesWithoutUndo();

        SaveService save = Object.FindObjectOfType<SaveService>();
        SerializedObject vso = new SerializedObject(save);
        AppendObjects(vso.FindProperty("constructions"), allPads.ToArray());
        AppendObjects(vso.FindProperty("gardens"), newGardens.ToArray());
        AppendObjects(vso.FindProperty("shelves"), displays.ToArray());
        AppendObjects(vso.FindProperty("itemCatalog"), newItems.ToArray());
        SetObjects(vso.FindProperty("stations"), stations.ToArray());
        SetObjects(vso.FindProperty("pens"), pens.ToArray());
        vso.FindProperty("helper").objectReferenceValue = helper;
        vso.FindProperty("expansion").objectReferenceValue = expansion;
        vso.ApplyModifiedPropertiesWithoutUndo();

        SidePanel panel = FindInScene<SidePanel>();
        SerializedObject pso = new SerializedObject(panel);
        AppendObjects(pso.FindProperty("constructions"), allPads.ToArray());
        SetObjects(pso.FindProperty("stations"), stations.ToArray());
        pso.FindProperty("helper").objectReferenceValue = helper;
        pso.FindProperty("expansion").objectReferenceValue = expansion;
        pso.FindProperty("pageSize").vector2Value = new Vector2(640f, 900f);
        pso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        log.AppendLine("Built expansion: " + entries.Count + " pads, " + displays.Count + " displays, " + stations.Count +
                       " machines, " + pens.Count + " pens, helper. Scene saved=" + saved);
    }

    // ---------------------------------------------------------------------
    // Pads (reuse the project's marker look)
    // ---------------------------------------------------------------------

    private static Pad MakePad(Transform parent, string id, string display, int cost, Vector3 padPos, string rootName)
    {
        GameObject root = new GameObject(rootName);
        root.transform.SetParent(parent, false);
        root.transform.position = padPos;

        GameObject marker = Object.Instantiate(templateMarker, root.transform);
        marker.name = "Marker";
        marker.transform.localPosition = templateMarker.transform.localPosition;
        GameObject zoneGo = Object.Instantiate(templateZone, root.transform);
        zoneGo.name = "FundingZone";
        zoneGo.transform.localPosition = templateZone.transform.localPosition;

        GameObject built = new GameObject("Built");
        built.transform.SetParent(root.transform, false);
        built.transform.position = Vector3.zero;

        ConstructionZone zone = zoneGo.GetComponent<ConstructionZone>();
        SerializedObject so = new SerializedObject(zone);
        so.FindProperty("projectId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("cost").intValue = cost;
        so.FindProperty("buildDuration").floatValue = 1.5f;
        so.FindProperty("startLocked").boolValue = false;
        so.FindProperty("economy").objectReferenceValue = economy;
        so.FindProperty("marker").objectReferenceValue = marker;
        so.FindProperty("builtObject").objectReferenceValue = built;
        so.FindProperty("hideWhenBuilt").arraySize = 0;
        so.FindProperty("label").objectReferenceValue = marker.transform.Find("Label").GetComponent<TextMesh>();
        so.FindProperty("fillBar").objectReferenceValue = marker.transform.Find("FillPivot");
        so.ApplyModifiedPropertiesWithoutUndo();

        marker.transform.Find("Label").GetComponent<TextMesh>().text = display + "\n$0 / $" + cost;
        built.SetActive(false);
        return new Pad { Zone = zone, Root = root, Built = built };
    }

    private static void SetHideWhenBuilt(Pad pad, List<GameObject> objects)
    {
        SerializedObject so = new SerializedObject(pad.Zone);
        SetObjects(so.FindProperty("hideWhenBuilt"), objects.ToArray());
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------------
    // Market Hall
    // ---------------------------------------------------------------------

    private static void BuildHall(Pad pad)
    {
        Transform b = pad.Built.transform;
        GameObject shopFloor = FindDeep("Build_Shop", "Built/Wooden_Shop_Floor");
        Material floorMat = shopFloor != null ? shopFloor.GetComponent<Renderer>().sharedMaterial : mats["Wood"];

        GameObject f = P(PrimitiveType.Cube, "HallFloor", b, new Vector3(0f, 0.05f, 8.25f), new Vector3(10.2f, 0.1f, 8.3f), null, Vector3.zero, true);
        f.GetComponent<Renderer>().sharedMaterial = floorMat;

        // Outer walls: back (tall, with the sign), west, and the north part of the east side.
        P(PrimitiveType.Cube, "BackWall", b, new Vector3(0f, 0.75f, 12.4f), new Vector3(10.2f, 1.3f, 0.2f), "WoodHoney", Vector3.zero, true);
        P(PrimitiveType.Cube, "BackRail", b, new Vector3(0f, 1.44f, 12.4f), new Vector3(10.4f, 0.1f, 0.3f), "WoodDark");
        P(PrimitiveType.Cube, "WestWall", b, new Vector3(-5.1f, 0.5f, 8.25f), new Vector3(0.2f, 0.8f, 8.3f), "WoodHoney", Vector3.zero, true);
        P(PrimitiveType.Cube, "EastWallNorth", b, new Vector3(5.1f, 0.5f, 11.2f), new Vector3(0.2f, 0.8f, 2.4f), "WoodHoney", Vector3.zero, true);
        // The shop's back wall becomes a partition with a doorway (x 1.0 .. 3.4).
        P(PrimitiveType.Cube, "PartitionWest", b, new Vector3(-2.05f, 0.5f, 4.1f), new Vector3(6.1f, 0.8f, 0.2f), "WoodHoney", Vector3.zero, true);
        P(PrimitiveType.Cube, "PartitionEast", b, new Vector3(4.25f, 0.5f, 4.1f), new Vector3(1.7f, 0.8f, 0.2f), "WoodHoney", Vector3.zero, true);
        foreach (Vector3 post in new[] { new Vector3(-5.1f, 0f, 12.4f), new Vector3(5.1f, 0f, 12.4f), new Vector3(5.1f, 0f, 10f),
                                         new Vector3(-5.1f, 0f, 4.1f), new Vector3(5.1f, 0f, 4.1f), new Vector3(1f, 0f, 4.1f), new Vector3(3.4f, 0f, 4.1f) })
            P(PrimitiveType.Cube, "Post", b, post + new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 1.2f, 0.3f), "WoodDark");
        // Doorway arch.
        P(PrimitiveType.Cube, "DoorPostW", b, new Vector3(1f, 1.1f, 4.1f), new Vector3(0.22f, 2.2f, 0.22f), "WoodDark");
        P(PrimitiveType.Cube, "DoorPostE", b, new Vector3(3.4f, 1.1f, 4.1f), new Vector3(0.22f, 2.2f, 0.22f), "WoodDark");
        P(PrimitiveType.Cube, "DoorBeam", b, new Vector3(2.2f, 2.25f, 4.1f), new Vector3(2.8f, 0.25f, 0.3f), "WoodDark");
        TextMesh door = Text(b, "DoorSign", new Vector3(2.2f, 2.75f, 3.95f), "MARKET HALL", 64, 0.06f, new Color(0.3f, 0.18f, 0.08f));
        door.anchor = TextAnchor.MiddleCenter;

        // The shop sign moves to the new back wall.
        P(PrimitiveType.Cube, "SignFrame", b, new Vector3(0f, 2.15f, 12.5f), new Vector3(4.5f, 1.25f, 0.08f), "WoodDark");
        P(PrimitiveType.Cube, "SignBoard", b, new Vector3(0f, 2.15f, 12.42f), new Vector3(4.2f, 1f, 0.12f), "SignBoard");
        P(PrimitiveType.Cube, "SignLegW", b, new Vector3(-1.6f, 1.6f, 12.5f), new Vector3(0.15f, 0.5f, 0.1f), "WoodDark");
        P(PrimitiveType.Cube, "SignLegE", b, new Vector3(1.6f, 1.6f, 12.5f), new Vector3(0.15f, 0.5f, 0.1f), "WoodDark");
        GameObject oldText = FindDeep("Build_Shop", "Built/ShopShell/SignText");
        if (oldText != null)
        {
            GameObject t = Object.Instantiate(oldText, b);
            t.name = "SignText";
            t.transform.position = new Vector3(0f, 2.15f, 12.34f);
            t.transform.rotation = oldText.transform.rotation;
        }

        // Things the hall replaces or covers.
        var hide = new List<GameObject>();
        foreach (string n in new[] { "BackWall", "BackRail", "SignBoard", "SignFrame", "SignText" })
        {
            GameObject go = FindDeep("Build_Shop", "Built/ShopShell/" + n);
            if (go != null) hide.Add(go);
        }
        GameObject shell = FindDeep("Build_Shop", "Built/ShopShell");
        if (shell != null)
            foreach (Transform c in shell.transform)
                if (c.name == "SignLeg") hide.Add(c.gameObject);
        GameObject env = SceneRoot("Environment");
        if (env != null)
            foreach (Transform c in env.transform)
            {
                Vector3 p = c.position;
                bool inHall = p.x > -5.6f && p.x < 5.6f && p.z > 3.8f && p.z < 13f;
                if (inHall && (c.name == "Tree" || c.name == "Bush" || c.name == "Flower")) hide.Add(c.gameObject);
            }
        SetHideWhenBuilt(pad, hide);
        log.AppendLine("Hall hides " + hide.Count + " objects (old back wall, sign, decor inside the hall).");
    }

    // ---------------------------------------------------------------------
    // Fields
    // ---------------------------------------------------------------------

    private static GardenBed BuildField(Pad pad, string gardenId, CropDefinition crop, Vector3 center, CropLook look,
        string plantMat, string unripeMat, string matureMat, float plantHeight, float slotSpacing)
    {
        Transform b = pad.Built.transform;
        P(PrimitiveType.Cube, "Bed", b, center + new Vector3(0f, 0.3f, 0f), new Vector3(3f, 0.4f, 3f), "Dirt", Vector3.zero, true);
        // Low wooden edging.
        P(PrimitiveType.Cube, "EdgeS", b, center + new Vector3(0f, 0.45f, -1.55f), new Vector3(3.2f, 0.18f, 0.12f), "WoodDark");
        P(PrimitiveType.Cube, "EdgeN", b, center + new Vector3(0f, 0.45f, 1.55f), new Vector3(3.2f, 0.18f, 0.12f), "WoodDark");
        P(PrimitiveType.Cube, "EdgeW", b, center + new Vector3(-1.55f, 0.45f, 0f), new Vector3(0.12f, 0.18f, 3.2f), "WoodDark");
        P(PrimitiveType.Cube, "EdgeE", b, center + new Vector3(1.55f, 0.45f, 0f), new Vector3(0.12f, 0.18f, 3.2f), "WoodDark");

        GameObject viewGo = new GameObject("PlantView");
        viewGo.transform.SetParent(b, false);
        viewGo.transform.position = center + new Vector3(0f, 0.5f, 0f);
        CropPlotView view = viewGo.AddComponent<CropPlotView>();
        SerializedObject vso = new SerializedObject(view);
        vso.FindProperty("look").enumValueIndex = (int)look;
        vso.FindProperty("plantMaterial").objectReferenceValue = mats[plantMat];
        vso.FindProperty("unripeFruitMaterial").objectReferenceValue = mats[unripeMat];
        vso.FindProperty("matureMaterial").objectReferenceValue = mats[matureMat];
        vso.FindProperty("fullPlantHeight").floatValue = plantHeight;
        vso.FindProperty("slotSpacing").floatValue = slotSpacing;
        vso.ApplyModifiedPropertiesWithoutUndo();

        ProximityZone zone = Zone(b, "HarvestZone", center + new Vector3(0f, 1f, 0f), new Vector3(4.4f, 2f, 4.4f), ProximityMode.Dwell, 0f, 0.4f, 1);
        GardenBed bed = zone.gameObject.AddComponent<GardenBed>();
        SerializedObject so = new SerializedObject(bed);
        so.FindProperty("gardenId").stringValue = gardenId;
        so.FindProperty("crop").objectReferenceValue = crop;
        so.FindProperty("autoPlant").boolValue = true;
        so.FindProperty("view").objectReferenceValue = view;
        so.ApplyModifiedPropertiesWithoutUndo();

        Indicator(b, center + new Vector3(0f, 2.2f, 0.6f), crop.ProducedItem.DisplayName + " field");
        return bed;
    }

    // ---------------------------------------------------------------------
    // Displays
    // ---------------------------------------------------------------------

    private enum DisplayStyle { Crate, Shelving, Bakery, EggTray, Fridge, Chilled, Deli }

    private static DisplayShelf BuildDisplay(Pad pad, string shelfId, string display, ItemDefinition item, int capacity, Vector3 center,
        DisplayStyle style, int perRow, float spacing, float depth, float rise, Vector3 itemEuler,
        Transform[] approach, Transform[] leave, float demand, int maxPer)
    {
        Transform b = pad.Built.transform;
        Transform art = Child(b, "Display");
        art.position = center;
        float anchorY;
        float anchorZ = -0.3f;

        switch (style)
        {
            case DisplayStyle.Crate:
                P(PrimitiveType.Cube, "Crate", art, new Vector3(0f, 0.32f, 0f), new Vector3(1.9f, 0.64f, 1.0f), "WoodHoney", Vector3.zero, true);
                P(PrimitiveType.Cube, "Slats", art, new Vector3(0f, 0.32f, -0.505f), new Vector3(1.9f, 0.1f, 0.02f), "WoodDark");
                P(PrimitiveType.Cube, "BackBoard", art, new Vector3(0f, 0.85f, 0.48f), new Vector3(1.9f, 0.5f, 0.06f), "WoodHoney");
                anchorY = 0.72f; anchorZ = -0.32f;
                break;
            case DisplayStyle.Shelving:
                P(PrimitiveType.Cube, "Back", art, new Vector3(0f, 0.75f, 0.42f), new Vector3(1.9f, 1.5f, 0.08f), "WoodHoney", Vector3.zero, true);
                P(PrimitiveType.Cube, "SideW", art, new Vector3(-0.93f, 0.75f, 0.1f), new Vector3(0.06f, 1.5f, 0.7f), "WoodDark", Vector3.zero, true);
                P(PrimitiveType.Cube, "SideE", art, new Vector3(0.93f, 0.75f, 0.1f), new Vector3(0.06f, 1.5f, 0.7f), "WoodDark", Vector3.zero, true);
                for (int i = 0; i < 3; i++)
                    P(PrimitiveType.Cube, "Board" + i, art, new Vector3(0f, 0.15f + i * 0.4f, 0.1f), new Vector3(1.85f, 0.04f, 0.65f), "WoodDark", Vector3.zero, i == 0);
                anchorY = 0.32f; anchorZ = 0.1f;
                break;
            case DisplayStyle.Bakery:
                P(PrimitiveType.Cube, "Base", art, new Vector3(0f, 0.4f, 0f), new Vector3(1.9f, 0.8f, 1.0f), "WoodHoney", Vector3.zero, true);
                P(PrimitiveType.Cube, "Top", art, new Vector3(0f, 0.82f, 0f), new Vector3(1.95f, 0.04f, 1.05f), "Cream");
                foreach (float x in new[] { -0.92f, 0.92f })
                    foreach (float z in new[] { -0.47f, 0.47f })
                        P(PrimitiveType.Cube, "Post", art, new Vector3(x, 1.25f, z), new Vector3(0.06f, 0.85f, 0.06f), "WoodDark");
                P(PrimitiveType.Cube, "Canopy", art, new Vector3(0f, 1.7f, 0f), new Vector3(2.05f, 0.08f, 1.15f), "Roof");
                anchorY = 0.95f; anchorZ = -0.3f;
                break;
            case DisplayStyle.EggTray:
                P(PrimitiveType.Cube, "Table", art, new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 0.7f, 1.0f), "WoodHoney", Vector3.zero, true);
                P(PrimitiveType.Cube, "Straw", art, new Vector3(0f, 0.72f, 0f), new Vector3(1.8f, 0.05f, 0.9f), "Straw");
                anchorY = 0.85f; anchorZ = -0.15f;
                break;
            case DisplayStyle.Fridge:
                P(PrimitiveType.Cube, "Back", art, new Vector3(0f, 0.8f, 0.42f), new Vector3(1.9f, 1.6f, 0.1f), "Fridge", Vector3.zero, true);
                P(PrimitiveType.Cube, "SideW", art, new Vector3(-0.93f, 0.8f, 0.1f), new Vector3(0.08f, 1.6f, 0.7f), "Fridge", Vector3.zero, true);
                P(PrimitiveType.Cube, "SideE", art, new Vector3(0.93f, 0.8f, 0.1f), new Vector3(0.08f, 1.6f, 0.7f), "Fridge", Vector3.zero, true);
                P(PrimitiveType.Cube, "Top", art, new Vector3(0f, 1.62f, 0.1f), new Vector3(1.95f, 0.08f, 0.72f), "FridgeTrim");
                for (int i = 0; i < 2; i++)
                    P(PrimitiveType.Cube, "Shelf" + i, art, new Vector3(0f, 0.37f + i * 0.6f, 0.1f), new Vector3(1.8f, 0.04f, 0.65f), "FridgeTrim", Vector3.zero, i == 0);
                anchorY = 0.54f; anchorZ = 0.1f;
                break;
            case DisplayStyle.Chilled:
                P(PrimitiveType.Cube, "Case", art, new Vector3(0f, 0.37f, 0f), new Vector3(1.9f, 0.75f, 1.0f), "Fridge", Vector3.zero, true);
                P(PrimitiveType.Cube, "Trim", art, new Vector3(0f, 0.6f, -0.505f), new Vector3(1.9f, 0.12f, 0.02f), "FridgeTrim");
                P(PrimitiveType.Cube, "GlassBack", art, new Vector3(0f, 1.0f, 0.46f), new Vector3(1.9f, 0.5f, 0.05f), "FridgeTrim");
                anchorY = 0.82f; anchorZ = -0.3f;
                break;
            default: // Deli
                P(PrimitiveType.Cube, "Base", art, new Vector3(0f, 0.38f, 0f), new Vector3(1.9f, 0.76f, 1.0f), "WoodDark", Vector3.zero, true);
                P(PrimitiveType.Cube, "Top", art, new Vector3(0f, 0.78f, 0f), new Vector3(1.95f, 0.04f, 1.05f), "Fridge");
                P(PrimitiveType.Cube, "GlassBack", art, new Vector3(0f, 1.05f, 0.46f), new Vector3(1.9f, 0.5f, 0.05f), "FridgeTrim");
                anchorY = 0.88f; anchorZ = -0.3f;
                break;
        }

        // Name board, readable from the fixed camera.
        TextMesh name = Text(art, "NameTag", art.TransformPoint(new Vector3(0f, style == DisplayStyle.Fridge || style == DisplayStyle.Shelving ? 1.95f : 1.55f, 0.55f)),
            display.ToUpperInvariant(), 60, 0.055f, new Color(0.3f, 0.18f, 0.08f));
        name.fontStyle = FontStyle.Bold;
        name.gameObject.AddComponent<Billboard>();

        Transform anchor = Child(art, "DisplayAnchor");
        anchor.localPosition = new Vector3(0f, anchorY, anchorZ);

        Transform spot = Child(b, "CustomerSpot");
        spot.position = new Vector3(center.x, 0.1f, center.z - 1.3f);
        spot.rotation = Quaternion.identity; // face +Z, towards the display

        ProximityZone zone = Zone(b, "StockZone", center + new Vector3(0f, 1f, -1.0f), new Vector3(2.2f, 2f, 2.0f), ProximityMode.Continuous, 0.15f, 0.15f, 1);
        DisplayShelf shelf = zone.gameObject.AddComponent<DisplayShelf>();
        SerializedObject so = new SerializedObject(shelf);
        so.FindProperty("shelfId").stringValue = shelfId;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("shelfCapacity").intValue = capacity;
        so.FindProperty("acceptedItem").objectReferenceValue = item;
        so.FindProperty("displayPoint").objectReferenceValue = anchor;
        so.FindProperty("itemsPerRow").intValue = perRow;
        so.FindProperty("horizontalSpacing").floatValue = spacing;
        so.FindProperty("depthSpacing").floatValue = depth;
        so.FindProperty("rowHeight").floatValue = rise;
        so.FindProperty("itemEuler").vector3Value = itemEuler;
        so.FindProperty("customerSpot").objectReferenceValue = spot;
        SetObjects(so.FindProperty("approachPath"), approach);
        SetObjects(so.FindProperty("leavePath"), leave);
        so.FindProperty("demandWeight").floatValue = demand;
        so.FindProperty("maxPerCustomer").intValue = maxPer;
        so.ApplyModifiedPropertiesWithoutUndo();
        return shelf;
    }

    // ---------------------------------------------------------------------
    // Machines
    // ---------------------------------------------------------------------

    private enum MachineKind { GrainMill, FeedMill, Oven, Dairy }

    private static ProcessingStation BuildMachine(Pad pad, string id, string display, MachineKind kind, Vector3 c,
        RecipeDefinition[] recipes, int inCap, int outCap, string inLabel, string outLabel)
    {
        Transform b = pad.Built.transform;
        Transform body = Child(b, "Machine");
        body.position = c + new Vector3(0f, 0f, 0.3f);
        var spinners = new List<Transform>();
        Transform bobber = null;
        Renderer glow = null;
        Vector3 spinAxis = Vector3.up;
        float spinSpeed = 180f;

        switch (kind)
        {
            case MachineKind.GrainMill:
                P(PrimitiveType.Cylinder, "Base", body, new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.45f, 1.5f), "Stone", Vector3.zero, true);
                spinners.Add(P(PrimitiveType.Cylinder, "Millstone", body, new Vector3(0f, 1.0f, 0f), new Vector3(1.3f, 0.12f, 1.3f), "Stone").transform);
                P(PrimitiveType.Cube, "Notch", spinners[0], new Vector3(0.35f, 1.1f, 0f), new Vector3(0.2f, 1f, 0.1f), "WoodDark");
                P(PrimitiveType.Cube, "Hopper", body, new Vector3(0f, 1.55f, 0f), new Vector3(0.5f, 0.5f, 0.5f), "WoodHoney", new Vector3(0f, 45f, 0f));
                P(PrimitiveType.Cube, "Post", body, new Vector3(0.85f, 1f, 0.3f), new Vector3(0.15f, 2f, 0.15f), "WoodDark");
                spinSpeed = 120f;
                break;
            case MachineKind.FeedMill:
                P(PrimitiveType.Cube, "Body", body, new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 1.2f), "MillGreen", Vector3.zero, true);
                Transform drum = P(PrimitiveType.Cylinder, "Drum", body, new Vector3(0f, 1.45f, 0f), new Vector3(0.6f, 0.6f, 0.6f), "Metal", new Vector3(0f, 0f, 90f)).transform;
                spinners.Add(drum);
                P(PrimitiveType.Cube, "Paddle", drum, new Vector3(0f, 0f, 0.55f), new Vector3(1.05f, 1.6f, 0.08f), "Metal");
                P(PrimitiveType.Cube, "Chute", body, new Vector3(0.55f, 0.35f, -0.65f), new Vector3(0.45f, 0.3f, 0.3f), "Metal", new Vector3(30f, 0f, 0f));
                spinAxis = Vector3.up;
                spinSpeed = 240f;
                break;
            case MachineKind.Oven:
                P(PrimitiveType.Cube, "Base", body, new Vector3(0f, 0.35f, 0f), new Vector3(1.8f, 0.7f, 1.4f), "Brick", Vector3.zero, true);
                P(PrimitiveType.Sphere, "Dome", body, new Vector3(0f, 0.75f, 0.05f), new Vector3(1.6f, 1.3f, 1.3f), "Brick", Vector3.zero, true);
                glow = P(PrimitiveType.Cube, "Mouth", body, new Vector3(0f, 0.95f, -0.62f), new Vector3(0.7f, 0.45f, 0.1f), "OvenGlow").GetComponent<Renderer>();
                P(PrimitiveType.Cylinder, "Chimney", body, new Vector3(0.45f, 1.6f, 0.35f), new Vector3(0.25f, 0.45f, 0.25f), "Brick");
                // Free water utility, shown explicitly (spec §5.2).
                P(PrimitiveType.Cylinder, "WaterBarrel", body, new Vector3(1.3f, 0.4f, 0.1f), new Vector3(0.5f, 0.4f, 0.5f), "WoodHoney", Vector3.zero, true);
                P(PrimitiveType.Cylinder, "Water", body, new Vector3(1.3f, 0.81f, 0.1f), new Vector3(0.44f, 0.02f, 0.44f), "Water");
                Text(body, "WaterTag", body.TransformPoint(new Vector3(1.3f, 1.25f, 0.1f)), "Water: free", 44, 0.045f, new Color(0.15f, 0.35f, 0.7f)).gameObject.AddComponent<Billboard>();
                break;
            default: // Dairy
                P(PrimitiveType.Cylinder, "Tank", body, new Vector3(0f, 0.75f, 0f), new Vector3(1.1f, 0.75f, 1.1f), "Fridge", Vector3.zero, true);
                P(PrimitiveType.Cylinder, "Band", body, new Vector3(0f, 0.75f, 0f), new Vector3(1.12f, 0.08f, 1.12f), "FridgeTrim");
                Transform paddle = P(PrimitiveType.Cylinder, "Shaft", body, new Vector3(0f, 1.75f, 0f), new Vector3(0.12f, 0.3f, 0.12f), "Metal").transform;
                spinners.Add(paddle);
                P(PrimitiveType.Cube, "Blade", paddle, new Vector3(0f, 0.6f, 0f), new Vector3(5f, 0.3f, 0.6f), "Metal");
                bobber = paddle;
                P(PrimitiveType.Cylinder, "Pipe", body, new Vector3(0.7f, 0.4f, -0.2f), new Vector3(0.12f, 0.4f, 0.12f), "Metal");
                spinSpeed = 200f;
                break;
        }

        // Input bin (left) and output tray (right), in front, facing the camera.
        P(PrimitiveType.Cube, "InBin", b, c + new Vector3(-0.8f, 0.25f, -0.75f), new Vector3(0.95f, 0.5f, 0.7f), "WoodHoney");
        P(PrimitiveType.Cube, "OutTray", b, c + new Vector3(0.8f, 0.2f, -0.75f), new Vector3(0.95f, 0.4f, 0.7f), "WoodDark");
        Transform inPoint = Child(b, "InputPoint"); inPoint.position = c + new Vector3(-0.8f, 0.62f, -0.9f);
        Transform outPoint = Child(b, "OutputPoint"); outPoint.position = c + new Vector3(0.8f, 0.52f, -0.9f);
        Text(b, "InLabel", c + new Vector3(-0.8f, 0.85f, -1.0f), inLabel, 40, 0.045f, new Color(0.3f, 0.18f, 0.08f)).gameObject.AddComponent<Billboard>();
        Text(b, "OutLabel", c + new Vector3(0.8f, 0.85f, -1.0f), outLabel, 40, 0.045f, new Color(0.3f, 0.18f, 0.08f)).gameObject.AddComponent<Billboard>();

        ProximityZone inZone = Zone(b, "InputZone", c + new Vector3(-0.85f, 1f, -1.4f), new Vector3(1.6f, 2f, 1.8f), ProximityMode.Continuous, 0.15f, 0.15f, 1);
        ProximityZone outZone = Zone(b, "OutputZone", c + new Vector3(0.85f, 1f, -1.4f), new Vector3(1.6f, 2f, 1.8f), ProximityMode.Continuous, 0.15f, 0.15f, 1);
        StationIndicator ind = Indicator(b, c + new Vector3(0f, 2.9f, 0.3f), "");

        GameObject stationGo = new GameObject("Station");
        stationGo.transform.SetParent(b, false);
        stationGo.transform.position = c;
        ProcessingStation st = stationGo.AddComponent<ProcessingStation>();
        SerializedObject so = new SerializedObject(st);
        so.FindProperty("stationId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        SetObjects(so.FindProperty("recipes"), recipes);
        so.FindProperty("selectedRecipe").intValue = 0;
        so.FindProperty("inputCapacity").intValue = inCap;
        so.FindProperty("outputCapacity").intValue = outCap;
        so.FindProperty("inputZone").objectReferenceValue = inZone;
        so.FindProperty("outputZone").objectReferenceValue = outZone;
        so.FindProperty("inputPoint").objectReferenceValue = inPoint;
        so.FindProperty("outputPoint").objectReferenceValue = outPoint;
        so.FindProperty("viewColumns").intValue = 3;
        so.FindProperty("viewSpacing").floatValue = 0.3f;
        so.FindProperty("viewLayerHeight").floatValue = 0.3f;
        so.FindProperty("indicator").objectReferenceValue = ind;
        SetObjects(so.FindProperty("spinners"), spinners.ToArray());
        so.FindProperty("spinAxis").vector3Value = spinAxis;
        so.FindProperty("spinSpeed").floatValue = spinSpeed;
        so.FindProperty("bobber").objectReferenceValue = bobber;
        so.FindProperty("glowRenderer").objectReferenceValue = glow;
        so.ApplyModifiedPropertiesWithoutUndo();
        return st;
    }

    // ---------------------------------------------------------------------
    // Animal pens
    // ---------------------------------------------------------------------

    private static AnimalPen BuildPen(Pad pad, string id, string display, AnimalDefinition species, int count, Vector3 c, Vector2 size, bool pasture)
    {
        Transform b = pad.Built.transform;
        float hx = size.x / 2f, hz = size.y / 2f;

        P(PrimitiveType.Cube, "Ground", b, c + new Vector3(0f, 0.02f, 0f), new Vector3(size.x, 0.04f, size.y), pasture ? "Pasture" : "CoopGround");

        // Fence: posts, two rails per side, one invisible collider per side.
        Fence(b, c + new Vector3(0f, 0f, -hz), size.x, true);
        Fence(b, c + new Vector3(0f, 0f, hz), size.x, true);
        Fence(b, c + new Vector3(-hx, 0f, 0f), size.y, false);
        Fence(b, c + new Vector3(hx, 0f, 0f), size.y, false);

        if (!pasture)
        {
            Transform house = Child(b, "CoopHouse");
            house.position = c + new Vector3(hx - 1.1f, 0f, hz - 0.9f);
            P(PrimitiveType.Cube, "House", house, new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 1.2f), "WoodHoney", Vector3.zero, true);
            P(PrimitiveType.Cube, "RoofW", house, new Vector3(-0.42f, 1.42f, 0f), new Vector3(1.0f, 0.1f, 1.4f), "Roof", new Vector3(0f, 0f, 35f));
            P(PrimitiveType.Cube, "RoofE", house, new Vector3(0.42f, 1.42f, 0f), new Vector3(1.0f, 0.1f, 1.4f), "Roof", new Vector3(0f, 0f, -35f));
            P(PrimitiveType.Cube, "Door", house, new Vector3(0f, 0.35f, -0.61f), new Vector3(0.4f, 0.55f, 0.02f), "Dark");
            P(PrimitiveType.Cube, "NestStraw", house, new Vector3(-1.2f, 0.15f, 0f), new Vector3(0.7f, 0.3f, 0.7f), "Straw");
        }
        else
        {
            Transform shelter = Child(b, "Shelter");
            shelter.position = c + new Vector3(hx - 1.4f, 0f, hz - 1.0f);
            foreach (Vector3 post in new[] { new Vector3(-1f, 0f, -0.6f), new Vector3(1f, 0f, -0.6f), new Vector3(-1f, 0f, 0.6f), new Vector3(1f, 0f, 0.6f) })
                P(PrimitiveType.Cube, "Post", shelter, post + new Vector3(0f, 0.9f, 0f), new Vector3(0.15f, 1.8f, 0.15f), "WoodDark");
            P(PrimitiveType.Cube, "Roof", shelter, new Vector3(0f, 1.85f, 0f), new Vector3(2.4f, 0.12f, 1.6f), "Roof", new Vector3(8f, 0f, 0f));
            P(PrimitiveType.Cube, "Hay", shelter, new Vector3(0.3f, 0.25f, 0.2f), new Vector3(0.9f, 0.5f, 0.6f), "Straw");
        }

        // Trough (feed in) and output tray, both just inside the south fence.
        Vector3 troughPos = c + new Vector3(-size.x * 0.25f, 0f, -hz + 0.45f);
        Vector3 outPos = c + new Vector3(size.x * 0.25f, 0f, -hz + 0.45f);
        P(PrimitiveType.Cube, "Trough", b, troughPos + new Vector3(0f, 0.2f, 0f), new Vector3(1.4f, 0.35f, 0.5f), "WoodDark");
        P(PrimitiveType.Cube, pasture ? "MilkStand" : "EggTray", b, outPos + new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 0.35f, 0.6f), pasture ? "WoodHoney" : "Straw");
        Transform troughPoint = Child(b, "TroughPoint"); troughPoint.position = troughPos + new Vector3(0f, 0.52f, 0f);
        Transform outPoint = Child(b, "OutputPoint"); outPoint.position = outPos + new Vector3(0f, 0.52f, -0.12f);
        Transform eatSpot = Child(b, "EatSpot"); eatSpot.position = troughPos + new Vector3(0f, 0f, 0.6f);
        Text(b, "FeedLabel", troughPos + new Vector3(0f, 1.0f, -0.55f), "Feed here", 40, 0.045f, new Color(0.3f, 0.18f, 0.08f)).gameObject.AddComponent<Billboard>();
        Text(b, "CollectLabel", outPos + new Vector3(0f, 1.0f, -0.55f), pasture ? "Collect milk" : "Collect eggs", 40, 0.045f, new Color(0.3f, 0.18f, 0.08f)).gameObject.AddComponent<Billboard>();

        ProximityZone feedZone = Zone(b, "FeedZone", troughPos + new Vector3(0f, 1f, -1.1f), new Vector3(1.8f, 2f, 1.8f), ProximityMode.Continuous, 0.15f, 0.15f, 1);
        ProximityZone collectZone = Zone(b, "CollectZone", outPos + new Vector3(0f, 1f, -1.1f), new Vector3(1.8f, 2f, 1.8f), ProximityMode.Continuous, 0.15f, 0.15f, 1);
        StationIndicator ind = Indicator(b, c + new Vector3(0f, pasture ? 3.2f : 2.6f, -hz + 0.4f), "");

        GameObject penGo = new GameObject("Pen");
        penGo.transform.SetParent(b, false);
        penGo.transform.position = c;
        AnimalPen pen = penGo.AddComponent<AnimalPen>();
        SerializedObject so = new SerializedObject(pen);
        so.FindProperty("penId").stringValue = id;
        so.FindProperty("displayName").stringValue = display;
        so.FindProperty("species").objectReferenceValue = species;
        so.FindProperty("animalCount").intValue = count;
        so.FindProperty("troughCapacity").intValue = 6;
        so.FindProperty("outputCapacity").intValue = 6;
        so.FindProperty("feedZone").objectReferenceValue = feedZone;
        so.FindProperty("collectZone").objectReferenceValue = collectZone;
        so.FindProperty("bounds").vector2Value = size - new Vector2(0.6f, 0.6f);
        so.FindProperty("troughPoint").objectReferenceValue = troughPoint;
        so.FindProperty("eatSpot").objectReferenceValue = eatSpot;
        so.FindProperty("outputPoint").objectReferenceValue = outPoint;
        so.FindProperty("outputColumns").intValue = 3;
        so.FindProperty("outputSpacing").floatValue = pasture ? 0.3f : 0.22f;
        so.FindProperty("troughSpacing").floatValue = 0.42f;
        so.FindProperty("indicator").objectReferenceValue = ind;
        so.ApplyModifiedPropertiesWithoutUndo();
        return pen;
    }

    private static void Fence(Transform parent, Vector3 center, float length, bool alongX)
    {
        Transform f = Child(parent, "Fence");
        f.position = center;
        int posts = Mathf.Max(2, Mathf.RoundToInt(length) + 1);
        for (int i = 0; i < posts; i++)
        {
            float t = -length / 2f + length * i / (posts - 1);
            Vector3 p = alongX ? new Vector3(t, 0.45f, 0f) : new Vector3(0f, 0.45f, t);
            P(PrimitiveType.Cube, "Post", f, p, new Vector3(0.12f, 0.9f, 0.12f), "Fence");
        }
        Vector3 railScale = alongX ? new Vector3(length, 0.08f, 0.06f) : new Vector3(0.06f, 0.08f, length);
        P(PrimitiveType.Cube, "RailLow", f, new Vector3(0f, 0.35f, 0f), railScale, "Fence");
        P(PrimitiveType.Cube, "RailHigh", f, new Vector3(0f, 0.72f, 0f), railScale, "Fence");
        BoxCollider col = f.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.6f, 0f);
        col.size = alongX ? new Vector3(length, 1.2f, 0.2f) : new Vector3(0.2f, 1.2f, length);
    }

    // ---------------------------------------------------------------------
    // Helper
    // ---------------------------------------------------------------------

    private static HelperWorker BuildHelper(Pad pad, Transform lanes, GardenBed tomato1, GardenBed tomato2, DisplayShelf tomatoShelf,
        GardenBed cornBed, DisplayShelf cornBin)
    {
        Transform b = pad.Built.transform;
        Transform hut = Child(b, "Hut");
        hut.position = new Vector3(6.6f, 0f, -8.6f);
        P(PrimitiveType.Cube, "Walls", hut, new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 1.4f, 1.4f), "WoodHoney", Vector3.zero, true);
        P(PrimitiveType.Cube, "RoofW", hut, new Vector3(-0.48f, 1.65f, 0f), new Vector3(1.15f, 0.1f, 1.6f), "Roof", new Vector3(0f, 0f, 35f));
        P(PrimitiveType.Cube, "RoofE", hut, new Vector3(0.48f, 1.65f, 0f), new Vector3(1.15f, 0.1f, 1.6f), "Roof", new Vector3(0f, 0f, -35f));
        P(PrimitiveType.Cube, "Door", hut, new Vector3(0f, 0.45f, -0.71f), new Vector3(0.5f, 0.8f, 0.02f), "Dark");
        P(PrimitiveType.Cube, "Bench", hut, new Vector3(1.3f, 0.25f, -0.4f), new Vector3(0.5f, 0.1f, 1.0f), "WoodDark");

        // Lane graph (all links checked to cross no bed, wall or machine).
        Vector3[] nodePos =
        {
            new Vector3(6.5f, 0f, -7.4f),   // 0 home
            new Vector3(7.0f, 0f, -1.3f),   // 1 lane west of the tomato beds
            new Vector3(7.9f, 0f, 1.0f),    // 2 tomato bed 1
            new Vector3(7.9f, 0f, -3.6f),   // 3 tomato bed 2
            new Vector3(1.6f, 0f, -3.2f),   // 4 tomato shelf (front)
            new Vector3(12.8f, 0f, -1.0f),  // 5 corn field (south-west corner)
            new Vector3(12.4f, 0f, 3.9f),   // 6 lane north of the beds
            new Vector3(6.0f, 0f, 5.0f),    // 7 Market Hall east entrance
            new Vector3(-3.6f, 0f, 5.7f),   // 8 corn bin (front)
        };
        Transform[] nodes = new Transform[nodePos.Length];
        for (int i = 0; i < nodePos.Length; i++)
            nodes[i] = Point(lanes, "Node" + i, nodePos[i]);
        Vector2Int[] links =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 2), new Vector2Int(1, 3), new Vector2Int(1, 4), new Vector2Int(2, 4),
            new Vector2Int(3, 4), new Vector2Int(1, 5), new Vector2Int(5, 6), new Vector2Int(6, 7), new Vector2Int(7, 8),
            new Vector2Int(2, 7)
        };

        GameObject go = new GameObject("Helper_Pip");
        go.transform.SetParent(b, false);
        go.transform.position = nodePos[0];
        HelperWorker w = go.AddComponent<HelperWorker>();
        SerializedObject so = new SerializedObject(w);
        so.FindProperty("workerName").stringValue = "Pip";
        so.FindProperty("favoriteJobId").stringValue = "tomatoes";
        so.FindProperty("assignedJob").intValue = -1;
        SerializedProperty jobs = so.FindProperty("jobs");
        jobs.arraySize = 2;
        SetJob(jobs.GetArrayElementAtIndex(0), "tomatoes", "Tomatoes", new Object[] { tomato1, tomato2 }, new[] { 2, 3 }, tomatoShelf, 4);
        SetJob(jobs.GetArrayElementAtIndex(1), "corn", "Corn", new Object[] { cornBed }, new[] { 5 }, cornBin, 8);
        SetObjects(so.FindProperty("nodes"), nodes);
        SerializedProperty lp = so.FindProperty("links");
        lp.arraySize = links.Length;
        for (int i = 0; i < links.Length; i++) lp.GetArrayElementAtIndex(i).vector2IntValue = links[i];
        so.FindProperty("homeNode").intValue = 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        return w;
    }

    private static void SetJob(SerializedProperty job, string id, string display, Object[] fields, int[] fieldNodes, DisplayShelf shelf, int shelfNode)
    {
        job.FindPropertyRelative("jobId").stringValue = id;
        job.FindPropertyRelative("displayName").stringValue = display;
        SetObjects(job.FindPropertyRelative("fields"), fields);
        SerializedProperty fn = job.FindPropertyRelative("fieldNodes");
        fn.arraySize = fieldNodes.Length;
        for (int i = 0; i < fieldNodes.Length; i++) fn.GetArrayElementAtIndex(i).intValue = fieldNodes[i];
        job.FindPropertyRelative("shelf").objectReferenceValue = shelf;
        job.FindPropertyRelative("shelfNode").intValue = shelfNode;
    }

    // =====================================================================
    // Small helpers
    // =====================================================================

    private static GameObject P(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat,
        Vector3 euler = default, bool collider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mats[mat];
        go.isStatic = false;
        return go;
    }

    private static Transform Child(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static Transform Point(Transform parent, string name, Vector3 world)
    {
        Transform t = Child(parent, name);
        t.position = world;
        return t;
    }

    private static ProximityZone Zone(Transform parent, string name, Vector3 world, Vector3 size, ProximityMode mode, float delay, float interval, int maxTicks)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        ProximityZone zone = go.AddComponent<ProximityZone>();
        SerializedObject so = new SerializedObject(zone);
        so.FindProperty("mode").enumValueIndex = (int)mode;
        so.FindProperty("activationDelay").floatValue = delay;
        so.FindProperty("tickInterval").floatValue = interval;
        so.FindProperty("maxTicksPerFrame").intValue = maxTicks;
        so.ApplyModifiedPropertiesWithoutUndo();
        return zone;
    }

    private static TextMesh Text(Transform parent, string name, Vector3 world, string text, int size, float charSize, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        tm.text = text;
        tm.fontSize = size;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.richText = true;
        return tm;
    }

    private static StationIndicator Indicator(Transform parent, Vector3 world, string initial)
    {
        GameObject go = new GameObject("Indicator");
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        TextMesh label = Text(go.transform, "Label", world, initial, 56, 0.05f, new Color(0.3f, 0.2f, 0.1f));
        label.anchor = TextAnchor.LowerCenter;
        label.fontStyle = FontStyle.Bold;

        Transform bar = Child(go.transform, "Bar");
        bar.localPosition = new Vector3(0f, -0.15f, 0f);
        P(PrimitiveType.Cube, "Back", bar, Vector3.zero, new Vector3(1.2f, 0.13f, 0.02f), "BarBg");
        Transform pivot = Child(bar, "FillPivot");
        pivot.localPosition = new Vector3(-0.6f, 0f, -0.012f);
        P(PrimitiveType.Cube, "Fill", pivot, new Vector3(0.6f, 0f, 0f), new Vector3(1.2f, 0.1f, 0.02f), "BarFill");
        bar.gameObject.SetActive(false);

        StationIndicator ind = go.AddComponent<StationIndicator>();
        SerializedObject so = new SerializedObject(ind);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("fill").objectReferenceValue = pivot;
        so.FindProperty("barRoot").objectReferenceValue = bar.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ind;
    }

    private static void SetObjects(SerializedProperty list, Object[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    /// <summary>Adds values not already in the list (keeps the existing entries and order).</summary>
    private static void AppendObjects(SerializedProperty list, Object[] values)
    {
        var existing = new List<Object>();
        for (int i = 0; i < list.arraySize; i++)
        {
            Object o = list.GetArrayElementAtIndex(i).objectReferenceValue;
            if (o != null) existing.Add(o);
        }
        // Drop stale entries left by an earlier build (destroyed objects).
        foreach (Object v in values) if (!existing.Contains(v)) existing.Add(v);
        SetObjects(list, existing.ToArray());
    }

    private static GameObject SceneRoot(string name)
    {
        foreach (GameObject go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    private static GameObject FindDeep(string rootName, string path)
    {
        GameObject root = SceneRoot(rootName);
        if (root == null) return null;
        Transform t = root.transform.Find(path);
        return t != null ? t.gameObject : null;
    }

    private static T FindInScene<T>() where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c.gameObject.scene.IsValid()) return c;
        return null;
    }

    private static GardenBed FindGarden(string id)
    {
        foreach (GardenBed g in Resources.FindObjectsOfTypeAll<GardenBed>())
            if (g.gameObject.scene.IsValid() && g.GardenId == id) return g;
        log.AppendLine("WARN garden not found: " + id);
        return null;
    }

    private static DisplayShelf FindShelf(string id)
    {
        foreach (DisplayShelf s in Resources.FindObjectsOfTypeAll<DisplayShelf>())
            if (s.gameObject.scene.IsValid() && s.ShelfId == id) return s;
        log.AppendLine("WARN shelf not found: " + id);
        return null;
    }

    private static void MoveTree(Vector3 from, Vector3 to)
    {
        GameObject env = SceneRoot("Environment");
        if (env == null) return;
        foreach (Transform c in env.transform)
        {
            if (c.name != "Tree") continue;
            Vector3 p = c.position;
            if (new Vector2(p.x - from.x, p.z - from.z).sqrMagnitude < 0.05f)
            {
                c.position = to;
                log.AppendLine("Moved tree " + from + " -> " + to);
                return;
            }
        }
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
