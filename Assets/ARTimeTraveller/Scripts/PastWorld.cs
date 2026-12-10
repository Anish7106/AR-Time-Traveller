using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The scenery that appears after you walk through the portal: a patch of ground from that era
/// under the landmark, a few props behind it (palm trees, pyramids, Roman columns...) and
/// floating dust. It stays small so the real room is still visible and safe to walk in.
/// </summary>
public class PastWorld : MonoBehaviour
{
    private static readonly Color Sand = new Color32(222, 190, 135, 255);
    private static readonly Color Paving = new Color32(150, 140, 128, 255);
    private static readonly Color PalmGreen = new Color32(74, 128, 60, 255);
    private static readonly Color CypressGreen = new Color32(40, 82, 48, 255);
    private static readonly Color Trunk = new Color32(110, 78, 50, 255);

    private GameObject scenery;
    private Transform[] motes;
    private Vector3[] moteStarts;
    private readonly List<Object> createdAssets = new List<Object>();

    public static PastWorld Create()
    {
        return new GameObject("Past World").AddComponent<PastWorld>();
    }

    /// <summary>Builds the scenery for one era around a landmark. The landmark faces +Z, so props go behind it (-Z).</summary>
    public void Show(LandmarkInfo info, Transform landmark, Material stone)
    {
        Clear();
        scenery = new GameObject("Era Scenery - " + info.Name);
        scenery.transform.SetPositionAndRotation(landmark.position, landmark.rotation);

        Material sand = Solid(stone, Sand);
        switch (info.Ornament)
        {
            case RevealOrnament.WingedSunDisc: // New Kingdom temple: palms and dunes
                Ground(sand);
                Palm(-0.95f, -0.6f, 1f, sand);
                Palm(1.0f, -0.55f, 0.85f, sand);
                Dune(-1.25f, -1.3f, 0.9f, 0.6f, sand);
                Dune(1.3f, -1.2f, 0.7f, 0.5f, sand);
                break;

            case RevealOrnament.GoldenCapstone: // Obelisk: pyramids on the horizon
                Ground(sand);
                Palm(-0.85f, -0.7f, 0.9f, sand);
                Pyramid(1.0f, -1.4f, 0.7f, 0.5f, sand);
                Pyramid(1.65f, -1.85f, 0.5f, 0.35f, sand);
                Dune(-1.3f, -1.2f, 0.8f, 0.5f, sand);
                break;

            case RevealOrnament.RomanInscription: // Roman road: paving, columns, cypress trees
                Ground(Solid(stone, Paving));
                Column(-0.95f, -0.45f, stone);
                Column(0.95f, -0.45f, stone);
                Cypress(-1.25f, -1.0f);
                Cypress(1.25f, -1.0f);
                break;
        }

        CreateDust(Color.Lerp(Sand, Color.white, 0.4f));
        StartCoroutine(GrowIn());
    }

    public void Clear()
    {
        StopAllCoroutines();
        if (scenery != null) Destroy(scenery);
        scenery = null;
        motes = null;
        foreach (Object asset in createdAssets)
            if (asset != null) Destroy(asset);
        createdAssets.Clear();
    }

    private void OnDestroy() { Clear(); }

    private void Update()
    {
        if (motes == null) return;
        // Dust floats slowly in the air around the landmark.
        for (int i = 0; i < motes.Length; i++)
        {
            float t = Time.time;
            motes[i].localPosition = moteStarts[i] + new Vector3(Mathf.Sin(t * 0.5f + i) * 0.08f, Mathf.Sin(t * 0.7f + i * 1.3f) * 0.05f, Mathf.Cos(t * 0.4f + i) * 0.08f);
            motes[i].Rotate(30f * Time.deltaTime, 50f * Time.deltaTime, 0f);
        }
    }

    /// <summary>Every prop grows from nothing, one after another.</summary>
    private IEnumerator GrowIn()
    {
        Transform root = scenery.transform;
        int count = root.childCount;
        Vector3[] targetScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            targetScales[i] = root.GetChild(i).localScale;
            root.GetChild(i).localScale = Vector3.zero;
        }

        float time = 0f;
        while (time < 1.2f)
        {
            time += Time.deltaTime;
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.SmoothStep(0f, 1f, (time - i * 0.02f) / 0.6f);
                root.GetChild(i).localScale = targetScales[i] * t;
            }
            yield return null;
        }
        for (int i = 0; i < count; i++) root.GetChild(i).localScale = targetScales[i];
    }

    // ---------- Props made from simple shapes ----------

    private void Ground(Material material)
    {
        Part(PrimitiveType.Cylinder, "Era Ground", new Vector3(0f, 0.003f, 0f), new Vector3(1.7f, 0.003f, 1.7f), material);
    }

    private void Palm(float x, float z, float size, Material sand)
    {
        Material trunk = Solid(sand, Trunk);
        Material leaves = Solid(sand, PalmGreen);
        float height = 0.8f * size;
        Part(PrimitiveType.Cylinder, "Palm Trunk", new Vector3(x, height / 2f, z), new Vector3(0.05f * size, height / 2f, 0.05f * size), trunk);
        Vector3 top = new Vector3(x, height, z);
        for (int k = 0; k < 5; k++)
        {
            Quaternion droop = Quaternion.Euler(25f, k * 72f, 0f); // leaves spread out and droop down
            Transform leaf = Part(PrimitiveType.Cube, "Palm Leaf", top + droop * Vector3.forward * 0.17f * size, new Vector3(0.08f, 0.012f, 0.38f) * size, leaves);
            leaf.localRotation = droop;
        }
    }

    private void Dune(float x, float z, float width, float depth, Material sand)
    {
        Part(PrimitiveType.Sphere, "Sand Dune", new Vector3(x, 0f, z), new Vector3(width, 0.16f, depth), sand);
    }

    private void Pyramid(float x, float z, float baseSize, float height, Material sand)
    {
        GameObject pyramid = new GameObject("Distant Pyramid", typeof(MeshFilter), typeof(MeshRenderer));
        pyramid.transform.SetParent(scenery.transform, false);
        pyramid.transform.localPosition = new Vector3(x, 0f, z);
        pyramid.transform.localScale = new Vector3(baseSize, height, baseSize);
        Mesh mesh = RestorationReveal.CreatePyramidMesh();
        createdAssets.Add(mesh);
        pyramid.GetComponent<MeshFilter>().sharedMesh = mesh;
        pyramid.GetComponent<MeshRenderer>().sharedMaterial = sand;
    }

    private void Column(float x, float z, Material stone)
    {
        Part(PrimitiveType.Cube, "Column Base", new Vector3(x, 0.025f, z), new Vector3(0.2f, 0.05f, 0.2f), stone);
        Part(PrimitiveType.Cylinder, "Column Shaft", new Vector3(x, 0.47f, z), new Vector3(0.13f, 0.42f, 0.13f), stone);
        Part(PrimitiveType.Cube, "Column Capital", new Vector3(x, 0.92f, z), new Vector3(0.21f, 0.06f, 0.21f), stone);
    }

    private void Cypress(float x, float z)
    {
        Material green = Solid(null, CypressGreen);
        Part(PrimitiveType.Sphere, "Cypress Tree", new Vector3(x, 0.4f, z), new Vector3(0.2f, 0.75f, 0.2f), green);
    }

    private void CreateDust(Color colour)
    {
        Material dust = Solid(null, colour);
        motes = new Transform[14];
        moteStarts = new Vector3[motes.Length];
        for (int i = 0; i < motes.Length; i++)
        {
            Vector3 offset = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0.3f, 1.2f);
            moteStarts[i] = new Vector3(offset.x, Random.Range(0.15f, 1.1f), offset.z);
            motes[i] = Part(PrimitiveType.Cube, "Dust", moteStarts[i], Vector3.one * 0.012f, dust);
        }
    }

    private Transform Part(PrimitiveType shape, string partName, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Destroy(part.GetComponent<Collider>()); // scenery must never block taps on the stones
        part.transform.SetParent(scenery.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return part.transform;
    }

    private Material lastSource;

    /// <summary>Makes (and remembers, for clean-up) a plain material in one colour.</summary>
    private Material Solid(Material source, Color colour)
    {
        if (source != null) lastSource = source;
        Material material = MaterialTools.MakeSolid(lastSource, colour);
        createdAssets.Add(material);
        return material;
    }
}
