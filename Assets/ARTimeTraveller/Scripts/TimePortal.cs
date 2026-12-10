using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A life-size stone doorway with a swirling, glowing surface. The player physically walks
/// through it to travel back in time (or taps "Enter Portal").
///
/// How the walk-through check works: every frame we ask "which side of the doorway is the phone on?"
/// If the answer flips from one side to the other while the phone is inside the door frame,
/// the player has just stepped through.
/// </summary>
public class TimePortal : MonoBehaviour
{
    public const float DoorWidth = 0.8f;    // metres - wide enough to walk through
    public const float DoorHeight = 1.9f;

    public event Action Entered;

    private bool isOpen;
    private bool hasEntered;
    private float lastSide;
    private Transform swirl;
    private Material[] layerMaterials;
    private float[] layerAlphas;
    private Color[] layerColours;
    private Transform[] sparks;
    private float[] sparkAngles, sparkRadii;
    private readonly List<Material> createdMaterials = new List<Material>();

    /// <summary>Creates a portal standing on the floor, turned to face the player.</summary>
    public static TimePortal Open(Vector3 floorPosition, Vector3 playerPosition, Color accent, Material stoneMaterial, Material glowMaterial)
    {
        Vector3 facing = playerPosition - floorPosition;
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.001f) facing = Vector3.forward;

        GameObject root = new GameObject("Time Portal");
        root.transform.SetPositionAndRotation(floorPosition, Quaternion.LookRotation(facing.normalized));
        TimePortal portal = root.AddComponent<TimePortal>();
        portal.Build(accent, stoneMaterial, glowMaterial);
        portal.StartCoroutine(portal.OpenRoutine());
        return portal;
    }

    /// <summary>Travel through the portal (called by walking through it or by the Enter Portal button).</summary>
    public void Enter()
    {
        if (hasEntered) return;
        hasEntered = true;
        if (Entered != null) Entered();
        StopAllCoroutines();
        StartCoroutine(CloseRoutine());
    }

    private void Update()
    {
        AnimateSwirl();
        if (isOpen && !hasEntered)
            CheckIfPlayerWalkedThrough();
    }

    private void CheckIfPlayerWalkedThrough()
    {
        Camera arCamera = Camera.main;
        if (arCamera == null) return;

        // Phone position measured from the doorway: x = left/right, z = in front (+) or behind (-).
        Vector3 phone = transform.InverseTransformPoint(arCamera.transform.position);
        float side = phone.z;
        bool insideFrame = Mathf.Abs(phone.x) < DoorWidth * 0.5f + 0.25f; // a little extra room to be forgiving
        bool changedSide = lastSide != 0f && Mathf.Sign(side) != Mathf.Sign(lastSide);

        if (insideFrame && changedSide)
            Enter();
        lastSide = side;
    }

    private void AnimateSwirl()
    {
        if (swirl == null) return;

        // Each glowing layer gently pulses, slightly out of step with the others.
        for (int i = 0; i < layerMaterials.Length; i++)
            MaterialTools.SetColour(layerMaterials[i], layerColours[i], layerAlphas[i] * (0.7f + 0.3f * Mathf.Sin(Time.time * 3f + i * 2f)));

        // Sparks spiral in towards the centre, then start again at the edge.
        for (int i = 0; i < sparks.Length; i++)
        {
            sparkAngles[i] += Time.deltaTime * 1.2f / Mathf.Max(sparkRadii[i], 0.08f);
            sparkRadii[i] -= Time.deltaTime * 0.15f;
            if (sparkRadii[i] < 0.04f)
            {
                sparkRadii[i] = 0.38f;
                sparkAngles[i] = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            }
            float a = sparkAngles[i], r = sparkRadii[i];
            sparks[i].localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 2.1f, 0f);
        }
    }

    private IEnumerator OpenRoutine()
    {
        // The frame rises out of the floor, then the swirl grows inside it.
        swirl.localScale = Vector3.zero;
        float time = 0f;
        while (time < 1.1f)
        {
            time += Time.deltaTime;
            float rise = Mathf.SmoothStep(0f, 1f, time / 0.7f);
            transform.localScale = new Vector3(1f, Mathf.Max(0.01f, rise), 1f);
            float grow = Mathf.SmoothStep(0f, 1f, (time - 0.5f) / 0.6f);
            swirl.localScale = Vector3.one * grow;
            yield return null;
        }
        transform.localScale = Vector3.one;
        swirl.localScale = Vector3.one;

        Camera arCamera = Camera.main;
        if (arCamera != null) lastSide = transform.InverseTransformPoint(arCamera.transform.position).z;
        isOpen = true;
    }

    private IEnumerator CloseRoutine()
    {
        // The swirl collapses, then the frame sinks back into the floor.
        float time = 0f;
        while (time < 0.8f)
        {
            time += Time.deltaTime;
            swirl.localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, time / 0.35f));
            float sink = Mathf.SmoothStep(0f, 1f, (time - 0.35f) / 0.45f);
            transform.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - sink), 1f);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        foreach (Material material in createdMaterials)
            if (material != null) Destroy(material);
    }

    // ---------- Building the doorway from simple shapes ----------

    private void Build(Color accent, Material stone, Material glowSource)
    {
        Material trim = MaterialTools.MakeSolid(stone, accent);
        createdMaterials.Add(trim);

        const float w = DoorWidth, h = DoorHeight;
        Transform frame = new GameObject("Door Frame").transform;
        frame.SetParent(transform, false);
        CreatePart(frame, PrimitiveType.Cube, "Left Pillar", new Vector3(-w / 2f - 0.1f, (h + 0.1f) / 2f, 0f), new Vector3(0.2f, h + 0.1f, 0.28f), stone);
        CreatePart(frame, PrimitiveType.Cube, "Right Pillar", new Vector3(w / 2f + 0.1f, (h + 0.1f) / 2f, 0f), new Vector3(0.2f, h + 0.1f, 0.28f), stone);
        CreatePart(frame, PrimitiveType.Cube, "Lintel", new Vector3(0f, h + 0.16f, 0f), new Vector3(w + 0.5f, 0.22f, 0.34f), stone);
        CreatePart(frame, PrimitiveType.Cube, "Step", new Vector3(0f, 0.03f, 0f), new Vector3(w + 0.7f, 0.06f, 0.55f), stone);
        for (int face = -1; face <= 1; face += 2) // gold trim on the front and back
        {
            float z = face * 0.145f;
            CreatePart(frame, PrimitiveType.Cube, "Trim Left", new Vector3(-w / 2f - 0.01f, h / 2f, z), new Vector3(0.03f, h, 0.02f), trim);
            CreatePart(frame, PrimitiveType.Cube, "Trim Right", new Vector3(w / 2f + 0.01f, h / 2f, z), new Vector3(0.03f, h, 0.02f), trim);
            CreatePart(frame, PrimitiveType.Cube, "Trim Top", new Vector3(0f, h + 0.03f, face * 0.175f), new Vector3(w + 0.3f, 0.03f, 0.02f), trim);
        }

        // The swirl: three glowing ovals stacked on top of each other, plus spiralling sparks.
        swirl = new GameObject("Portal Swirl").transform;
        swirl.SetParent(transform, false);
        swirl.localPosition = new Vector3(0f, h / 2f, 0f);

        float[] sizes = { 1f, 0.78f, 0.5f };
        layerAlphas = new[] { 0.45f, 0.4f, 0.6f };
        layerColours = new[] { accent, Color.Lerp(accent, Color.white, 0.45f), Color.Lerp(accent, Color.white, 0.8f) };
        layerMaterials = new Material[sizes.Length];
        for (int i = 0; i < sizes.Length; i++)
        {
            layerMaterials[i] = MaterialTools.MakeGlow(glowSource, layerColours[i], layerAlphas[i]);
            createdMaterials.Add(layerMaterials[i]);
            Transform oval = CreatePart(swirl, PrimitiveType.Cylinder, "Swirl Layer", new Vector3(0f, 0f, (i - 1) * 0.006f), new Vector3(w * sizes[i], 0.004f, h * sizes[i]), layerMaterials[i]);
            oval.localRotation = Quaternion.Euler(90f, 0f, 0f); // stand the flat disc upright
        }

        const int sparkCount = 18;
        sparks = new Transform[sparkCount];
        sparkAngles = new float[sparkCount];
        sparkRadii = new float[sparkCount];
        for (int i = 0; i < sparkCount; i++)
        {
            sparks[i] = CreatePart(swirl, PrimitiveType.Cube, "Spark", Vector3.zero, Vector3.one * 0.025f, trim);
            sparkAngles[i] = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            sparkRadii[i] = UnityEngine.Random.Range(0.05f, 0.38f);
        }
    }

    private static Transform CreatePart(Transform parent, PrimitiveType shape, string partName, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Destroy(part.GetComponent<Collider>()); // the portal must never block taps on stones
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return part.transform;
    }
}
