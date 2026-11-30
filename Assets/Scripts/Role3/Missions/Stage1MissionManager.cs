using UnityEngine;
using TMPro;

public class Stage1MissionManager : MonoBehaviour
{
    [Header("Mission Resources")]
    [SerializeField] private SeedPickup[] seedPickups;

    [Header("Planting Plots")]
    [SerializeField] private PlantingPlot[] plantingPlots;

    [Header("Restoration")]
    [SerializeField] private ForestRestorationManager restorationManager;

    [Header("Objective UI")]
    [SerializeField] private TMP_Text seedObjectiveText;
    [SerializeField] private TMP_Text plantingObjectiveText;

    [Header("Completion UI")]
    [SerializeField] private GameObject completionPanel;

    public bool MissionCompleted { get; private set; }

    private void Start()
    {
        MissionCompleted = false;

        if (completionPanel != null)
            completionPanel.SetActive(false);

        UpdateMissionProgress();
    }

    private void Update()
    {
        UpdateMissionProgress();
    }

    private void UpdateMissionProgress()
    {
        int collectedSeeds = 0;
        int plantedTrees = 0;

        foreach (SeedPickup seed in seedPickups)
        {
            if (seed != null && seed.IsCollected)
                collectedSeeds++;
        }

        foreach (PlantingPlot plot in plantingPlots)
        {
            if (plot != null && plot.IsPlanted)
                plantedTrees++;
        }

        if (seedObjectiveText != null)
        {
            seedObjectiveText.text =
                "Collect Seeds: " + collectedSeeds + "/3";
        }

        if (plantingObjectiveText != null)
        {
            plantingObjectiveText.text =
                "Plant Trees: " + plantedTrees + "/3";
        }

        CheckMissionCompletion(plantedTrees);
    }

    private void CheckMissionCompletion(int plantedTrees)
    {
        if (MissionCompleted)
            return;

        if (plantedTrees == 3 &&
            restorationManager != null &&
            restorationManager.ForestHealth >= 100)
        {
            MissionCompleted = true;

            if (completionPanel != null)
                completionPanel.SetActive(true);

            Debug.Log("STAGE 1 COMPLETED! Proceed to the exit.");
        }
    }
}