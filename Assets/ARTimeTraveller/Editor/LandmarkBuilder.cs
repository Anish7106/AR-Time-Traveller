using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the three landmark prefabs out of detailed stone shapes.
/// Menu: AR Time Traveller > Rebuild Landmarks.
///
/// This file sets up the stone materials and has the helpers all three landmarks share.
/// Each landmark has its own file: TempleBuilder, ObeliskBuilder and RomanArchBuilder.
/// Shapes are made with MeshKit, and LandmarkPrefab puts them into the prefab and saves it.
///
/// All sizes are in the prefab's own units: the prefab is scaled to 0.4, so 1 unit = 40 cm. +Z is the front.
/// Textures are free CC0 textures from Poly Haven (see Textures/PolyHaven/CREDITS.txt).
/// </summary>
public static class LandmarkBuilder
{
    public const string Folder = "Assets/ARTimeTraveller/";

    // The materials used by the landmarks (set up by SetUpMaterials).
    public static Material templeStone, templeRelief, turquoise, doorShadow;
    public static Material obeliskStone, obeliskGlyphs, tabletGlyphs;
    public static Material romanStone, columnStone, crackedStone;

    /// <summary>How many times each material's texture repeats per unit, so stones look the right size.</summary>
    private static Dictionary<Material, float> textureRepeats = new Dictionary<Material, float>();

    [MenuItem("AR Time Traveller/Rebuild Landmarks")]
    public static void RebuildAll()
    {
        SetUpMaterials();
        if (!AssetDatabase.IsValidFolder(Folder + "Models")) AssetDatabase.CreateFolder("Assets/ARTimeTraveller", "Models");
        TempleBuilder.Build();
        ObeliskBuilder.Build();
        RomanArchBuilder.Build();
        AssetDatabase.SaveAssets();
        Debug.Log("Landmarks rebuilt.");
    }

    /// <summary>Same as the menu item; used when running the builder from the command line.</summary>
    public static string Run()
    {
        RebuildAll();
        return "Landmarks rebuilt";
    }

    // ---------- Helpers shared by all three landmarks ----------

    /// <summary>An empty shape whose texture will be the right size for this material.</summary>
    public static MeshKit NewShape(Material material)
    {
        float repeats = 1f;
        if (textureRepeats.ContainsKey(material)) repeats = textureRepeats[material];
        return new MeshKit(repeats);
    }

    /// <summary>A rough, uneven broken block lying on the ground. The seed makes each block a different random shape.</summary>
    public static MeshKit RubbleBlock(Vector3 groundPoint, float size, int seed)
    {
        System.Random random = new System.Random(seed);
        MeshKit kit = NewShape(crackedStone);
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float jitterX = ((float)random.NextDouble() - 0.5f) * size * 0.3f;
            float jitterY = ((float)random.NextDouble() - 0.5f) * size * 0.3f;
            float jitterZ = ((float)random.NextDouble() - 0.5f) * size * 0.3f;

            float x = -0.5f * size;
            if (MeshKit.IsRight(i)) x = 0.5f * size;
            float y = 0f;
            if (MeshKit.IsTop(i)) y = size * 0.55f + jitterY;
            float z = -0.4f * size;
            if (MeshKit.IsFront(i)) z = 0.4f * size;

            corners[i] = groundPoint + new Vector3(x + jitterX, y, z + jitterZ);
        }
        kit.Hexahedron(corners, size * 0.08f);
        return kit;
    }

    // ---------- Materials ----------

    private static void SetUpMaterials()
    {
        AssetDatabase.Refresh(); // pick up newly added textures
        templeStone = StoneMaterial("Temple Weathered Sandstone", "PolyHaven/sandstone_blocks_08/sandstone_blocks_08", 0.55f);
        obeliskStone = StoneMaterial("Obelisk Pale Sandstone", "PolyHaven/sandstone_blocks_04/sandstone_blocks_04", 0.9f);
        romanStone = StoneMaterial("Roman Limestone", "PolyHaven/marble_01/marble_01", 0.5f);
        columnStone = StoneMaterial("Roman Column Stone", "PolyHaven/beige_wall_001/beige_wall_001", 1.2f);
        columnStone.SetColor("_BaseColor", new Color(1f, 0.92f, 0.80f)); // warm it to match the limestone
        templeRelief = PanelMaterial("Temple Relief", "Hieroglyphs/TempleRelief.png");
        obeliskGlyphs = PanelMaterial("Obelisk Hieroglyphs", "Hieroglyphs/ObeliskColumn.png");
        tabletGlyphs = PanelMaterial("Tablet Hieroglyphs", "Hieroglyphs/TabletGlyphs.png");
        turquoise = LoadMaterial("Temple Turquoise");
        doorShadow = LoadMaterial("Temple Door Shadow");
        crackedStone = LoadMaterial("Cracked Repair Stone");
        textureRepeats[crackedStone] = 1f;
        crackedStone.SetFloat("_Smoothness", 0.3f); // broken stone is dull, not polished
        EditorUtility.SetDirty(crackedStone);
    }

    /// <summary>A stone material with a Poly Haven colour map, normal map (bumps) and ambient occlusion map (shading in the cracks).</summary>
    private static Material StoneMaterial(string materialName, string texturePrefix, float repeatsPerUnit)
    {
        Material material = GetOrCreateMaterial(materialName);
        Texture2D colour = LoadTexture(texturePrefix + "_diff_1k.jpg", false, false);
        Texture2D normalMap = LoadTexture(texturePrefix + "_nor_gl_1k.jpg", true, false);
        Texture2D occlusion = LoadTexture(texturePrefix + "_ao_1k.jpg", false, false);
        SetMaps(material, colour, normalMap, occlusion);
        textureRepeats[material] = repeatsPerUnit;
        return material;
    }

    /// <summary>A carved-panel material: a hieroglyph picture with the sandstone's bumps.</summary>
    private static Material PanelMaterial(string materialName, string picture)
    {
        Material material = GetOrCreateMaterial(materialName);
        Texture2D colour = LoadTexture(picture, false, true);
        Texture2D normalMap = LoadTexture("PolyHaven/sandstone_blocks_04/sandstone_blocks_04_nor_gl_1k.jpg", true, false);
        SetMaps(material, colour, normalMap, null);
        textureRepeats[material] = 1f;
        return material;
    }

    private static Material GetOrCreateMaterial(string materialName)
    {
        string path = Folder + "Materials/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(LoadMaterial("Temple Weathered Sandstone")); // copies the same URP Lit settings
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static void SetMaps(Material material, Texture2D colour, Texture2D normalMap, Texture2D occlusion)
    {
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", colour);
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", colour);
            material.SetTextureScale("_MainTex", Vector2.one);
        }
        material.SetTexture("_BumpMap", normalMap);
        material.SetFloat("_BumpScale", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_OcclusionMap", occlusion);
        material.SetFloat("_OcclusionStrength", 1f);
        if (occlusion != null) material.EnableKeyword("_OCCLUSIONMAP");
        else material.DisableKeyword("_OCCLUSIONMAP");
        material.SetFloat("_Smoothness", 0.18f); // stone is matte
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
    }

    /// <summary>Loads a texture and makes sure its import settings are right (normal map type, repeat or clamp, 1024 px).</summary>
    private static Texture2D LoadTexture(string file, bool isNormalMap, bool clamp)
    {
        string path = Folder + "Textures/" + file;
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new System.Exception("Texture not found: " + path);

        TextureImporterType type = TextureImporterType.Default;
        if (isNormalMap) type = TextureImporterType.NormalMap;
        TextureWrapMode wrap = TextureWrapMode.Repeat;
        if (clamp) wrap = TextureWrapMode.Clamp;

        if (importer.textureType != type || importer.wrapMode != wrap || importer.maxTextureSize != 1024)
        {
            importer.textureType = type;
            importer.wrapMode = wrap;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material LoadMaterial(string materialName)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Materials/" + materialName + ".mat");
        if (material == null) throw new System.Exception("Material not found: " + materialName);
        return material;
    }
}
