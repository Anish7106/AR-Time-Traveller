using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Templates.AR;

/// <summary>
/// The AR Mobile template comes with its own buttons (Create, Delete, Options), tutorial cards and
/// dotted floor patches. This game has its own menus, so this script hides all of those.
/// The floor surfaces ("planes") are still used by the game for scanning and burying stones; they are only made invisible.
/// Added to the UI object by RepairMissionController.
/// </summary>
public class ARTemplateCleanup : MonoBehaviour
{
    private ARPlaneManager planeManager;

    private void Awake()
    {
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        Transform greeting = transform.Find("Greeting Prompt"); // replaced by our title screen
        if (greeting != null) greeting.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        planeManager.trackablesChanged.AddListener(OnPlanesChanged);
    }

    private void OnDisable()
    {
        planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
    }

    private void Start()
    {
        HideTemplateMenus();
        foreach (ARPlane plane in planeManager.trackables) HidePlaneDots(plane);
    }

    /// <summary>Hides the template's buttons and tutorial cards (called again when a mission starts, to be safe).</summary>
    public void HideTemplateMenus()
    {
        ARTemplateMenuManager menu = FindAnyObjectByType<ARTemplateMenuManager>();
        if (menu != null)
        {
            menu.enabled = false; // stops it switching its Create button back on every frame
            menu.createButton.gameObject.SetActive(false);
            menu.deleteButton.gameObject.SetActive(false);
            menu.objectMenu.SetActive(false);
            menu.modalMenu.SetActive(false);
        }
        Transform optionsButton = transform.Find("Options Button");
        if (optionsButton != null) optionsButton.gameObject.SetActive(false);

        GoalManager tutorial = FindAnyObjectByType<GoalManager>();
        if (tutorial != null)
        {
            tutorial.StopAllCoroutines();
            tutorial.enabled = false;
            foreach (GoalManager.Step step in tutorial.stepList)
                if (step.stepObject != null) step.stepObject.SetActive(false);
        }
    }

    /// <summary>Every time ARCore finds a new floor surface, hide its dots.</summary>
    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> changes)
    {
        foreach (ARPlane plane in changes.added) HidePlaneDots(plane);
    }

    private void HidePlaneDots(ARPlane plane)
    {
        ARPlaneMeshVisualizer visualizer = plane.GetComponent<ARPlaneMeshVisualizer>();
        if (visualizer != null) visualizer.enabled = false; // stops it switching the dots back on
        foreach (Renderer dots in plane.GetComponentsInChildren<Renderer>()) dots.enabled = false;
    }
}
