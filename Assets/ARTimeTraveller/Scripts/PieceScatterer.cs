using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Step 2 of the excavation: buries the loose stones at random spots on the
/// scanned floor around the landmark, each with a small mound of dirt.
/// If no scanned floor fits, the stones go in a ring around the landmark instead.
/// </summary>
public static class PieceScatterer
{
    private const float MinRadius = 0.8f;      // keep stones clear of the landmark itself
    private const float MinSpacing = 0.45f;    // keep stones apart from each other

    public static void Scatter(RepairableStructure structure, ARPlaneManager planeManager)
    {
        Vector3 centre = structure.transform.position;
        List<ARPlane> floors = FindFloorPlanes(planeManager, centre.y);

        // Bigger scanned rooms get a wider spread (between 1.1 m and 2.5 m).
        float maxRadius = Mathf.Clamp(Mathf.Sqrt(RoomScanner.MeasureFloorArea(planeManager)) * 0.9f, 1.1f, 2.5f);

        var usedSpots = new List<Vector3>();
        int count = structure.repairPieces.Length;
        float ringOffset = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            if (!TryFindFloorSpot(centre, floors, maxRadius, usedSpots, out Vector3 spot))
            {
                // Fallback: evenly spaced ring around the landmark.
                float angle = ringOffset + i * 360f / count;
                spot = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Random.Range(0.9f, 1.2f);
                spot.y = centre.y;
            }
            usedSpots.Add(spot);
            BuryPiece(structure, i, spot);
        }
    }

    private static List<ARPlane> FindFloorPlanes(ARPlaneManager planeManager, float floorHeight)
    {
        var floors = new List<ARPlane>();
        if (planeManager == null) return floors;
        foreach (ARPlane plane in planeManager.trackables)
        {
            bool isFlatFloor = plane.alignment == PlaneAlignment.HorizontalUp && plane.subsumedBy == null;
            bool isSameLevel = Mathf.Abs(plane.transform.position.y - floorHeight) < 0.3f; // not a table
            if (isFlatFloor && isSameLevel) floors.Add(plane);
        }
        return floors;
    }

    private static bool TryFindFloorSpot(Vector3 centre, List<ARPlane> floors, float maxRadius, List<Vector3> usedSpots, out Vector3 spot)
    {
        spot = centre;
        if (floors.Count == 0) return false;

        for (int attempt = 0; attempt < 60; attempt++)
        {
            Vector3 direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 candidate = centre + direction * Random.Range(MinRadius, maxRadius);

            foreach (ARPlane plane in floors)
            {
                if (!IsInsidePlane(plane, candidate)) continue;
                candidate.y = plane.transform.position.y;
                if (IsFarFromOthers(candidate, usedSpots))
                {
                    spot = candidate;
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Checks if a point lies inside the outline of a scanned surface (a "point in polygon" test).</summary>
    private static bool IsInsidePlane(ARPlane plane, Vector3 worldPoint)
    {
        Vector3 local = plane.transform.InverseTransformPoint(worldPoint);
        Vector2 point = new Vector2(local.x, local.z);
        var outline = plane.boundary;
        bool inside = false;
        for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
        {
            Vector2 a = outline[i], b = outline[j];
            bool crosses = (a.y > point.y) != (b.y > point.y) &&
                           point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
            if (crosses) inside = !inside;
        }
        return inside;
    }

    private static bool IsFarFromOthers(Vector3 candidate, List<Vector3> usedSpots)
    {
        foreach (Vector3 used in usedSpots)
            if (Vector3.Distance(candidate, used) < MinSpacing) return false;
        return true;
    }

    /// <summary>Tilts the stone, sinks it partly into the floor, and adds a dirt mound under it.</summary>
    private static void BuryPiece(RepairableStructure structure, int index, Vector3 spot)
    {
        Vector3 worldSize = Vector3.Scale(structure.GetNormalScale(index), structure.transform.lossyScale);
        Quaternion tilt = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
        Vector3 position = spot + Vector3.up * worldSize.y * 0.25f;
        structure.SetStartPose(index, position, structure.transform.rotation * tilt);

        // The name starts with "Rubble" so the restoration reveal clears it away at the end.
        GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = "Rubble Dig Mound";
        Object.Destroy(mound.GetComponent<Collider>());
        float width = Mathf.Max(worldSize.x, worldSize.z) * 1.5f;
        mound.transform.position = spot;
        mound.transform.localScale = new Vector3(width, 0.06f, width);
        mound.transform.SetParent(structure.transform, true);
        if (structure.damagedMaterial != null)
            mound.GetComponent<Renderer>().sharedMaterial = structure.damagedMaterial;
    }
}
