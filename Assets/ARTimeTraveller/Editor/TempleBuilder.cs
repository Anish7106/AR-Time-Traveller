using UnityEngine;

/// <summary>
/// Builds level 1, the Egyptian temple: a platform with stairs, two sloping gate towers ("pylons")
/// with carved reliefs, and a gateway between them. Run from AR Time Traveller > Rebuild Landmarks.
/// Sizes are in prefab units (1 unit = 40 cm in the room).
/// </summary>
public static class TempleBuilder
{
    // The pylon walls lean inwards: wide at the bottom (y = 0.24), narrower at the top (y = 1.80).
    private static float PylonWidth(float y)
    {
        return Mathf.Lerp(1.04f, 0.80f, (y - 0.24f) / 1.56f);
    }

    private static float PylonDepth(float y)
    {
        return Mathf.Lerp(0.80f, 0.60f, (y - 0.24f) / 1.56f);
    }

    public static void Build()
    {
        LandmarkPrefab temple = new LandmarkPrefab("RepairableTemple");
        Material sandstone = LandmarkBuilder.templeStone;
        MeshKit stone = temple.Scenery(sandstone);

        // Platform of two layers, with a staircase down to the ground in front.
        stone.Box(new Vector3(0f, 0.08f, 0f), new Vector3(3.0f, 0.16f, 1.7f), 0.02f);
        stone.Box(new Vector3(0f, 0.20f, 0f), new Vector3(2.8f, 0.08f, 1.5f), 0.015f);
        stone.Box(new Vector3(0f, 0.04f, 1.025f), new Vector3(1.2f, 0.08f, 0.35f), 0.012f);
        stone.Box(new Vector3(0f, 0.12f, 0.965f), new Vector3(1.1f, 0.08f, 0.23f), 0.012f);
        MeshKit step = LandmarkBuilder.NewShape(sandstone);
        step.Box(new Vector3(0f, 0.20f, 0.855f), new Vector3(1.0f, 0.08f, 0.21f), 0.012f);
        temple.Stone("Temple Entrance Step", step);

        // The two pylons (gate towers). The right one has broken off; its top is a loose stone.
        AddPylon(stone, -0.92f, 0.24f, 1.80f);
        AddPylon(stone, 0.92f, 0.24f, 1.20f);
        MeshKit upperPylon = LandmarkBuilder.NewShape(sandstone);
        AddPylon(upperPylon, 0.92f, 1.20f, 1.80f);
        AddPylonCornice(upperPylon, 0.92f, 1.80f);
        temple.Stone("Upper Pylon Stone", upperPylon);
        MeshKit leftCap = LandmarkBuilder.NewShape(sandstone);
        AddPylonCornice(leftCap, -0.92f, 1.80f);
        temple.Stone("Left Pylon Cap", leftCap);

        // Carved and painted relief panels on the front (face 1) and back (face -1) of both pylons.
        MeshKit relief = temple.Scenery(LandmarkBuilder.templeRelief);
        for (int face = -1; face <= 1; face += 2)
        {
            AddReliefPanel(relief, -0.92f, 0.36f, 1.66f, face);
            AddReliefPanel(relief, 0.92f, 0.36f, 1.14f, face); // stops below the break
        }

        // The gateway between the pylons: two door jambs, a lintel on top, a dark doorway and a cornice.
        stone.Box(new Vector3(-0.38f, 0.68f, 0.02f), new Vector3(0.32f, 0.88f, 0.56f), 0.015f);
        stone.Box(new Vector3(0.38f, 0.86f, 0.02f), new Vector3(0.32f, 0.52f, 0.56f), 0.015f);
        MeshKit jamb = LandmarkBuilder.NewShape(sandstone);
        jamb.Box(new Vector3(0.38f, 0.42f, 0.02f), new Vector3(0.32f, 0.36f, 0.56f), 0.015f);
        temple.Stone("Front Wall Stone", jamb);
        MeshKit lintel = LandmarkBuilder.NewShape(sandstone);
        lintel.Box(new Vector3(0f, 1.24f, 0.02f), new Vector3(0.92f, 0.24f, 0.56f), 0.015f);
        temple.Stone("Gate Lintel Stone", lintel);
        temple.Scenery(LandmarkBuilder.doorShadow).Box(new Vector3(0f, 0.68f, -0.18f), new Vector3(0.46f, 0.88f, 0.06f), 0f);
        stone.Rod(new Vector3(-0.50f, 1.36f, 0.30f), new Vector3(0.50f, 1.36f, 0.30f), 0.022f, 8);
        stone.Frustum(0f, 0.02f, 1.36f, 1.50f, 1.00f, 0.58f, 1.14f, 0.72f, 0.012f);
        stone.Box(new Vector3(0f, 1.53f, 0.02f), new Vector3(1.16f, 0.06f, 0.74f), 0.012f);
        temple.Scenery(LandmarkBuilder.turquoise).Box(new Vector3(0f, 1.385f, 0.325f), new Vector3(1.0f, 0.03f, 0.02f), 0f); // painted band

        // Fallen blocks (they disappear when the temple is restored).
        temple.Rubble("Pylon Block", LandmarkBuilder.RubbleBlock(new Vector3(1.30f, 0.24f, 0.58f), 0.22f, 1));
        temple.Rubble("Broken Block", LandmarkBuilder.RubbleBlock(new Vector3(1.28f, 0f, 1.08f), 0.17f, 2));
        temple.Rubble("Cornice Chip", LandmarkBuilder.RubbleBlock(new Vector3(-1.58f, 0f, 0.98f), 0.13f, 3));
        temple.Save();
    }

    /// <summary>A sloping pylon wall from fromY to toY, with rounded mouldings up its four corners.</summary>
    private static void AddPylon(MeshKit kit, float x, float fromY, float toY)
    {
        kit.Frustum(x, 0f, fromY, toY, PylonWidth(fromY), PylonDepth(fromY), PylonWidth(toY), PylonDepth(toY), 0.02f);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 bottom = new Vector3(x + side * PylonWidth(fromY) / 2f, fromY, face * PylonDepth(fromY) / 2f);
                Vector3 top = new Vector3(x + side * PylonWidth(toY) / 2f, toY, face * PylonDepth(toY) / 2f);
                kit.Rod(bottom, top, 0.028f, 8);
            }
        }
    }

    /// <summary>The top of a pylon: a rounded moulding around it, the flared cornice and a flat cap stone.</summary>
    private static void AddPylonCornice(MeshKit kit, float x, float y)
    {
        float w = PylonWidth(y) / 2f;
        float d = PylonDepth(y) / 2f;
        kit.Rod(new Vector3(x - w, y, d), new Vector3(x + w, y, d), 0.028f, 8);
        kit.Rod(new Vector3(x - w, y, -d), new Vector3(x + w, y, -d), 0.028f, 8);
        kit.Rod(new Vector3(x - w, y, -d), new Vector3(x - w, y, d), 0.028f, 8);
        kit.Rod(new Vector3(x + w, y, -d), new Vector3(x + w, y, d), 0.028f, 8);
        kit.Frustum(x, 0f, y, y + 0.16f, w * 2f + 0.03f, d * 2f + 0.03f, w * 2f + 0.20f, d * 2f + 0.20f, 0.012f);
        kit.Box(new Vector3(x, y + 0.19f, 0f), new Vector3(w * 2f + 0.22f, 0.06f, d * 2f + 0.22f), 0.012f);
    }

    /// <summary>A thin carved panel lying on the sloping front (face = 1) or back (face = -1) of a pylon.</summary>
    private static void AddReliefPanel(MeshKit kit, float x, float bottomY, float topY, int face)
    {
        const float pictureTopY = 1.66f; // the picture always reaches this height, so a short panel shows only its lower part
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float y = bottomY;
            if (MeshKit.IsTop(i)) y = topY;
            float halfWidth = PylonWidth(y) / 2f - 0.10f;
            float wallSurface = PylonDepth(y) / 2f;

            float cornerX = x - halfWidth;
            if (MeshKit.IsRight(i)) cornerX = x + halfWidth;
            float depth = wallSurface - 0.02f;                  // the back of the panel is sunk into the wall...
            if (MeshKit.IsFront(i)) depth = wallSurface + 0.006f; // ...and its front sticks out a little
            corners[i] = new Vector3(cornerX, y, face * depth);
        }
        float pictureHalf = PylonWidth(bottomY) / 2f - 0.10f;
        kit.Hexahedron(corners, 0.004f, Rect.MinMaxRect(x - pictureHalf, bottomY, x + pictureHalf, pictureTopY));
    }
}
