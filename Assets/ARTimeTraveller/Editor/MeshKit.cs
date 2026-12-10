using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A small toolkit for building stone shapes out of flat faces: blocks with bevelled edges,
/// tapered blocks (for Egyptian walls), wedges (for Roman arches), round columns and pyramids.
/// Used only in the editor, by the landmark builders.
///
/// A mesh is just a list of corner points (vertices) and a list of triangles that join them.
/// Each method below adds the points and triangles for one shape.
///
/// Texture coordinates are worked out from real sizes, so the stone texture keeps the same
/// size on every block instead of being stretched.
/// </summary>
public class MeshKit
{
    private List<Vector3> vertices = new List<Vector3>();
    private List<Vector3> normals = new List<Vector3>();
    private List<Vector2> uvs = new List<Vector2>();
    private List<int> triangles = new List<int>();
    private float texturesPerUnit;

    /// <summary>Moves and turns every shape added after it is set (for example to copy a panel onto each side).</summary>
    public Matrix4x4 Placement = Matrix4x4.identity;

    /// <param name="texturesPerUnit">How many times the texture repeats per unit of size.</param>
    public MeshKit(float texturesPerUnit)
    {
        this.texturesPerUnit = texturesPerUnit;
    }

    // ---------- The 8 corners of a block ----------
    // A block's corners are numbered 0 to 7. Each number says which side the corner is on:
    //   corners 1, 3, 5, 7 are on the right;  4, 5, 6, 7 are at the front;  2, 3, 6, 7 are at the top.

    public static bool IsRight(int corner) { return corner == 1 || corner == 3 || corner == 5 || corner == 7; }
    public static bool IsTop(int corner) { return corner == 2 || corner == 3 || corner == 6 || corner == 7; }
    public static bool IsFront(int corner) { return corner >= 4; }

    // The 6 faces of a block, each listed by its 4 corner numbers.
    private static int[,] faceCorners =
    {
        { 0, 2, 6, 4 },  // left
        { 1, 5, 7, 3 },  // right
        { 0, 4, 5, 1 },  // bottom
        { 2, 3, 7, 6 },  // top
        { 0, 1, 3, 2 },  // back
        { 4, 6, 7, 5 },  // front
    };

    // The 12 edges of a block, each listed by its 2 corner numbers.
    private static int[,] edgeCorners =
    {
        { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 },
        { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 },
    };

    // ---------- Shapes ----------

    /// <summary>A block with bevelled edges.</summary>
    public void Box(Vector3 centre, Vector3 size, float bevel)
    {
        Box(centre, size, bevel, Rect.zero);
    }

    /// <summary>A block whose front and back show one copy of a picture (a carved panel) over the area panelArea.</summary>
    public void Box(Vector3 centre, Vector3 size, float bevel, Rect panelArea)
    {
        Frustum(centre.x, centre.z, centre.y - size.y / 2f, centre.y + size.y / 2f, size.x, size.z, size.x, size.z, bevel, panelArea);
    }

    /// <summary>A block that is a different size at the bottom and the top (sloping walls, flared cornices).</summary>
    public void Frustum(float x, float z, float bottomY, float topY, float bottomWidth, float bottomDepth, float topWidth, float topDepth, float bevel)
    {
        Frustum(x, z, bottomY, topY, bottomWidth, bottomDepth, topWidth, topDepth, bevel, Rect.zero);
    }

    private void Frustum(float x, float z, float bottomY, float topY, float bottomWidth, float bottomDepth, float topWidth, float topDepth, float bevel, Rect panelArea)
    {
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float width = bottomWidth;
            float depth = bottomDepth;
            float y = bottomY;
            if (IsTop(i))
            {
                width = topWidth;
                depth = topDepth;
                y = topY;
            }
            float halfX = width / 2f;
            float halfZ = depth / 2f;
            if (!IsRight(i)) halfX = -halfX;
            if (!IsFront(i)) halfZ = -halfZ;
            corners[i] = new Vector3(x + halfX, y, z + halfZ);
        }
        Hexahedron(corners, bevel, panelArea);
    }

    /// <summary>Any six-sided block from its 8 corners (see the corner numbers above), with bevelled edges.</summary>
    public void Hexahedron(Vector3[] corners, float bevel)
    {
        Hexahedron(corners, bevel, Rect.zero);
    }

    /// <summary>
    /// Any six-sided block from its 8 corners, with bevelled edges (cut at an angle so they catch the light like real cut stone).
    /// panelArea: for carved panels, the area (x and y) that one copy of the picture covers on the front and back.
    /// Pass Rect.zero for a plain stone block.
    /// </summary>
    public void Hexahedron(Vector3[] corners, float bevel, Rect panelArea)
    {
        Vector3 middle = Vector3.zero;
        foreach (Vector3 corner in corners) middle += corner / 8f;

        // Keep the bevel small compared with the block's shortest edge.
        float shortestEdge = float.MaxValue;
        for (int e = 0; e < 12; e++)
        {
            float length = Vector3.Distance(corners[edgeCorners[e, 0]], corners[edgeCorners[e, 1]]);
            shortestEdge = Mathf.Min(shortestEdge, length);
        }
        bevel = Mathf.Min(bevel, shortestEdge * 0.25f);

        // Step 1: each face is shrunk a little towards its middle.
        // shrunk[face, corner] = where that corner ends up on that face.
        Vector3[,] shrunk = new Vector3[6, 8];
        for (int f = 0; f < 6; f++)
        {
            Vector3[] face = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                Vector3 here = corners[faceCorners[f, k]];
                Vector3 next = corners[faceCorners[f, (k + 1) % 4]];
                Vector3 previous = corners[faceCorners[f, (k + 3) % 4]];
                face[k] = here + (next - here).normalized * bevel + (previous - here).normalized * bevel;
                shrunk[f, faceCorners[f, k]] = face[k];
            }
            bool isPanelFace = panelArea.width > 0f && (f == 4 || f == 5); // the back and front faces
            Polygon(face, middle, isPanelFace, panelArea);
        }
        if (bevel <= 0.0001f) return;

        // Step 2: the gaps between the shrunk faces become the bevelled edges (4 points each)...
        for (int e = 0; e < 12; e++)
        {
            int a = edgeCorners[e, 0];
            int b = edgeCorners[e, 1];
            List<int> faces = FacesTouching(a, b);
            Vector3[] strip = { shrunk[faces[0], a], shrunk[faces[0], b], shrunk[faces[1], b], shrunk[faces[1], a] };
            Polygon(strip, middle, false, Rect.zero);
        }
        // ...and the little triangles at the corners (3 faces meet at each corner).
        for (int c = 0; c < 8; c++)
        {
            List<int> faces = FacesTouching(c, c);
            Vector3[] cornerCut = { shrunk[faces[0], c], shrunk[faces[1], c], shrunk[faces[2], c] };
            Polygon(cornerCut, middle, false, Rect.zero);
        }
    }

    /// <summary>A four-sided pyramid standing on its base.</summary>
    public void Pyramid(Vector3 baseCentre, float width, float depth, float height)
    {
        Vector3 tip = baseCentre + Vector3.up * height;
        Vector3[] floor =
        {
            baseCentre + new Vector3(-width / 2f, 0f, -depth / 2f),
            baseCentre + new Vector3(width / 2f, 0f, -depth / 2f),
            baseCentre + new Vector3(width / 2f, 0f, depth / 2f),
            baseCentre + new Vector3(-width / 2f, 0f, depth / 2f),
        };
        Vector3 middle = baseCentre + Vector3.up * height * 0.25f;
        for (int i = 0; i < 4; i++)
        {
            Vector3[] side = { floor[i], floor[(i + 1) % 4], tip };
            Polygon(side, middle, false, Rect.zero);
        }
        Polygon(floor, middle, false, Rect.zero);
    }

    /// <summary>A round column standing on the floor.</summary>
    public void Cylinder(Vector3 baseCentre, float bottomRadius, float topRadius, float height, int segments)
    {
        Cylinder(baseCentre, bottomRadius, topRadius, height, segments, 0, 0f);
    }

    /// <summary>A round column with flutes (the vertical grooves of Roman columns). fluteDepth 0.08 = grooves 8% deep.</summary>
    public void Cylinder(Vector3 baseCentre, float bottomRadius, float topRadius, float height, int segments, int flutes, float fluteDepth)
    {
        AddCylinder(Matrix4x4.Translate(baseCentre), bottomRadius, topRadius, height, segments, flutes, fluteDepth);
    }

    /// <summary>A thin round rod from point a to point b (used for the rounded mouldings).</summary>
    public void Rod(Vector3 a, Vector3 b, float radius, int segments)
    {
        Matrix4x4 place = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
        AddCylinder(place, radius, radius, Vector3.Distance(a, b), segments, 0, 0f);
    }

    /// <summary>Builds a cylinder standing upright, then moves it into position with "place".</summary>
    private void AddCylinder(Matrix4x4 place, float bottomRadius, float topRadius, float height, int segments, int flutes, float fluteDepth)
    {
        // The side: two rings of points (bottom and top) joined by triangles.
        int start = vertices.Count;
        for (int ring = 0; ring < 2; ring++)
        {
            float radius = bottomRadius;
            if (ring == 1) radius = topRadius;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 outwards = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 around = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));

                // Flutes push the surface inwards in a wave; the normal leans with the wave so the grooves are shaded.
                float groove = 0f;
                float slope = 0f;
                if (flutes > 0)
                {
                    groove = fluteDepth * 0.5f * (1f - Mathf.Cos(flutes * angle));
                    slope = -fluteDepth * 0.5f * flutes * Mathf.Sin(flutes * angle);
                }
                Vector3 point = outwards * radius * (1f - groove) + Vector3.up * height * ring;
                Vector3 normal = (outwards - around * slope).normalized;

                vertices.Add(Placement.MultiplyPoint3x4(place.MultiplyPoint3x4(point)));
                normals.Add(Placement.MultiplyVector(place.MultiplyVector(normal)).normalized);
                uvs.Add(new Vector2(angle * radius, point.y) * texturesPerUnit);
            }
        }
        for (int i = 0; i < segments; i++)
        {
            int bottomLeft = start + i;
            int bottomRight = start + i + 1;
            int topLeft = start + segments + 1 + i;
            int topRight = topLeft + 1;
            triangles.Add(bottomLeft); triangles.Add(topLeft); triangles.Add(bottomRight);
            triangles.Add(bottomRight); triangles.Add(topLeft); triangles.Add(topRight);
        }

        // Flat round caps on both ends.
        Vector3 middle = place.MultiplyPoint3x4(Vector3.up * height * 0.5f);
        for (int ring = 0; ring < 2; ring++)
        {
            float radius = bottomRadius;
            if (ring == 1) radius = topRadius;
            Vector3[] cap = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                cap[i] = place.MultiplyPoint3x4(new Vector3(Mathf.Cos(angle) * radius, height * ring, Mathf.Sin(angle) * radius));
            }
            Polygon(cap, middle, false, Rect.zero);
        }
    }

    // ---------- Faces ----------

    /// <summary>
    /// Adds one flat face, turned to face away from insidePoint (the middle of the shape).
    /// If isPanel is true, one copy of the picture is stretched over panelArea (carved panels);
    /// otherwise the texture repeats at its real size.
    /// </summary>
    private void Polygon(Vector3[] points, Vector3 insidePoint, bool isPanel, Rect panelArea)
    {
        Vector3 centre = Vector3.zero;
        foreach (Vector3 p in points) centre += p / points.Length;

        // The face's normal is the direction it faces, found with a cross product.
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < points.Length - 1; i++)
            normal += Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]);
        if (normal.sqrMagnitude < 1e-12f) return; // a squashed face, nothing to draw
        normal.Normalize();

        // If it points inwards, turn it around (and wind the triangles the other way).
        bool flip = Vector3.Dot(normal, centre - insidePoint) < 0f;
        if (flip) normal = -normal;

        int start = vertices.Count;
        foreach (Vector3 p in points)
        {
            vertices.Add(Placement.MultiplyPoint3x4(p));
            normals.Add(Placement.MultiplyVector(normal).normalized);
            if (isPanel) uvs.Add(PanelUv(p, panelArea, normal));
            else uvs.Add(StoneUv(p, normal));
        }
        for (int i = 1; i < points.Length - 1; i++)
        {
            triangles.Add(start);
            if (flip)
            {
                triangles.Add(start + i + 1);
                triangles.Add(start + i);
            }
            else
            {
                triangles.Add(start + i);
                triangles.Add(start + i + 1);
            }
        }
    }

    /// <summary>Texture position for stone: "projected" from the side the face mostly points to.</summary>
    private Vector2 StoneUv(Vector3 p, Vector3 normal)
    {
        float x = Mathf.Abs(normal.x);
        float y = Mathf.Abs(normal.y);
        float z = Mathf.Abs(normal.z);
        Vector2 uv;
        if (x >= y && x >= z) uv = new Vector2(p.z, p.y);   // faces left or right
        else if (y >= z) uv = new Vector2(p.x, p.z);        // faces up or down
        else uv = new Vector2(p.x, p.y);                    // faces front or back
        return uv * texturesPerUnit;
    }

    /// <summary>Texture position for a carved panel: 0 to 1 across panelArea.</summary>
    private static Vector2 PanelUv(Vector3 p, Rect panelArea, Vector3 normal)
    {
        float u = (p.x - panelArea.xMin) / panelArea.width;
        if (normal.z < 0f) u = 1f - u; // so the picture on the back is not mirrored
        float v = (p.y - panelArea.yMin) / panelArea.height;
        return new Vector2(u, v);
    }

    /// <summary>The faces (0 to 5) that contain both corner a and corner b.</summary>
    private static List<int> FacesTouching(int a, int b)
    {
        List<int> result = new List<int>();
        for (int f = 0; f < 6; f++)
        {
            bool hasA = false;
            bool hasB = false;
            for (int k = 0; k < 4; k++)
            {
                if (faceCorners[f, k] == a) hasA = true;
                if (faceCorners[f, k] == b) hasB = true;
            }
            if (hasA && hasB) result.Add(f);
        }
        return result;
    }

    // ---------- Output ----------

    /// <summary>The box that holds everything built so far.</summary>
    public Bounds GetBounds()
    {
        Bounds bounds = new Bounds(vertices[0], Vector3.zero);
        foreach (Vector3 v in vertices) bounds.Encapsulate(v);
        return bounds;
    }

    /// <summary>Makes the finished mesh for scenery (kept at its real size).</summary>
    public Mesh ToMesh(string meshName)
    {
        return ToMesh(meshName, Vector3.zero, Vector3.one);
    }

    /// <summary>
    /// Makes the finished mesh. For a loose stone, pass its centre and size: the mesh is shrunk to a
    /// 1 x 1 x 1 box and the stone's Transform scale gives it its real size (the game relies on that).
    /// </summary>
    public Mesh ToMesh(string meshName, Vector3 centre, Vector3 size)
    {
        Vector3[] unitVertices = new Vector3[vertices.Count];
        Vector3[] unitNormals = new Vector3[normals.Count];
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 v = vertices[i] - centre;
            unitVertices[i] = new Vector3(v.x / size.x, v.y / size.y, v.z / size.z);
            unitNormals[i] = Vector3.Scale(normals[i], size).normalized; // keeps the lighting right after scaling
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        if (unitVertices.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; // big meshes need bigger numbers
        mesh.vertices = unitVertices;
        mesh.normals = unitNormals;
        mesh.uv = uvs.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents(); // needed for the normal maps
        return mesh;
    }
}
