using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the three landmark prefabs (Egyptian temple, obelisk, Roman arch) out of detailed stone shapes.
/// Menu: AR Time Traveller > Rebuild Landmarks.
///
/// It keeps each prefab's 5 loose stones and glowing gaps with all their game settings, and only
/// replaces their shapes and the scenery around them. Shapes come from MeshKit.
/// All sizes are in the prefab's own units: the prefab is scaled to 0.4, so 1 unit = 40 cm. +Z is the front.
/// Textures are free CC0 textures from Poly Haven (see Textures/PolyHaven/CREDITS.txt).
/// </summary>
public static class LandmarkBuilder
{
    private const string Folder = "Assets/ARTimeTraveller/";

    private static Material templeStone, templeRelief, turquoise, doorShadow;
    private static Material obeliskStone, obeliskGlyphs, tabletGlyphs;
    private static Material romanStone, columnStone, crackedStone;

    /// <summary>How many times each texture repeats per unit, so stones look the right size.</summary>
    private static readonly Dictionary<Material, float> textureRepeats = new Dictionary<Material, float>();

    [MenuItem("AR Time Traveller/Rebuild Landmarks")]
    public static void RebuildAll()
    {
        SetUpMaterials();
        if (!AssetDatabase.IsValidFolder(Folder + "Models")) AssetDatabase.CreateFolder("Assets/ARTimeTraveller", "Models");
        BuildTemple();
        BuildObelisk();
        BuildRomanArch();
        AssetDatabase.SaveAssets();
        Debug.Log("Landmarks rebuilt.");
    }

    /// <summary>Same as the menu item; used when running the builder from the command line.</summary>
    public static string Run() { RebuildAll(); return "Landmarks rebuilt"; }

    private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // =====================================================================
    // 1. EGYPTIAN TEMPLE: two sloping pylons, a gateway, carved reliefs.
    // =====================================================================

    // The pylon walls lean inwards: wide at the bottom (y 0.24), narrower at the top (y 1.80).
    private static float PylonWidth(float y) => Mathf.Lerp(1.04f, 0.80f, (y - 0.24f) / 1.56f);
    private static float PylonDepth(float y) => Mathf.Lerp(0.80f, 0.60f, (y - 0.24f) / 1.56f);

    private static void BuildTemple()
    {
        var temple = new Landmark("RepairableTemple");
        MeshKit stone = temple.Scenery(templeStone);

        // Platform of two layers, with a staircase down to the ground in front.
        stone.Box(V(0f, 0.08f, 0f), V(3.0f, 0.16f, 1.7f), 0.02f);
        stone.Box(V(0f, 0.20f, 0f), V(2.8f, 0.08f, 1.5f), 0.015f);
        stone.Box(V(0f, 0.04f, 1.025f), V(1.2f, 0.08f, 0.35f), 0.012f);
        stone.Box(V(0f, 0.12f, 0.965f), V(1.1f, 0.08f, 0.23f), 0.012f);
        MeshKit step = NewShape(templeStone);
        step.Box(V(0f, 0.20f, 0.855f), V(1.0f, 0.08f, 0.21f), 0.012f);
        temple.Stone("Temple Entrance Step", step);

        // The two pylons (gate towers). The right one has broken off; its top is a loose stone.
        AddPylon(stone, -0.92f, 0.24f, 1.80f);
        AddPylon(stone, 0.92f, 0.24f, 1.20f);
        MeshKit upperPylon = NewShape(templeStone);
        AddPylon(upperPylon, 0.92f, 1.20f, 1.80f);
        AddPylonCornice(upperPylon, 0.92f, 1.80f);
        temple.Stone("Upper Pylon Stone", upperPylon);
        MeshKit leftCap = NewShape(templeStone);
        AddPylonCornice(leftCap, -0.92f, 1.80f);
        temple.Stone("Left Pylon Cap", leftCap);

        // Carved and painted relief panels on the front and back of both pylons.
        MeshKit relief = temple.Scenery(templeRelief);
        for (int face = -1; face <= 1; face += 2)
        {
            AddReliefPanel(relief, -0.92f, 0.36f, 1.66f, face);
            AddReliefPanel(relief, 0.92f, 0.36f, 1.14f, face); // stops below the break
        }

        // The gateway between the pylons: two door jambs, a lintel on top, a dark doorway and a cornice.
        stone.Box(V(-0.38f, 0.68f, 0.02f), V(0.32f, 0.88f, 0.56f), 0.015f);
        stone.Box(V(0.38f, 0.86f, 0.02f), V(0.32f, 0.52f, 0.56f), 0.015f);
        MeshKit jamb = NewShape(templeStone);
        jamb.Box(V(0.38f, 0.42f, 0.02f), V(0.32f, 0.36f, 0.56f), 0.015f);
        temple.Stone("Front Wall Stone", jamb);
        MeshKit lintel = NewShape(templeStone);
        lintel.Box(V(0f, 1.24f, 0.02f), V(0.92f, 0.24f, 0.56f), 0.015f);
        temple.Stone("Gate Lintel Stone", lintel);
        temple.Scenery(doorShadow).Box(V(0f, 0.68f, -0.18f), V(0.46f, 0.88f, 0.06f), 0f);
        stone.Rod(V(-0.50f, 1.36f, 0.30f), V(0.50f, 1.36f, 0.30f), 0.022f, 8);
        stone.Frustum(0f, 0.02f, 1.36f, 1.50f, 1.00f, 0.58f, 1.14f, 0.72f, 0.012f);
        stone.Box(V(0f, 1.53f, 0.02f), V(1.16f, 0.06f, 0.74f), 0.012f);
        temple.Scenery(turquoise).Box(V(0f, 1.385f, 0.325f), V(1.0f, 0.03f, 0.02f), 0f); // painted band

        // Fallen blocks (they disappear when the temple is restored).
        temple.Rubble("Pylon Block", RubbleBlock(V(1.30f, 0.24f, 0.58f), 0.22f, 1));
        temple.Rubble("Broken Block", RubbleBlock(V(1.28f, 0f, 1.08f), 0.17f, 2));
        temple.Rubble("Cornice Chip", RubbleBlock(V(-1.58f, 0f, 0.98f), 0.13f, 3));
        temple.Save();
    }

    private static void AddPylon(MeshKit kit, float x, float fromY, float toY)
    {
        kit.Frustum(x, 0f, fromY, toY, PylonWidth(fromY), PylonDepth(fromY), PylonWidth(toY), PylonDepth(toY), 0.02f);
        // Rounded "torus" mouldings run up the four corners.
        for (int side = -1; side <= 1; side += 2)
            for (int face = -1; face <= 1; face += 2)
                kit.Rod(V(x + side * PylonWidth(fromY) / 2f, fromY, face * PylonDepth(fromY) / 2f),
                        V(x + side * PylonWidth(toY) / 2f, toY, face * PylonDepth(toY) / 2f), 0.028f, 8);
    }

    /// <summary>The top of a pylon: a torus moulding, the flared "cavetto" cornice and a flat cap stone.</summary>
    private static void AddPylonCornice(MeshKit kit, float x, float y)
    {
        float w = PylonWidth(y) / 2f, d = PylonDepth(y) / 2f;
        kit.Rod(V(x - w, y, d), V(x + w, y, d), 0.028f, 8);
        kit.Rod(V(x - w, y, -d), V(x + w, y, -d), 0.028f, 8);
        kit.Rod(V(x - w, y, -d), V(x - w, y, d), 0.028f, 8);
        kit.Rod(V(x + w, y, -d), V(x + w, y, d), 0.028f, 8);
        kit.Frustum(x, 0f, y, y + 0.16f, w * 2f + 0.03f, d * 2f + 0.03f, w * 2f + 0.20f, d * 2f + 0.20f, 0.012f);
        kit.Box(V(x, y + 0.19f, 0f), V(w * 2f + 0.22f, 0.06f, d * 2f + 0.22f), 0.012f);
    }

    /// <summary>A thin carved panel lying on the sloping front (face = 1) or back (face = -1) of a pylon.</summary>
    private static void AddReliefPanel(MeshKit kit, float x, float bottomY, float topY, int face)
    {
        const float pictureTopY = 1.66f; // the picture always covers this height, so a short panel shows only its lower part
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool right = (i & 1) != 0, top = (i & 2) != 0, front = (i & 4) != 0;
            float y = top ? topY : bottomY;
            float halfWidth = PylonWidth(y) / 2f - 0.10f;
            float surface = PylonDepth(y) / 2f;
            c[i] = V(x + (right ? halfWidth : -halfWidth), y, face * (front ? surface + 0.006f : surface - 0.02f));
        }
        float pictureHalf = PylonWidth(bottomY) / 2f - 0.10f;
        kit.Hexahedron(c, 0.004f, Rect.MinMaxRect(x - pictureHalf, bottomY, x + pictureHalf, pictureTopY));
    }

    // =====================================================================
    // 2. OBELISK: stepped base, pedestal, tapering shaft with a pyramid tip.
    // =====================================================================

    // The shaft narrows from 0.36 wide at its foot (y 0.66) to 0.235 at the top (y 2.40).
    private static float ShaftWidth(float y) => Mathf.Lerp(0.36f, 0.235f, (y - 0.66f) / 1.74f);

    private static void BuildObelisk()
    {
        var obelisk = new Landmark("RepairableObelisk");
        MeshKit blocks = obelisk.Scenery(templeStone);
        MeshKit granite = obelisk.Scenery(obeliskStone);

        // Stepped base of cut blocks. The front of the upper step is a loose stone.
        blocks.Box(V(0f, 0.05f, 0f), V(1.5f, 0.10f, 1.5f), 0.015f);
        blocks.Box(V(0f, 0.15f, -0.11f), V(1.24f, 0.10f, 1.02f), 0.015f);
        MeshKit step = NewShape(templeStone);
        step.Box(V(0f, 0.15f, 0.51f), V(1.24f, 0.10f, 0.22f), 0.015f);
        obelisk.Stone("Obelisk Base Step", step, templeStone);

        // Pedestal: base moulding, a cube-shaped "die", and a flared cornice.
        granite.Box(V(0f, 0.23f, 0f), V(0.92f, 0.06f, 0.92f), 0.012f);
        granite.Box(V(0f, 0.41f, 0f), V(0.80f, 0.30f, 0.80f), 0.012f);
        granite.Frustum(0f, 0f, 0.56f, 0.62f, 0.82f, 0.82f, 0.94f, 0.94f, 0.01f);
        granite.Box(V(0f, 0.64f, 0f), V(0.94f, 0.04f, 0.94f), 0.01f);

        // Engraved tablets: two loose ones on the front, one on each other side.
        MeshKit leftTablet = NewShape(obeliskStone);
        leftTablet.Box(V(-0.19f, 0.41f, 0.41f), V(0.30f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(-0.34f, 0.30f, -0.04f, 0.52f));
        obelisk.Stone("Left Engraved Tablet", leftTablet, tabletGlyphs);
        MeshKit rightTablet = NewShape(obeliskStone);
        rightTablet.Box(V(0.19f, 0.41f, 0.41f), V(0.30f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(0.04f, 0.30f, 0.34f, 0.52f));
        obelisk.Stone("Right Engraved Tablet", rightTablet, tabletGlyphs);
        MeshKit sideTablets = obelisk.Scenery(tabletGlyphs);
        for (int side = 1; side < 4; side++)
        {
            sideTablets.Placement = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * side, 0f));
            sideTablets.Box(V(0f, 0.41f, 0.41f), V(0.62f, 0.22f, 0.05f), 0.008f, Rect.MinMaxRect(-0.31f, 0.30f, 0.31f, 0.52f));
        }
        sideTablets.Placement = Matrix4x4.identity;

        // The shaft. Its top part and the pyramid tip ("pyramidion") are the loose crown stone.
        granite.Frustum(0f, 0f, 0.66f, 2.08f, ShaftWidth(0.66f), ShaftWidth(0.66f), ShaftWidth(2.08f), ShaftWidth(2.08f), 0.01f);
        MeshKit crown = NewShape(obeliskStone);
        crown.Frustum(0f, 0f, 2.08f, 2.40f, ShaftWidth(2.08f), ShaftWidth(2.08f), ShaftWidth(2.40f), ShaftWidth(2.40f), 0.01f);
        crown.Pyramid(V(0f, 2.40f, 0f), ShaftWidth(2.40f), ShaftWidth(2.40f), 0.20f);
        obelisk.Stone("Obelisk Crown", crown);

        // A column of hieroglyphs on every side. The front one is a loose stone.
        MeshKit face = NewShape(obeliskStone);
        AddObeliskPanel(face, Matrix4x4.identity);
        obelisk.Stone("Carved Face Stone", face, obeliskGlyphs);
        MeshKit glyphs = obelisk.Scenery(obeliskGlyphs);
        for (int side = 1; side < 4; side++)
            AddObeliskPanel(glyphs, Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * side, 0f)));

        obelisk.Rubble("Granite Chip", RubbleBlock(V(0.98f, 0f, 0.55f), 0.16f, 4));
        obelisk.Rubble("Broken Block", RubbleBlock(V(-0.95f, 0f, -0.25f), 0.13f, 5));
        obelisk.Save();
    }

    /// <summary>A thin carved panel on the sloping front of the shaft, turned by placement onto other sides.</summary>
    private static void AddObeliskPanel(MeshKit kit, Matrix4x4 placement)
    {
        const float bottomY = 0.95f, topY = 1.85f;
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool right = (i & 1) != 0, top = (i & 2) != 0, front = (i & 4) != 0;
            float y = top ? topY : bottomY;
            float halfWidth = ShaftWidth(y) / 2f - 0.045f;
            float surface = ShaftWidth(y) / 2f;
            c[i] = V(right ? halfWidth : -halfWidth, y, front ? surface + 0.008f : surface - 0.02f);
        }
        float pictureHalf = ShaftWidth(bottomY) / 2f - 0.045f;
        kit.Placement = placement;
        kit.Hexahedron(c, 0.004f, Rect.MinMaxRect(-pictureHalf, bottomY, pictureHalf, topY));
        kit.Placement = Matrix4x4.identity;
    }

    // =====================================================================
    // 3. ROMAN TRIUMPHAL ARCH: piers, a real stone arch, fluted columns, entablature, attic.
    // =====================================================================

    private const float SpringY = 1.02f;     // where the arch curve starts
    private const float ArchInner = 0.42f;   // radius of the opening
    private const float ArchOuter = 0.58f;   // outer radius of the arch stones
    private const float WallHalfDepth = 0.38f;

    private static void BuildRomanArch()
    {
        var arch = new Landmark("RepairableRomanGate");
        MeshKit stone = arch.Scenery(romanStone);
        MeshKit columns = arch.Scenery(columnStone);

        // Stepped platform.
        stone.Box(V(0f, 0.05f, 0f), V(2.70f, 0.10f, 1.30f), 0.015f);
        stone.Box(V(0f, 0.14f, 0f), V(2.56f, 0.08f, 1.16f), 0.012f);

        // Two piers with a base moulding, and an "impost" ledge where the arch starts.
        for (int s = -1; s <= 1; s += 2)
        {
            stone.Box(V(s * 0.785f, 0.23f, 0f), V(0.79f, 0.10f, 0.84f), 0.012f);
            stone.Box(V(s * 0.785f, 0.60f, 0f), V(0.73f, 0.84f, WallHalfDepth * 2f), 0.012f);
            stone.Box(V(s * 0.60f, 0.985f, 0f), V(0.40f, 0.07f, 0.80f), 0.008f);
            stone.Box(V(s * 0.975f, 1.34f, 0f), V(0.35f, 0.64f, WallHalfDepth * 2f), 0.012f);
        }

        // The arch: 9 wedge-shaped stones (voussoirs). The middle one is the keystone that locks the arch.
        for (int i = 0; i < 9; i++)
            if (i != 4) stone.Hexahedron(Voussoir(i * 20f, (i + 1) * 20f, ArchInner, ArchOuter, WallHalfDepth), 0.01f);
        MeshKit keystone = NewShape(romanStone);
        keystone.Hexahedron(Voussoir(80f, 100f, ArchInner - 0.02f, 0.68f, 0.43f), 0.012f);
        arch.Stone("Roman Arch Keystone", keystone);

        // The walls above the arch ("spandrels"), cut to follow the curve.
        const float wallHalfWidth = 0.80f, wallTopY = 1.66f;
        float corner = Mathf.Atan2(wallTopY - SpringY, wallHalfWidth) * Mathf.Rad2Deg;
        var cuts = new List<float> { 0f, 20f, 40f, 60f, 80f, 100f, 120f, 140f, 160f, 180f, corner, 180f - corner };
        cuts.Sort();
        for (int i = 0; i < cuts.Count - 1; i++)
        {
            var c = new Vector3[8];
            for (int k = 0; k < 8; k++)
            {
                bool second = (k & 1) != 0, outer = (k & 2) != 0, front = (k & 4) != 0;
                float angle = (second ? cuts[i + 1] : cuts[i]) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 point = outer ? WallEdge(direction, wallHalfWidth, wallTopY - SpringY) : direction * ArchOuter;
                c[k] = V(point.x, SpringY + point.y, front ? WallHalfDepth : -WallHalfDepth);
            }
            stone.Hexahedron(c, 0.006f);
        }

        // Fluted columns on the front and back of each pier. The front ones have loose stones.
        for (int s = -1; s <= 1; s += 2)
            for (int f = -1; f <= 1; f += 2)
            {
                Vector3 foot = V(s * 0.80f, 0f, f * 0.42f);
                bool isFront = f > 0;
                columns.Box(foot + V(0f, 0.22f, 0f), V(0.28f, 0.08f, 0.28f), 0.01f);  // square plinth
                columns.Cylinder(foot + V(0f, 0.26f, 0f), 0.125f, 0.115f, 0.06f, 32);  // round base
                AddColumnDrum(columns, foot, 0.32f, 0.75f);
                MeshKit middleDrum = isFront ? NewShape(columnStone) : columns;
                AddColumnDrum(middleDrum, foot, 0.75f, 1.15f);
                AddColumnDrum(columns, foot, 1.15f, 1.50f);
                MeshKit capital = isFront ? NewShape(columnStone) : columns;
                AddCapital(capital, foot);
                if (isFront)
                {
                    string side = s < 0 ? "Left" : "Right";
                    arch.Stone(side + " Column Stone", middleDrum, columnStone);
                    arch.Stone(side + " Capital Stone", capital, columnStone);
                }
            }

        // Entablature: architrave, frieze with a row of small "dentil" blocks, and a projecting cornice.
        stone.Box(V(0f, 1.71f, 0f), V(2.36f, 0.10f, 1.10f), 0.012f);
        stone.Box(V(0f, 1.82f, 0f), V(2.30f, 0.12f, 1.04f), 0.012f);
        for (int f = -1; f <= 1; f += 2)
            for (int i = 0; i <= 22; i++)
                stone.Box(V(-1.10f + i * 0.10f, 1.865f, f * 0.535f), V(0.045f, 0.03f, 0.03f), 0.004f);
        stone.Frustum(0f, 0f, 1.88f, 1.98f, 2.34f, 1.08f, 2.50f, 1.24f, 0.012f);
        stone.Box(V(0f, 2.00f, 0f), V(2.52f, 0.04f, 1.26f), 0.01f);

        // Attic on top, with a moulded frame for the inscription (the SPQR plaque appears when restored).
        stone.Box(V(0f, 2.22f, 0f), V(2.10f, 0.40f, 0.80f), 0.012f);
        for (int f = -1; f <= 1; f += 2)
        {
            float z = f * 0.405f;
            stone.Rod(V(-0.64f, 2.05f, z), V(0.64f, 2.05f, z), 0.016f, 8);
            stone.Rod(V(-0.64f, 2.39f, z), V(0.64f, 2.39f, z), 0.016f, 8);
            stone.Rod(V(-0.64f, 2.05f, z), V(-0.64f, 2.39f, z), 0.016f, 8);
            stone.Rod(V(0.64f, 2.05f, z), V(0.64f, 2.39f, z), 0.016f, 8);
        }
        stone.Frustum(0f, 0f, 2.42f, 2.48f, 2.10f, 0.80f, 2.20f, 0.90f, 0.01f);
        stone.Box(V(0f, 2.50f, 0f), V(2.22f, 0.04f, 0.92f), 0.008f);

        // A fallen column drum and a broken block.
        MeshKit drum = NewShape(crackedStone);
        drum.Placement = Matrix4x4.TRS(V(1.55f, 0.095f, 0.80f), Quaternion.Euler(0f, 30f, 90f), Vector3.one);
        drum.Cylinder(V(0f, -0.17f, 0f), 0.095f, 0.095f, 0.34f, 72, 24, 0.08f);
        drum.Placement = Matrix4x4.identity;
        arch.Rubble("Fallen Drum", drum);
        arch.Rubble("Broken Block", RubbleBlock(V(-1.55f, 0f, 0.72f), 0.18f, 7));
        arch.Save();
    }

    /// <summary>The 8 corners of one wedge stone of the arch, between two angles (0 = right, 180 = left).</summary>
    private static Vector3[] Voussoir(float fromAngle, float toAngle, float innerRadius, float outerRadius, float halfDepth)
    {
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool second = (i & 1) != 0, outer = (i & 2) != 0, front = (i & 4) != 0;
            float angle = (second ? toAngle : fromAngle) * Mathf.Deg2Rad;
            float radius = outer ? outerRadius : innerRadius;
            c[i] = V(Mathf.Cos(angle) * radius, SpringY + Mathf.Sin(angle) * radius, front ? halfDepth : -halfDepth);
        }
        return c;
    }

    /// <summary>Where a line from the arch's centre meets the side or the top of the wall around it.</summary>
    private static Vector2 WallEdge(Vector2 direction, float halfWidth, float height)
    {
        float toSide = Mathf.Abs(direction.x) > 0.0001f ? halfWidth / Mathf.Abs(direction.x) : float.MaxValue;
        float toTop = direction.y > 0.0001f ? height / direction.y : float.MaxValue;
        return direction * Mathf.Min(toSide, toTop);
    }

    // The column gets slightly thinner as it rises (like real Roman columns).
    private static float ColumnRadius(float y) => Mathf.Lerp(0.10f, 0.088f, (y - 0.32f) / 1.18f);

    private static void AddColumnDrum(MeshKit kit, Vector3 foot, float fromY, float toY)
    {
        kit.Cylinder(foot + V(0f, fromY, 0f), ColumnRadius(fromY), ColumnRadius(toY), toY - fromY, 120, 24, 0.08f);
    }

    private static void AddCapital(MeshKit kit, Vector3 foot)
    {
        kit.Cylinder(foot + V(0f, 1.50f, 0f), 0.096f, 0.096f, 0.025f, 32);           // neck ring
        kit.Cylinder(foot + V(0f, 1.525f, 0f), 0.09f, 0.13f, 0.095f, 64, 8, 0.18f);   // flared bell with leaf-like lobes
        kit.Box(foot + V(0f, 1.64f, 0f), V(0.30f, 0.04f, 0.30f), 0.008f);             // square top slab (abacus)
    }

    // =====================================================================
    // Shared helpers
    // =====================================================================

    /// <summary>A rough, uneven broken block lying on the ground.</summary>
    private static MeshKit RubbleBlock(Vector3 groundPoint, float size, int seed)
    {
        var random = new System.Random(seed);
        MeshKit kit = NewShape(crackedStone);
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool right = (i & 1) != 0, top = (i & 2) != 0, front = (i & 4) != 0;
            float jitterX = ((float)random.NextDouble() - 0.5f) * size * 0.3f;
            float jitterY = ((float)random.NextDouble() - 0.5f) * size * 0.3f;
            float jitterZ = ((float)random.NextDouble() - 0.5f) * size * 0.3f;
            c[i] = groundPoint + V((right ? 0.5f : -0.5f) * size + jitterX,
                                   top ? size * 0.55f + jitterY : 0f,
                                   (front ? 0.4f : -0.4f) * size + jitterZ);
        }
        kit.Hexahedron(c, size * 0.08f);
        return kit;
    }

    private static MeshKit NewShape(Material material)
    {
        return new MeshKit(textureRepeats.TryGetValue(material, out float repeats) ? repeats : 1f);
    }

    private static void SetUpMaterials()
    {
        AssetDatabase.Refresh(); // pick up newly downloaded textures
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

    private static Material StoneMaterial(string materialName, string texturePrefix, float repeatsPerUnit)
    {
        Material material = GetOrCreateMaterial(materialName);
        SetMaps(material, LoadTexture(texturePrefix + "_diff_1k.jpg", false, false),
                          LoadTexture(texturePrefix + "_nor_gl_1k.jpg", true, false),
                          LoadTexture(texturePrefix + "_ao_1k.jpg", false, false));
        textureRepeats[material] = repeatsPerUnit;
        return material;
    }

    private static Material PanelMaterial(string materialName, string picture)
    {
        Material material = GetOrCreateMaterial(materialName);
        SetMaps(material, LoadTexture(picture, false, true),
                          LoadTexture("PolyHaven/sandstone_blocks_04/sandstone_blocks_04_nor_gl_1k.jpg", true, false), null);
        textureRepeats[material] = 1f;
        return material;
    }

    private static Material GetOrCreateMaterial(string materialName)
    {
        string path = Folder + "Materials/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(LoadMaterial("Temple Weathered Sandstone")); // same URP Lit settings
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
        if (material.HasProperty("_MainTex")) { material.SetTexture("_MainTex", colour); material.SetTextureScale("_MainTex", Vector2.one); }
        material.SetTexture("_BumpMap", normalMap);
        material.SetFloat("_BumpScale", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_OcclusionMap", occlusion);
        material.SetFloat("_OcclusionStrength", 1f);
        if (occlusion != null) material.EnableKeyword("_OCCLUSIONMAP"); else material.DisableKeyword("_OCCLUSIONMAP");
        material.SetFloat("_Smoothness", 0.18f); // stone is matte
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
    }

    private static Texture2D LoadTexture(string file, bool isNormalMap, bool clamp)
    {
        string path = Folder + "Textures/" + file;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new System.Exception("Texture not found: " + path);
        TextureImporterType type = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        TextureWrapMode wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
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

    /// <summary>One landmark prefab being rebuilt: collects the scenery shapes per material, then saves it all.</summary>
    private class Landmark
    {
        private readonly GameObject root;
        private readonly RepairableStructure structure;
        private readonly string prefabPath, meshPath;
        private readonly Dictionary<Material, MeshKit> scenery = new Dictionary<Material, MeshKit>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private int stonesPlaced;

        public Landmark(string prefabName)
        {
            prefabPath = Folder + "Prefabs/" + prefabName + ".prefab";
            meshPath = Folder + "Models/" + prefabName + " Meshes.asset";
            root = PrefabUtility.LoadPrefabContents(prefabPath);
            structure = root.GetComponent<RepairableStructure>();
            structure.pieceRepairedMaterials = new Material[structure.repairPieces.Length];

            // Remove the old scenery, but keep the loose stones and their glowing gaps.
            var keep = new HashSet<Transform>(structure.repairPieces);
            keep.UnionWith(structure.targetSlots);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (!keep.Contains(child)) Object.DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>The shape that collects all fixed scenery made of one material.</summary>
        public MeshKit Scenery(Material material)
        {
            if (!scenery.TryGetValue(material, out MeshKit kit))
            {
                kit = NewShape(material);
                scenery[material] = kit;
            }
            return kit;
        }

        /// <summary>
        /// Gives a loose stone (and its glowing gap) a new shape. The gap sits exactly where the shape was built;
        /// the stone starts on the ground in front of the landmark. fittedMaterial is optional.
        /// </summary>
        public void Stone(string stoneName, MeshKit shape, Material fittedMaterial = null)
        {
            int index = System.Array.FindIndex(structure.repairPieces, piece => piece.name == "Loose Stone - " + stoneName);
            if (index < 0) throw new System.Exception("No stone called " + stoneName + " in " + root.name);

            Bounds bounds = shape.GetBounds();
            Mesh mesh = Keep(shape.ToMesh(stoneName, bounds.center, bounds.size));

            Transform gap = structure.targetSlots[index];
            gap.localPosition = bounds.center;
            gap.localRotation = Quaternion.identity;
            gap.localScale = bounds.size;
            gap.GetComponent<MeshFilter>().sharedMesh = mesh;
            Collider gapCollider = gap.GetComponent<Collider>();
            if (gapCollider != null) Object.DestroyImmediate(gapCollider); // gaps must not block taps on stones

            Transform piece = structure.repairPieces[index];
            piece.localScale = bounds.size;
            piece.localRotation = Quaternion.Euler(0f, stonesPlaced * 23 % 50 - 25, 0f);
            piece.localPosition = new Vector3(-1.1f + 0.55f * stonesPlaced, bounds.size.y / 2f, 1.7f);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = structure.damagedMaterial;
            BoxCollider box = piece.GetComponent<BoxCollider>();
            if (box != null) { box.center = Vector3.zero; box.size = Vector3.one; }

            // Stones are tapped and carried (PieceCarrier), so they need no physics body or old drag-and-grab scripts.
            foreach (MonoBehaviour leftover in piece.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(leftover);
            Rigidbody body = piece.GetComponent<Rigidbody>();
            if (body != null) Object.DestroyImmediate(body);

            structure.pieceRepairedMaterials[index] = fittedMaterial;
            stonesPlaced++;
        }

        /// <summary>A fallen block. Its name starts with "Rubble" so RestorationReveal clears it away.</summary>
        public void Rubble(string rubbleName, MeshKit shape)
        {
            AddPart("Rubble - " + rubbleName, Keep(shape.ToMesh("Rubble " + rubbleName)), crackedStone);
        }

        public void Save()
        {
            foreach (KeyValuePair<Material, MeshKit> pair in scenery)
                AddPart("Scenery - " + pair.Key.name, Keep(pair.Value.ToMesh(root.name + " " + pair.Key.name)), pair.Key);

            // A prefab can only use meshes saved as assets, so they all go into one file.
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(meshes[0], meshPath);
            for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], meshPath);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private void AddPart(string partName, Mesh mesh, Material material)
        {
            var part = new GameObject(partName, typeof(MeshFilter), typeof(MeshRenderer));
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
}
