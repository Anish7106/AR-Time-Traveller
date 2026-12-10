using System.Collections;
using UnityEngine;

/// <summary>
/// Takes the player to the next landmark through a time portal:
///  1. the landmark is hidden and a portal opens between the player and the landmark's spot,
///  2. the player walks through the portal (or taps Enter Portal),
///  3. a flash and an era colour tint play, the era scenery appears, and the landmark grows into view,
///  4. the LandmarkArrived event tells RepairMissionController that the level can start.
/// Created by RepairMissionController.
/// </summary>
public class TimeTravel : MonoBehaviour
{
    /// <summary>The landmark has fully appeared after the portal; the level can start.</summary>
    public event System.Action<RepairableStructure> LandmarkArrived;

    public bool IsTravelling { get; private set; }

    private PastWorld pastWorld;
    private PortalTransition portalTransition;
    private AudioSource audioSource;
    private AudioClip portalOpenSound, portalEnterSound;

    private TimePortal portal;
    private RepairableStructure nextLandmark;    // waiting, hidden, behind the portal
    private RepairableStructure currentLandmark; // left behind when the player steps through

    public static TimeTravel Create(Transform canvasRoot, AudioSource audioSource)
    {
        TimeTravel timeTravel = canvasRoot.gameObject.AddComponent<TimeTravel>();
        timeTravel.audioSource = audioSource;
        timeTravel.pastWorld = PastWorld.Create();
        timeTravel.portalTransition = PortalTransition.Create(canvasRoot);
        timeTravel.portalTransition.EnterPressed += timeTravel.OnEnterPressed;
        timeTravel.portalOpenSound = GameSounds.CreatePortalOpenSound();
        timeTravel.portalEnterSound = GameSounds.CreatePortalEnterSound();
        return timeTravel;
    }

    /// <summary>Hides "next" and opens a portal to it. "current" (can be null) is removed once the player steps through.</summary>
    public void Travel(RepairableStructure next, RepairableStructure current)
    {
        IsTravelling = true;
        nextLandmark = next;
        currentLandmark = current;
        next.gameObject.SetActive(false);

        // Put the portal on the floor between the player and the landmark's spot,
        // halfway along, but between 0.6 m and 1 m from the landmark.
        Vector3 landmarkSpot = next.transform.position;
        Vector3 playerPosition = Camera.main.transform.position;
        Vector3 toPlayer = playerPosition - landmarkSpot;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        Vector3 direction = next.transform.forward;
        if (distance > 0.01f) direction = toPlayer / distance;
        Vector3 portalSpot = landmarkSpot + direction * Mathf.Clamp(distance * 0.5f, 0.6f, 1.0f);

        LandmarkInfo info = LandmarkLibrary.ForLevel(next.levelIndex);
        Material glow = next.slotIndicators[0].sharedMaterial; // the see-through glowing gap material
        portal = TimePortal.Open(portalSpot, playerPosition, info.Accent, next.repairedMaterial, glow);
        portal.Entered += OnPortalEntered;
        portalTransition.ShowPrompt(info);
        PlaySound(portalOpenSound);
    }

    /// <summary>Stops a journey half-way (used when going back to the journey map).</summary>
    public void Cancel()
    {
        StopAllCoroutines();
        IsTravelling = false;
        if (portal != null) Destroy(portal.gameObject);
        portal = null;
        if (nextLandmark != null && nextLandmark != currentLandmark) Destroy(nextLandmark.gameObject);
        nextLandmark = null;
        currentLandmark = null;
        pastWorld.Clear();
        portalTransition.HidePrompt();
        portalTransition.ClearEraTint();
    }

    private void OnEnterPressed()
    {
        if (portal != null) portal.Enter(); // the portal then raises its Entered event
    }

    /// <summary>The player stepped through: flash, change the era, and bring in the landmark.</summary>
    private void OnPortalEntered()
    {
        portal = null; // it closes and removes itself
        LandmarkInfo info = LandmarkLibrary.ForLevel(nextLandmark.levelIndex);
        PlaySound(portalEnterSound);
        portalTransition.HidePrompt();
        portalTransition.Flash();
        portalTransition.SetEraTint(info.EraTint);

        // The landmark from the previous era is left behind.
        if (currentLandmark != null && currentLandmark != nextLandmark) Destroy(currentLandmark.gameObject);
        currentLandmark = null;

        nextLandmark.gameObject.SetActive(true);
        pastWorld.Show(info, nextLandmark.transform, nextLandmark.repairedMaterial);
        StartCoroutine(GrowLandmark(nextLandmark));
    }

    /// <summary>The landmark grows out of thin air with a little overshoot, then the level can start.</summary>
    private IEnumerator GrowLandmark(RepairableStructure landmark)
    {
        Vector3 normalScale = landmark.transform.localScale;
        float time = 0f;
        while (time < 0.8f)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / 0.8f);
            float size = Easing.OutBack(t); // goes a little past 1, then settles back to 1
            landmark.transform.localScale = normalScale * Mathf.Max(0.01f, size);
            yield return null;
        }
        landmark.transform.localScale = normalScale;

        IsTravelling = false;
        nextLandmark = null;
        if (LandmarkArrived != null) LandmarkArrived(landmark);
    }

    private void PlaySound(AudioClip clip)
    {
        audioSource.PlayOneShot(clip);
    }
}
