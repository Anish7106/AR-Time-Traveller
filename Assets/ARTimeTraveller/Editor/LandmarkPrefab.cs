using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One landmark prefab while it is being rebuilt. It opens the prefab, removes the old scenery
/// (keeping the 5 loose stones and their glowing gaps), collects the new shapes, and saves it all.
/// Used by TempleBuilder, ObeliskBuilder and RomanArchBuilder.
/// </summary>
public class LandmarkPrefab
{
    private GameObject root;
    private RepairableStructure structure;
    private string prefabPath;
    private string meshPath;
    private Dictionary<Material, MeshKit> scenery = new Dictionary<Material, MeshKit>();
    private List<Mesh> meshes = new List<Mesh>();
    private int stonesPlaced;

    public LandmarkPrefab(string prefabName)
    {
        prefabPath = LandmarkBuilder.Folder + "Prefabs/" + prefabName + ".prefab";
        meshPath = LandmarkBuilder.Folder + "Models/" + prefabName + " Meshes.asset";
        root = PrefabUtility.LoadPrefabContents(prefabPath);
        structure = root.GetComponent<RepairableStructure>();
        structure.pieceRepairedMaterials = new Material[structure.repairPieces.Length];

        // Remove the old scenery, but keep the loose stones and their glowing gaps.
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = root.transform.GetChild(i);
            if (!IsStoneOrGap(child)) Object.DestroyImmediate(child.gameObject);
        }
    }

    private bool IsStoneOrGap(Transform child)
    {
        foreach (Transform piece in structure.repairPieces) if (piece == child) return true;
        foreach (Transform gap in structure.targetSlots) if (gap == child) return true;
        return false;
    }

    /// <summary>The shape that collects all the fixed scenery made of one material.</summary>
    public MeshKit Scenery(Material material)
    {
        if (!scenery.ContainsKey(material)) scenery[material] = LandmarkBuilder.NewShape(material);
        return scenery[material];
    }

    /// <summary>
    /// Gives a loose stone (and its glowing gap) a new shape. The gap sits exactly where the shape was built;
    /// the stone starts on the ground in front of the landmark.
    /// fittedMaterial (optional) is the material the stone gets once fitted, for example a carved panel.
    /// </summary>
    public void Stone(string stoneName, MeshKit shape, Material fittedMaterial = null)
    {
        int index = FindStone(stoneName);
        Bounds bounds = shape.GetBounds();
        Mesh mesh = Keep(shape.ToMesh(stoneName, bounds.center, bounds.size));

        // The glowing gap: where the stone belongs.
        Transform gap = structure.targetSlots[index];
        gap.localPosition = bounds.center;
        gap.localRotation = Quaternion.identity;
        gap.localScale = bounds.size;
        gap.GetComponent<MeshFilter>().sharedMesh = mesh;
        Collider gapCollider = gap.GetComponent<Collider>();
        if (gapCollider != null) Object.DestroyImmediate(gapCollider); // gaps must not block taps on stones

        // The loose stone: in a row on the ground in front of the landmark, each turned a little.
        Transform piece = structure.repairPieces[index];
        piece.localScale = bounds.size;
        piece.localRotation = Quaternion.Euler(0f, stonesPlaced * 23 % 50 - 25, 0f);
        piece.localPosition = new Vector3(-1.1f + 0.55f * stonesPlaced, bounds.size.y / 2f, 1.7f);
        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
        piece.GetComponent<MeshRenderer>().sharedMaterial = structure.damagedMaterial;
        BoxCollider box = piece.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.center = Vector3.zero;
            box.size = Vector3.one;
        }

        // Stones are tapped and carried (PieceCarrier), so they need no physics body or other scripts.
        foreach (MonoBehaviour leftover in piece.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(leftover);
        Rigidbody body = piece.GetComponent<Rigidbody>();
        if (body != null) Object.DestroyImmediate(body);

        structure.pieceRepairedMaterials[index] = fittedMaterial;
        stonesPlaced++;
    }

    private int FindStone(string stoneName)
    {
        for (int i = 0; i < structure.repairPieces.Length; i++)
            if (structure.repairPieces[i].name == "Loose Stone - " + stoneName) return i;
        throw new System.Exception("No stone called " + stoneName + " in " + root.name);
    }

    /// <summary>A fallen block. Its name starts with "Rubble" so RestorationReveal clears it away.</summary>
    public void Rubble(string rubbleName, MeshKit shape)
    {
        AddPart("Rubble - " + rubbleName, Keep(shape.ToMesh("Rubble " + rubbleName)), LandmarkBuilder.crackedStone);
    }

    /// <summary>Turns the scenery into objects, saves all meshes into one asset file, and saves the prefab.</summary>
    public void Save()
    {
        foreach (KeyValuePair<Material, MeshKit> pair in scenery)
        {
            Material material = pair.Key;
            Mesh mesh = pair.Value.ToMesh(root.name + " " + material.name);
            AddPart("Scenery - " + material.name, Keep(mesh), material);
        }

        // A prefab can only use meshes that are saved as assets, so they all go into one file.
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(meshes[0], meshPath);
        for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshPath);

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private void AddPart(string partName, Mesh mesh, Material material)
    {
        GameObject part = new GameObject(partName, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(root.transform, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private Mesh Keep(Mesh mesh)
    {
        meshes.Add(mesh);
        return mesh;
    }
}
