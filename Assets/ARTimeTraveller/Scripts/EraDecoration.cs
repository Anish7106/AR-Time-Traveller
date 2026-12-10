using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The decoration that appears on top of a landmark when it is restored, built from simple shapes:
///  - temple: a golden winged sun disc above the gateway (an Egyptian symbol of protection),
///  - obelisk: a gilded pyramid tip, as real obelisks had,
///  - Roman arch: a stone plaque carved with SPQR ("the Senate and People of Rome").
/// Used by RestorationReveal. Positions are in the landmark's own units.
/// </summary>
public static class EraDecoration
{
    private static Mesh pyramidMesh;

    public static GameObject Build(LandmarkInfo info, Transform parent, Material gold, Material turquoise, Material stone)
    {
        GameObject root = new GameObject("Era Decoration - " + info.Name);
        root.transform.SetParent(parent, false);

        if (info.Ornament == RevealOrnament.WingedSunDisc) BuildWingedSun(root.transform, gold, turquoise);
        if (info.Ornament == RevealOrnament.GoldenCapstone) BuildGoldenTip(root.transform, gold);
        if (info.Ornament == RevealOrnament.RomanInscription) BuildPlaque(root.transform, gold, stone);
        return root;
    }

    private static void BuildWingedSun(Transform root, Material gold, Material turquoise)
    {
        root.localPosition = new Vector3(0f, 1.43f, 0.37f); // on the cornice above the temple gateway

        Transform disc = CreatePart(PrimitiveType.Cylinder, "Sun Disc", gold, root);
        disc.localRotation = Quaternion.Euler(90f, 0f, 0f); // stand the flat cylinder up to face the front
        disc.localScale = new Vector3(0.30f, 0.02f, 0.30f);

        Transform gem = CreatePart(PrimitiveType.Cylinder, "Sun Disc Centre", turquoise, root);
        gem.localPosition = new Vector3(0f, 0f, 0.025f);
        gem.localRotation = Quaternion.Euler(90f, 0f, 0f);
        gem.localScale = new Vector3(0.14f, 0.01f, 0.14f);

        // One wing on the left (side = -1) and one on the right (side = 1), tilted slightly upwards.
        for (int side = -1; side <= 1; side += 2)
        {
            Transform wing = CreatePart(PrimitiveType.Cube, "Sun Wing", gold, root);
            wing.localPosition = new Vector3(side * 0.34f, 0.02f, 0f);
            wing.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
            wing.localScale = new Vector3(0.40f, 0.08f, 0.03f);
        }
    }

    private static void BuildGoldenTip(Transform root, Material gold)
    {
        root.localPosition = new Vector3(0f, 2.395f, 0f); // covers the obelisk's pyramid tip

        GameObject tip = new GameObject("Gilded Capstone", typeof(MeshFilter), typeof(MeshRenderer));
        tip.transform.SetParent(root, false);
        tip.transform.localScale = new Vector3(0.25f, 0.21f, 0.25f);
        if (pyramidMesh == null) pyramidMesh = CreatePyramidMesh(); // made once, then reused
        tip.GetComponent<MeshFilter>().sharedMesh = pyramidMesh;
        tip.GetComponent<MeshRenderer>().sharedMaterial = gold;
    }

    private static void BuildPlaque(Transform root, Material gold, Material stone)
    {
        root.localPosition = new Vector3(0f, 2.22f, 0.43f); // in the frame on the attic of the arch

        Transform plaque = CreatePart(PrimitiveType.Cube, "Inscription Plaque", stone, root);
        plaque.localScale = new Vector3(1.05f, 0.28f, 0.08f);
        Transform trim = CreatePart(PrimitiveType.Cube, "Plaque Gold Trim", gold, root);
        trim.localPosition = new Vector3(0f, -0.16f, 0f);
        trim.localScale = new Vector3(1.12f, 0.04f, 0.10f);

        // 3D text for the letters.
        GameObject textObject = new GameObject("SPQR Letters", typeof(RectTransform));
        textObject.transform.SetParent(root, false);
        textObject.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // face the player (+Z)
        TextMeshPro letters = textObject.AddComponent<TextMeshPro>();
        letters.rectTransform.sizeDelta = new Vector2(0.9f, 0.22f);
        letters.font = TMP_Settings.defaultFontAsset;
        letters.text = "SPQR";
        letters.fontStyle = FontStyles.Bold;
        letters.alignment = TextAlignmentOptions.Center;
        letters.color = TimeTravellerPalette.RepairGold;
        letters.enableAutoSizing = true;
        letters.fontSizeMin = 0.1f;
        letters.fontSizeMax = 10f;
    }

    /// <summary>A four-sided pyramid with its base at y = 0 and its tip at y = 1. Also used by PastWorld.</summary>
    public static Mesh CreatePyramidMesh()
    {
        Vector3 a = new Vector3(-0.5f, 0f, -0.5f);
        Vector3 b = new Vector3(0.5f, 0f, -0.5f);
        Vector3 c = new Vector3(0.5f, 0f, 0.5f);
        Vector3 d = new Vector3(-0.5f, 0f, 0.5f);
        Vector3 top = new Vector3(0f, 1f, 0f);

        Mesh mesh = new Mesh();
        mesh.name = "Capstone Pyramid";
        // Each side gets its own three corners so the faces look sharp, not smooth.
        mesh.vertices = new Vector3[] { a, top, b, b, top, c, c, top, d, d, top, a };
        mesh.triangles = new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A simple shape with no collider (decorations must never block taps on the stones).</summary>
    private static Transform CreatePart(PrimitiveType shape, string partName, Material material, Transform parent)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Object.Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return part.transform;
    }
}
