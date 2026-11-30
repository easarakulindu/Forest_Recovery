using UnityEngine;

public class PlantingPlot : MonoBehaviour
{
    [Header("Planting Settings")]
    [SerializeField] private int seedCost = 1;

    [SerializeField] private GameObject saplingVisual;

    private bool isPlanted = false;

    public bool IsPlanted => isPlanted;

    private void Start()
    {
        if (saplingVisual != null)
        {
            saplingVisual.SetActive(false);
        }
    }

    public void TryPlant(ResourceManager resourceManager)
    {
        if (isPlanted)
        {
            Debug.Log("This plot is already planted.");
            return;
        }

        if (resourceManager == null)
        {
            Debug.LogError("Resource Manager is missing!");
            return;
        }

        if (resourceManager.GetResourceAmount(ResourceType.Seed) < seedCost)
        {
            Debug.Log("Not enough seeds to plant!");
            return;
        }

        bool success = resourceManager.TryUseResource(
            ResourceType.Seed,
            seedCost
        );

        if (!success)
        {
            Debug.Log("Planting failed. Seed was not consumed.");
            return;
        }

        isPlanted = true;

        if (saplingVisual != null)
        {
            saplingVisual.SetActive(true);
        }

        Debug.Log("Tree planted successfully!");
    }
}
