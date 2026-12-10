using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Helps the player find buried stones around the room:
///  - a glowing light beam with a spinning gem above every stone still to find,
///  - an arrow at the edge of the screen pointing to the nearest stone when it is off-screen
///    (or to the right gap while a stone is being carried),
///  - a "metal detector" ping that gets faster as you get closer.
/// </summary>
public class PieceFinder : MonoBehaviour
{
    public float pingRange = 3f;   // start pinging within this distance (metres)

    /// <summary>Distance along the floor to the nearest stone still to find, or -1.</summary>
    public float NearestStoneDistance { get; private set; } = -1f;

    private RepairableStructure structure;
    private PieceCarrier carrier;
    private AudioSource audioSource;
    private AudioClip pingSound;
    private float nextPingTime;

    private RectTransform arrow, arrowRotator;
    private TMP_Text arrowDistanceText;

    private GameObject beaconRoot;
    private Transform[] beams, gems;
    private Material beamMaterial, gemMaterial;
    private Color beamColour;

    public static PieceFinder Create(Transform canvasRoot, PieceCarrier carrier, AudioSource audioSource)
    {
        RectTransform root = UiFactory.CreateRect(canvasRoot, "Stone Finder", Vector2.zero, Vector2.one);
        PieceFinder finder = root.gameObject.AddComponent<PieceFinder>();
        finder.carrier = carrier;
        finder.audioSource = audioSource;
        finder.pingSound = GameSounds.CreatePingSound();
        finder.BuildArrow();
        return finder;
    }

    /// <summary>Starts tracking a new landmark's stones and creates a beacon for each.</summary>
    public void SetStructure(RepairableStructure newStructure, Color accent)
    {
        RemoveBeacons();
        structure = newStructure;
        if (structure == null) return;

        beaconRoot = new GameObject("Stone Beacons");
        beamColour = accent;
        Material source = structure.slotIndicators != null && structure.slotIndicators.Length > 0 && structure.slotIndicators[0] != null
            ? structure.slotIndicators[0].sharedMaterial : structure.damagedMaterial;
        beamMaterial = new Material(source);
        gemMaterial = new Material(source);
        SetColour(gemMaterial, accent, 0.9f);

        int count = structure.repairPieces.Length;
        beams = new Transform[count];
        gems = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            beams[i] = CreateBeaconPart(PrimitiveType.Cylinder, "Light Beam", beamMaterial, new Vector3(0.014f, 0.3f, 0.014f));
            gems[i] = CreateBeaconPart(PrimitiveType.Cube, "Beacon Gem", gemMaterial, Vector3.one * 0.045f);
        }
    }

    private void OnDestroy()
    {
        RemoveBeacons();
    }

    private void LateUpdate()
    {
        Camera arCamera = Camera.main;
        bool active = structure != null && !structure.IsComplete && arCamera != null;
        if (!active)
        {
            arrow.gameObject.SetActive(false);
            NearestStoneDistance = -1f;
            if (beaconRoot != null) beaconRoot.SetActive(false);
            return;
        }

        beaconRoot.SetActive(true);
        UpdateBeacons();

        int nearest = FindNearestStone(arCamera.transform.position, out float nearestDistance);
        NearestStoneDistance = nearest >= 0 ? nearestDistance : -1f;

        // While carrying, point to that stone's gap; otherwise point to the nearest stone.
        Vector3? target = null;
        if (carrier != null && carrier.IsCarrying) target = structure.targetSlots[carrier.CarriedIndex].position;
        else if (nearest >= 0) target = structure.repairPieces[nearest].position;

        UpdateArrow(arCamera, target);

        if (carrier != null && !carrier.IsCarrying && nearest >= 0)
            UpdatePing(nearestDistance);
    }

    private void UpdateBeacons()
    {
        float pulse = 0.25f + 0.2f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f));
        SetColour(beamMaterial, beamColour, pulse);

        for (int i = 0; i < beams.Length; i++)
        {
            Transform piece = structure.repairPieces[i];
            bool show = !structure.IsPieceSnapped(i) && i != structure.CarriedPieceIndex;
            beams[i].gameObject.SetActive(show);
            gems[i].gameObject.SetActive(show);
            if (!show) continue;

            float pieceTop = piece.position.y + piece.lossyScale.y * 0.5f;
            beams[i].position = new Vector3(piece.position.x, pieceTop + 0.3f, piece.position.z);
            gems[i].position = new Vector3(piece.position.x, pieceTop + 0.64f + 0.03f * Mathf.Sin(Time.time * 2f + i), piece.position.z);
            gems[i].rotation = Quaternion.Euler(45f, Time.time * 90f + i * 40f, 45f);
        }
    }

    private int FindNearestStone(Vector3 cameraPosition, out float nearestDistance)
    {
        int nearest = -1;
        nearestDistance = float.MaxValue;
        for (int i = 0; i < structure.repairPieces.Length; i++)
        {
            if (structure.IsPieceSnapped(i) || i == structure.CarriedPieceIndex) continue;
            Vector3 offset = structure.repairPieces[i].position - cameraPosition;
            offset.y = 0f;
            if (offset.magnitude < nearestDistance) { nearestDistance = offset.magnitude; nearest = i; }
        }
        return nearest;
    }

    /// <summary>Shows an arrow at the screen edge when the target is outside the camera view.</summary>
    private void UpdateArrow(Camera arCamera, Vector3? target)
    {
        if (target == null) { arrow.gameObject.SetActive(false); return; }

        Vector3 viewport = arCamera.WorldToViewportPoint(target.Value);
        bool onScreen = viewport.z > 0f && viewport.x > 0.08f && viewport.x < 0.92f && viewport.y > 0.1f && viewport.y < 0.85f;
        arrow.gameObject.SetActive(!onScreen);
        if (onScreen) return;

        Rect screen = ((RectTransform)transform).rect;
        Vector2 direction = new Vector2((viewport.x - 0.5f) * screen.width, (viewport.y - 0.5f) * screen.height);
        if (viewport.z < 0f) direction = -direction;          // target is behind you
        if (direction.sqrMagnitude < 1f) direction = Vector2.down;

        // Push the arrow out to the edge of a safe area (below the mission panel, above the bottom).
        float maxX = screen.width * 0.5f - 70f;
        float maxUp = screen.height * 0.5f - 300f;
        float maxDown = screen.height * 0.5f - 110f;
        float scaleX = maxX / Mathf.Max(0.001f, Mathf.Abs(direction.x));
        float scaleY = (direction.y > 0f ? maxUp : maxDown) / Mathf.Max(0.001f, Mathf.Abs(direction.y));
        arrow.anchoredPosition = direction * Mathf.Min(scaleX, scaleY);
        arrowRotator.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);

        Vector3 offset = target.Value - arCamera.transform.position;
        offset.y = 0f;
        arrowDistanceText.text = offset.magnitude.ToString("0.0") + " m";
    }

    private void UpdatePing(float distance)
    {
        if (distance > pingRange || Time.time < nextPingTime) return;
        audioSource.PlayOneShot(pingSound, 0.6f);
        nextPingTime = Time.time + Mathf.Lerp(0.18f, 1.3f, distance / pingRange); // closer = faster
    }

    private void BuildArrow()
    {
        arrow = UiFactory.CreateRect(transform, "Finder Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        arrow.sizeDelta = new Vector2(110f, 110f);
        arrowRotator = UiFactory.CreateRect(arrow, "Arrow Rotator", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        arrowRotator.sizeDelta = new Vector2(80f, 80f);

        // A dark diamond with a gold chevron on top, all made from plain rectangles.
        Image backing = UiFactory.CreateImage(arrowRotator, "Arrow Backing", new Color32(41, 35, 29, 220), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        backing.rectTransform.sizeDelta = new Vector2(58f, 58f);
        backing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        for (int side = -1; side <= 1; side += 2)
        {
            Image arm = UiFactory.CreateImage(arrowRotator, "Arrow Arm", TimeTravellerPalette.RepairGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            arm.rectTransform.sizeDelta = new Vector2(34f, 10f);
            arm.rectTransform.anchoredPosition = new Vector2(side * 10f, 2f);
            arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side * 45f);
        }

        arrowDistanceText = UiFactory.CreateText(arrow, "Arrow Distance", "", new Vector2(0f, -0.35f), new Vector2(1f, 0.05f), 20f, TMPro.TextAlignmentOptions.Center);
        arrow.gameObject.SetActive(false);
    }

    private Transform CreateBeaconPart(PrimitiveType shape, string partName, Material material, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Destroy(part.GetComponent<Collider>()); // beacons must not block taps on the stones
        part.transform.SetParent(beaconRoot.transform, false);
        part.transform.localScale = scale;
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return part.transform;
    }

    private static void SetColour(Material material, Color colour, float alpha)
    {
        colour.a = alpha;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        else material.color = colour;
    }

    private void RemoveBeacons()
    {
        if (beaconRoot != null) Destroy(beaconRoot);
        if (beamMaterial != null) Destroy(beamMaterial);
        if (gemMaterial != null) Destroy(gemMaterial);
        beaconRoot = null;
    }
}
