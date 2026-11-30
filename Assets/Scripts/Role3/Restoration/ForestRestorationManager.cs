using UnityEngine;

public class ForestRestorationManager : MonoBehaviour
{
    [Header("Planting Plots")]
    [SerializeField] private PlantingPlot[] plantingPlots;

    [Header("Forest Health")]
    [SerializeField] private int initialForestHealth = 40;
    [SerializeField] private int healthPerTree = 20;
    [SerializeField] private int maximumForestHealth = 100;

    public int PlantedTreeCount { get; private set; }

    public int ForestHealth { get; private set; }

    private void Start()
    {
        UpdateRestorationProgress();
    }

    private void Update()
    {
        UpdateRestorationProgress();
    }

    private void UpdateRestorationProgress()
    {
        int plantedCount = 0;

        foreach (PlantingPlot plot in plantingPlots)
        {
            if (plot != null && plot.IsPlanted)
            {
                plantedCount++;
            }
        }

        PlantedTreeCount = plantedCount;

        ForestHealth = Mathf.Min(
            initialForestHealth + (PlantedTreeCount * healthPerTree),
            maximumForestHealth
        );
    }
}