using UnityEngine;

/// <summary>
/// Builds level 2, the desert obelisk: a stepped base, a pedestal with engraved tablets,
/// and a tapering shaft with hieroglyphs and a pyramid tip. Run from AR Time Traveller > Rebuild Landmarks.
/// Sizes are in prefab units (1 unit = 40 cm in the room).
/// </summary>
public static class ObeliskBuilder
{
    // The shaft narrows from 0.36 wide at its foot (y = 0.66) to 0.235 at the top (y = 2.40).
    private static float ShaftWidth(float y)
    {
        return Mathf.Lerp(0.36f, 0.235f, (y - 0.66f) / 1.74f);
    }

    public static void Build()
    {
        LandmarkPrefab obelisk = new LandmarkPrefab("RepairableObelisk");
        Material baseStone = LandmarkBuilder.templeStone;
        Material shaftStone = LandmarkBuilder.obeliskStone;
        MeshKit blocks = obelisk.Scenery(baseStone);
        MeshKit granite = obelisk.Scenery(shaftStone);

        // Stepped base of cut blocks. The front of the upper step is a loose stone.
        blocks.Box(new Vector3(0f, 0.05f, 0f), new Vector3(1.5f, 0.10f, 1.5f), 0.015f);
        blocks.Box(new Vector3(0f, 0.15f, -0.11f), new Vector3(1.24f, 0.10f, 1.02f), 0.015f);
        MeshKit step = LandmarkBuilder.NewShape(baseStone);
        step.Box(new Vector3(0f, 0.15f, 0.51f), new Vector3(1.24f, 0.10f, 0.22f), 0.015f);
        obelisk.Stone("Obelisk Base Step", step, baseStone);

        // Pedestal: a base moulding, a cube-shaped "die", and a flared cornice.
        granite.Box(new Vector3(0f, 0.23f, 0f), new Vector3(0.92f, 0.06f, 0.92f), 0.012f);
        granite.Box(new Vector3(0f, 0.41f, 0f), new Vector3(0.80f, 0.30f, 0.80f), 0.012f);
        granite.Frustum(0f, 0f, 0.56f, 0.62f, 0.82f, 0.82f, 0.94f, 0.94f, 0.01f);
        granite.Box(new Vector3(0f, 0.64f, 0f), new Vector3(0.94f, 0.04f, 0.94f), 0.01f);

        // Engraved tablets: two loose ones on the front, and one on each of the other three sides.
        MeshKit leftTablet = LandmarkBuilder.NewShape(shaftStone);
        leftTablet.Box(new Vector3(-0.19f, 0.41f, 0.41f), new Vector3(0.30f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(-0.34f, 0.30f, -0.04f, 0.52f));
        obelisk.Stone("Left Engraved Tablet", leftTablet, LandmarkBuilder.tabletGlyphs);
        MeshKit rightTablet = LandmarkBuilder.NewShape(shaftStone);
        rightTablet.Box(new Vector3(0.19f, 0.41f, 0.41f), new Vector3(0.30f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(0.04f, 0.30f, 0.34f, 0.52f));
        obelisk.Stone("Right Engraved Tablet", rightTablet, LandmarkBuilder.tabletGlyphs);
        MeshKit sideTablets = obelisk.Scenery(LandmarkBuilder.tabletGlyphs);
        for (int side = 1; side < 4; side++)
        {
            sideTablets.Placement = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * side, 0f)); // turn to the next side
            sideTablets.Box(new Vector3(0f, 0.41f, 0.41f), new Vector3(0.62f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(-0.31f, 0.30f, 0.31f, 0.52f));
        }
        sideTablets.Placement = Matrix4x4.identity;

        // The shaft. Its top part and the pyramid tip ("pyramidion") are the loose crown stone.
        granite.Frustum(0f, 0f, 0.66f, 2.08f, ShaftWidth(0.66f), ShaftWidth(0.66f), ShaftWidth(2.08f), ShaftWidth(2.08f), 0.01f);
        MeshKit crown = LandmarkBuilder.NewShape(shaftStone);
        crown.Frustum(0f, 0f, 2.08f, 2.40f, ShaftWidth(2.08f), ShaftWidth(2.08f), ShaftWidth(2.40f), ShaftWidth(2.40f), 0.01f);
        crown.Pyramid(new Vector3(0f, 2.40f, 0f), ShaftWidth(2.40f), ShaftWidth(2.40f), 0.20f);
        obelisk.Stone("Obelisk Crown", crown);

        // A column of hieroglyphs on every side. The front one is a loose stone.
        MeshKit face = LandmarkBuilder.NewShape(shaftStone);
        AddGlyphPanel(face, Matrix4x4.identity);
        obelisk.Stone("Carved Face Stone", face, LandmarkBuilder.obeliskGlyphs);
        MeshKit glyphs = obelisk.Scenery(LandmarkBuilder.obeliskGlyphs);
        for (int side = 1; side < 4; side++)
            AddGlyphPanel(glyphs, Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * side, 0f)));

        obelisk.Rubble("Granite Chip", LandmarkBuilder.RubbleBlock(new Vector3(0.98f, 0f, 0.55f), 0.16f, 4));
        obelisk.Rubble("Broken Block", LandmarkBuilder.RubbleBlock(new Vector3(-0.95f, 0f, -0.25f), 0.13f, 5));
        obelisk.Save();
    }

    /// <summary>A thin carved panel on the sloping front of the shaft; "placement" turns it onto another side.</summary>
    private static void AddGlyphPanel(MeshKit kit, Matrix4x4 placement)
    {
        const float bottomY = 0.95f;
        const float topY = 1.85f;
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float y = bottomY;
            if (MeshKit.IsTop(i)) y = topY;
            float halfWidth = ShaftWidth(y) / 2f - 0.045f;
            float shaftSurface = ShaftWidth(y) / 2f;

            float x = -halfWidth;
            if (MeshKit.IsRight(i)) x = halfWidth;
            float z = shaftSurface - 0.02f;                   // the back of the panel is sunk into the shaft...
            if (MeshKit.IsFront(i)) z = shaftSurface + 0.008f; // ...and its front sticks out a little
            corners[i] = new Vector3(x, y, z);
        }
        float pictureHalf = ShaftWidth(bottomY) / 2f - 0.045f;
        kit.Placement = placement;
        kit.Hexahedron(corners, 0.004f, Rect.MinMaxRect(-pictureHalf, bottomY, pictureHalf, topY));
        kit.Placement = Matrix4x4.identity;
    }
}
