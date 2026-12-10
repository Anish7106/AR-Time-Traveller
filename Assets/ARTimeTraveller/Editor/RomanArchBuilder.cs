using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds level 3, the Roman triumphal arch: two piers, a real stone arch of wedge-shaped stones,
/// fluted columns, an entablature and an attic on top. Run from AR Time Traveller > Rebuild Landmarks.
/// Sizes are in prefab units (1 unit = 40 cm in the room).
/// </summary>
public static class RomanArchBuilder
{
    private const float SpringY = 1.02f;       // the height where the arch curve starts
    private const float ArchInner = 0.42f;     // radius of the opening
    private const float ArchOuter = 0.58f;     // outer radius of the arch stones
    private const float WallHalfDepth = 0.38f; // half the thickness of the walls

    public static void Build()
    {
        LandmarkPrefab arch = new LandmarkPrefab("RepairableRomanGate");
        Material limestone = LandmarkBuilder.romanStone;
        Material columnStone = LandmarkBuilder.columnStone;
        MeshKit stone = arch.Scenery(limestone);
        MeshKit columns = arch.Scenery(columnStone);

        // Stepped platform.
        stone.Box(new Vector3(0f, 0.05f, 0f), new Vector3(2.70f, 0.10f, 1.30f), 0.015f);
        stone.Box(new Vector3(0f, 0.14f, 0f), new Vector3(2.56f, 0.08f, 1.16f), 0.012f);

        // Two piers (left s = -1, right s = 1) with a base moulding, and a ledge where the arch starts.
        for (int s = -1; s <= 1; s += 2)
        {
            stone.Box(new Vector3(s * 0.785f, 0.23f, 0f), new Vector3(0.79f, 0.10f, 0.84f), 0.012f);
            stone.Box(new Vector3(s * 0.785f, 0.60f, 0f), new Vector3(0.73f, 0.84f, WallHalfDepth * 2f), 0.012f);
            stone.Box(new Vector3(s * 0.60f, 0.985f, 0f), new Vector3(0.40f, 0.07f, 0.80f), 0.008f);
            stone.Box(new Vector3(s * 0.975f, 1.34f, 0f), new Vector3(0.35f, 0.64f, WallHalfDepth * 2f), 0.012f);
        }

        // The arch: 9 wedge-shaped stones, 20 degrees each. The middle one (number 4) is the keystone.
        for (int i = 0; i < 9; i++)
        {
            if (i == 4) continue;
            stone.Hexahedron(ArchStone(i * 20f, (i + 1) * 20f, ArchInner, ArchOuter, WallHalfDepth), 0.01f);
        }
        MeshKit keystone = LandmarkBuilder.NewShape(limestone);
        keystone.Hexahedron(ArchStone(80f, 100f, ArchInner - 0.02f, 0.68f, 0.43f), 0.012f);
        arch.Stone("Roman Arch Keystone", keystone);

        AddWallsAboveArch(stone);

        // Fluted columns on the front and back of each pier. The two front columns have loose stones.
        for (int s = -1; s <= 1; s += 2)
        {
            for (int f = -1; f <= 1; f += 2)
            {
                Vector3 foot = new Vector3(s * 0.80f, 0f, f * 0.42f);
                bool isFront = f > 0;
                columns.Box(foot + new Vector3(0f, 0.22f, 0f), new Vector3(0.28f, 0.08f, 0.28f), 0.01f); // square plinth
                columns.Cylinder(foot + new Vector3(0f, 0.26f, 0f), 0.125f, 0.115f, 0.06f, 32);          // round base
                AddColumnDrum(columns, foot, 0.32f, 0.75f);

                MeshKit middleDrum = columns;
                MeshKit capital = columns;
                if (isFront)
                {
                    middleDrum = LandmarkBuilder.NewShape(columnStone);
                    capital = LandmarkBuilder.NewShape(columnStone);
                }
                AddColumnDrum(middleDrum, foot, 0.75f, 1.15f);
                AddColumnDrum(columns, foot, 1.15f, 1.50f);
                AddCapital(capital, foot);

                if (isFront)
                {
                    string side = "Right";
                    if (s < 0) side = "Left";
                    arch.Stone(side + " Column Stone", middleDrum, columnStone);
                    arch.Stone(side + " Capital Stone", capital, columnStone);
                }
            }
        }

        // Entablature: architrave, frieze with a row of small "dentil" blocks, and a projecting cornice.
        stone.Box(new Vector3(0f, 1.71f, 0f), new Vector3(2.36f, 0.10f, 1.10f), 0.012f);
        stone.Box(new Vector3(0f, 1.82f, 0f), new Vector3(2.30f, 0.12f, 1.04f), 0.012f);
        for (int f = -1; f <= 1; f += 2)
            for (int i = 0; i <= 22; i++)
                stone.Box(new Vector3(-1.10f + i * 0.10f, 1.865f, f * 0.535f), new Vector3(0.045f, 0.03f, 0.03f), 0.004f);
        stone.Frustum(0f, 0f, 1.88f, 1.98f, 2.34f, 1.08f, 2.50f, 1.24f, 0.012f);
        stone.Box(new Vector3(0f, 2.00f, 0f), new Vector3(2.52f, 0.04f, 1.26f), 0.01f);

        // Attic on top, with a moulded frame for the inscription (the SPQR plaque appears when restored).
        stone.Box(new Vector3(0f, 2.22f, 0f), new Vector3(2.10f, 0.40f, 0.80f), 0.012f);
        for (int f = -1; f <= 1; f += 2)
        {
            float z = f * 0.405f;
            stone.Rod(new Vector3(-0.64f, 2.05f, z), new Vector3(0.64f, 2.05f, z), 0.016f, 8);
            stone.Rod(new Vector3(-0.64f, 2.39f, z), new Vector3(0.64f, 2.39f, z), 0.016f, 8);
            stone.Rod(new Vector3(-0.64f, 2.05f, z), new Vector3(-0.64f, 2.39f, z), 0.016f, 8);
            stone.Rod(new Vector3(0.64f, 2.05f, z), new Vector3(0.64f, 2.39f, z), 0.016f, 8);
        }
        stone.Frustum(0f, 0f, 2.42f, 2.48f, 2.10f, 0.80f, 2.20f, 0.90f, 0.01f);
        stone.Box(new Vector3(0f, 2.50f, 0f), new Vector3(2.22f, 0.04f, 0.92f), 0.008f);

        // A fallen column drum (lying on its side) and a broken block.
        MeshKit drum = LandmarkBuilder.NewShape(LandmarkBuilder.crackedStone);
        drum.Placement = Matrix4x4.TRS(new Vector3(1.55f, 0.095f, 0.80f), Quaternion.Euler(0f, 30f, 90f), Vector3.one);
        drum.Cylinder(new Vector3(0f, -0.17f, 0f), 0.095f, 0.095f, 0.34f, 72, 24, 0.08f);
        drum.Placement = Matrix4x4.identity;
        arch.Rubble("Fallen Drum", drum);
        arch.Rubble("Broken Block", LandmarkBuilder.RubbleBlock(new Vector3(-1.55f, 0f, 0.72f), 0.18f, 7));
        arch.Save();
    }

    /// <summary>The 8 corners of one wedge stone of the arch, between two angles (0 = right, 90 = top, 180 = left).</summary>
    private static Vector3[] ArchStone(float fromAngle, float toAngle, float innerRadius, float outerRadius, float halfDepth)
    {
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            // Here "right" corners use the second angle and "top" corners use the outer radius.
            float angle = fromAngle * Mathf.Deg2Rad;
            if (MeshKit.IsRight(i)) angle = toAngle * Mathf.Deg2Rad;
            float radius = innerRadius;
            if (MeshKit.IsTop(i)) radius = outerRadius;
            float z = -halfDepth;
            if (MeshKit.IsFront(i)) z = halfDepth;
            corners[i] = new Vector3(Mathf.Cos(angle) * radius, SpringY + Mathf.Sin(angle) * radius, z);
        }
        return corners;
    }

    /// <summary>
    /// The walls above the arch ("spandrels"). They are cut into pieces that follow the curve of the arch
    /// on the inside and reach the side or top of the wall on the outside.
    /// </summary>
    private static void AddWallsAboveArch(MeshKit stone)
    {
        const float wallHalfWidth = 0.80f;
        const float wallTopY = 1.66f;

        // Cut at every arch stone joint, and where a line from the arch centre hits the top corners of the wall.
        float cornerAngle = Mathf.Atan2(wallTopY - SpringY, wallHalfWidth) * Mathf.Rad2Deg;
        List<float> cuts = new List<float> { 0f, 20f, 40f, 60f, 80f, 100f, 120f, 140f, 160f, 180f, cornerAngle, 180f - cornerAngle };
        cuts.Sort();

        for (int i = 0; i < cuts.Count - 1; i++)
        {
            Vector3[] corners = new Vector3[8];
            for (int k = 0; k < 8; k++)
            {
                float angle = cuts[i] * Mathf.Deg2Rad;
                if (MeshKit.IsRight(k)) angle = cuts[i + 1] * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                Vector2 point = direction * ArchOuter; // inner edge: on the arch
                if (MeshKit.IsTop(k)) point = WallEdge(direction, wallHalfWidth, wallTopY - SpringY); // outer edge: on the wall

                float z = -WallHalfDepth;
                if (MeshKit.IsFront(k)) z = WallHalfDepth;
                corners[k] = new Vector3(point.x, SpringY + point.y, z);
            }
            stone.Hexahedron(corners, 0.006f);
        }
    }

    /// <summary>Where a line from the arch's centre meets the side or the top of the wall around it.</summary>
    private static Vector2 WallEdge(Vector2 direction, float halfWidth, float height)
    {
        float toSide = float.MaxValue;
        if (Mathf.Abs(direction.x) > 0.0001f) toSide = halfWidth / Mathf.Abs(direction.x);
        float toTop = float.MaxValue;
        if (direction.y > 0.0001f) toTop = height / direction.y;
        return direction * Mathf.Min(toSide, toTop);
    }

    // The column gets slightly thinner as it rises (like real Roman columns).
    private static float ColumnRadius(float y)
    {
        return Mathf.Lerp(0.10f, 0.088f, (y - 0.32f) / 1.18f);
    }

    private static void AddColumnDrum(MeshKit kit, Vector3 foot, float fromY, float toY)
    {
        kit.Cylinder(foot + new Vector3(0f, fromY, 0f), ColumnRadius(fromY), ColumnRadius(toY), toY - fromY, 120, 24, 0.08f);
    }

    private static void AddCapital(MeshKit kit, Vector3 foot)
    {
        kit.Cylinder(foot + new Vector3(0f, 1.50f, 0f), 0.096f, 0.096f, 0.025f, 32);         // neck ring
        kit.Cylinder(foot + new Vector3(0f, 1.525f, 0f), 0.09f, 0.13f, 0.095f, 64, 8, 0.18f); // flared bell with leaf-like lobes
        kit.Box(foot + new Vector3(0f, 1.64f, 0f), new Vector3(0.30f, 0.04f, 0.30f), 0.008f); // square top slab
    }
}
