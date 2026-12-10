using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A small toolkit for building stone shapes out of flat faces: blocks with bevelled edges,
/// tapered blocks (for Egyptian walls), wedges (for Roman arches), fluted columns and pyramids.
///
/// Texture coordinates are "box projected" in real units, so the stone texture keeps the same
/// size on every block instead of being stretched. Used only in the editor by LandmarkBuilder.
/// </summary>
public class MeshKit
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int> triangles = new List<int>();
    private readonly float texturesPerUnit;

    /// <param name="texturesPerUnit">How many times the texture repeats per unit of size.</param>
    public MeshKit(float texturesPerUnit) { this.texturesPerUnit = texturesPerUnit; }

    public bool IsEmpty => vertices.Count == 0;

    /// <summary>Moves/turns every shape added after it is set (for example to copy a panel onto each side). Textures are worked out before the move.</summary>
    public Matrix4x4 Placement = Matrix4x4.identity;

    /// <summary>The box that holds everything built so far.</summary>
    public Bounds GetBounds()
    {
        var bounds = new Bounds(vertices[0], Vector3.zero);
        foreach (Vector3 v in vertices) bounds.Encapsulate(v);
        return bounds;
    }

    // ---------- Basic shapes ----------

    /// <summary>A block with bevelled edges.</summary>
    public void Box(Vector3 centre, Vector3 size, float bevel, Rect? panelTexture = null)
    {
        Frustum(centre.x, centre.z, centre.y - size.y / 2f, centre.y + size.y / 2f, size.x, size.z, size.x, size.z, bevel, panelTexture);
    }

    /// <summary>A block that is a different size at the bottom and the top (sloping walls, flared cornices).</summary>
    public void Frustum(float x, float z, float bottomY, float topY, float bottomWidth, float bottomDepth, float topWidth, float topDepth, float bevel, Rect? panelTexture = null)
    {
        Vector3[] corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool right = (i & 1) != 0, top = (i & 2) != 0, front = (i & 4) != 0;
            float width = top ? topWidth : bottomWidth;
            float depth = top ? topDepth : bottomDepth;
            corners[i] = new Vector3(x + (right ? width : -width) / 2f, top ? topY : bottomY, z + (front ? depth : -depth) / 2f);
        }
        Hexahedron(corners, bevel, panelTexture);
    }

    /// <summary>
    /// Any six-sided block from its 8 corners. Corner number = right(1) + top(2) + front(4).
    /// The edges are bevelled (cut at an angle) so they catch the light like real cut stone.
    /// panelTexture: for carved panels, the area (x and y) that one copy of the picture covers on the front and back.
    /// </summary>
    public void Hexahedron(Vector3[] c, float bevel, Rect? panelTexture = null)
    {
        int[][] faces =
        {
            new[] { 0, 2, 6, 4 }, new[] { 1, 5, 7, 3 }, // left, right
            new[] { 0, 4, 5, 1 }, new[] { 2, 3, 7, 6 }, // bottom, top
            new[] { 0, 1, 3, 2 }, new[] { 4, 6, 7, 5 }, // back, front
        };
        Vector3 middle = Vector3.zero;
        foreach (Vector3 corner in c) middle += corner / 8f;

        // Keep the bevel small compared with the block.
        float shortestEdge = float.MaxValue;
        foreach (int[] face in faces)
            for (int k = 0; k < 4; k++)
                shortestEdge = Mathf.Min(shortestEdge, Vector3.Distance(c[face[k]], c[face[(k + 1) % 4]]));
        bevel = Mathf.Min(bevel, shortestEdge * 0.25f);

        // Each face is shrunk a little; the gaps become the bevelled edges and corners.
        var inset = new Dictionary<(int face, int corner), Vector3>();
        for (int f = 0; f < 6; f++)
        {
            Vector3[] polygon = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                Vector3 here = c[faces[f][k]];
                Vector3 next = c[faces[f][(k + 1) % 4]];
                Vector3 previous = c[faces[f][(k + 3) % 4]];
                polygon[k] = here + (next - here).normalized * bevel + (previous - here).normalized * bevel;
                inset[(f, faces[f][k])] = polygon[k];
            }
            bool isPanelFace = panelTexture.HasValue && (f == 4 || f == 5);
            Polygon(polygon, middle, isPanelFace ? panelTexture : null);
        }
        if (bevel <= 0.0001f) return;

        int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
        for (int e = 0; e < 12; e++)
        {
            int a = edges[e, 0], b = edges[e, 1];
            List<int> shared = FacesWith(faces, a, b);
            Polygon(new[] { inset[(shared[0], a)], inset[(shared[0], b)], inset[(shared[1], b)], inset[(shared[1], a)] }, middle, null);
        }
        for (int corner = 0; corner < 8; corner++)
        {
            List<int> touching = FacesWith(faces, corner, corner);
            Polygon(new[] { inset[(touching[0], corner)], inset[(touching[1], corner)], inset[(touching[2], corner)] }, middle, null);
        }
    }

    /// <summary>A four-sided pyramid standing on its base.</summary>
    public void Pyramid(Vector3 baseCentre, float width, float depth, float height)
    {
        Vector3 apex = baseCentre + Vector3.up * height;
        Vector3[] b =
        {
            baseCentre + new Vector3(-width / 2f, 0f, -depth / 2f), baseCentre + new Vector3(width / 2f, 0f, -depth / 2f),
            baseCentre + new Vector3(width / 2f, 0f, depth / 2f), baseCentre + new Vector3(-width / 2f, 0f, depth / 2f),
        };
        Vector3 middle = baseCentre + Vector3.up * height * 0.25f;
        for (int i = 0; i < 4; i++) Polygon(new[] { b[i], b[(i + 1) % 4], apex }, middle, null);
        Polygon(b, middle, null);
    }

    /// <summary>
    /// A round column (or drum) standing on the floor. Flutes are the vertical grooves of Roman columns.
    /// </summary>
    public void Cylinder(Vector3 baseCentre, float bottomRadius, float topRadius, float height, int segments, int flutes = 0, float fluteDepth = 0f)
    {
        Cylinder(Matrix4x4.Translate(baseCentre), bottomRadius, topRadius, height, segments, flutes, fluteDepth);
    }

    /// <summary>A thin round rod from point a to point b (flag poles, mouldings, scrolls).</summary>
    public void Rod(Vector3 a, Vector3 b, float radius, int segments = 10)
    {
        Matrix4x4 place = Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
        Cylinder(place, radius, radius, Vector3.Distance(a, b), segments, 0, 0f);
    }

    private void Cylinder(Matrix4x4 place, float bottomRadius, float topRadius, float height, int segments, int flutes, float fluteDepth)
    {
        int start = vertices.Count;
        for (int ring = 0; ring < 2; ring++)
        {
            float radius = ring == 0 ? bottomRadius : topRadius;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float groove = flutes > 0 ? fluteDepth * 0.5f * (1f - Mathf.Cos(flutes * angle)) : 0f;
                Vector3 local = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius * (1f - groove) + Vector3.up * height * ring;

                // The normal leans with the grooves so the flutes are shaded.
                float slope = flutes > 0 ? -fluteDepth * 0.5f * flutes * Mathf.Sin(flutes * angle) : 0f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 normal = (radial - tangent * slope).normalized;

                vertices.Add(Placement.MultiplyPoint3x4(place.MultiplyPoint3x4(local)));
                normals.Add(Placement.MultiplyVector(place.MultiplyVector(normal)).normalized);
                uvs.Add(new Vector2(angle * radius, local.y) * texturesPerUnit);
            }
        }
        for (int i = 0; i < segments; i++)
        {
            int a = start + i, b = start + i + 1, c = start + segments + 1 + i, d = c + 1;
            triangles.AddRange(new[] { a, c, b, b, c, d });
        }
        // Flat caps on both ends (worked out unmoved; Polygon applies Placement).
        Vector3 middle = place.MultiplyPoint3x4(Vector3.up * height * 0.5f);
        for (int ring = 0; ring < 2; ring++)
        {
            float radius = ring == 0 ? bottomRadius : topRadius;
            Vector3[] cap = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                cap[i] = place.MultiplyPoint3x4(new Vector3(Mathf.Cos(angle) * radius, height * ring, Mathf.Sin(angle) * radius));
            }
            Polygon(cap, middle, null);
        }
    }

    // ---------- Faces ----------

    /// <summary>
    /// Adds one flat face. It is turned to face away from <paramref name="insidePoint"/>.
    /// With fitRect the texture is stretched once over the face (for carved panels); otherwise it is box projected.
    /// </summary>
    public void Polygon(Vector3[] points, Vector3 insidePoint, Rect? fitRect)
    {
        Vector3 centre = Vector3.zero;
        foreach (Vector3 p in points) centre += p / points.Length;
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < points.Length - 1; i++) normal += Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]);
        if (normal.sqrMagnitude < 1e-12f) return; // a squashed face, nothing to draw
        normal.Normalize();
        bool flip = Vector3.Dot(normal, centre - insidePoint) < 0f;
        if (flip) normal = -normal;

        int start = vertices.Count;
        foreach (Vector3 p in points)
        {
            vertices.Add(Placement.MultiplyPoint3x4(p));
            normals.Add(Placement.MultiplyVector(normal).normalized);
            uvs.Add(fitRect.HasValue ? FitUv(p, fitRect.Value, normal) : BoxUv(p, normal));
        }
        for (int i = 1; i < points.Length - 1; i++)
        {
            if (flip) triangles.AddRange(new[] { start, start + i + 1, start + i });
            else triangles.AddRange(new[] { start, start + i, start + i + 1 });
        }
    }

    private Vector2 BoxUv(Vector3 p, Vector3 normal)
    {
        Vector3 n = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
        Vector2 uv = n.x >= n.y && n.x >= n.z ? new Vector2(p.z, p.y) : (n.y >= n.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
        return uv * texturesPerUnit;
    }

    private static Vector2 FitUv(Vector3 p, Rect rect, Vector3 normal)
    {
        float u = (p.x - rect.xMin) / rect.width;
        if (normal.z < 0f) u = 1f - u; // the back of a panel is not mirrored
        return new Vector2(u, (p.y - rect.yMin) / rect.height);
    }

    private static List<int> FacesWith(int[][] faces, int a, int b)
    {
        var result = new List<int>();
        for (int f = 0; f < faces.Length; f++)
            if (System.Array.IndexOf(faces[f], a) >= 0 && System.Array.IndexOf(faces[f], b) >= 0) result.Add(f);
        return result;
    }

    // ---------- Output ----------

    /// <summary>
    /// Makes the finished mesh. For a loose stone, pass its centre and size: the mesh is shrunk to a
    /// 1 x 1 x 1 box and the stone's Transform scale gives it its real size (the game relies on that).
    /// </summary>
    public Mesh ToMesh(string meshName, Vector3 centre, Vector3 size)
    {
        var mesh = new Mesh { name = meshName };
        var unitVertices = new Vector3[vertices.Count];
        var unitNormals = new Vector3[normals.Count];
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 v = vertices[i] - centre;
            unitVertices[i] = new Vector3(v.x / size.x, v.y / size.y, v.z / size.z);
            unitNormals[i] = Vector3.Scale(normals[i], size).normalized; // keeps lighting right after scaling
        }
        if (unitVertices.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = unitVertices;
        mesh.normals = unitNormals;
        mesh.uv = uvs.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents(); // needed for the normal maps
        return mesh;
    }

    public Mesh ToMesh(string meshName) => ToMesh(meshName, Vector3.zero, Vector3.one);
}
