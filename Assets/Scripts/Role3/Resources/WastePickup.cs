using UnityEngine;

public class WastePickup : MonoBehaviour
{
    [Header("Waste Settings")]

    [SerializeField]
    private ResourceType wasteType = ResourceType.ReusableWaste;

    [SerializeField]
    private int wasteAmount = 1;

    private bool isCollected = false;

    public bool IsCollected => isCollected;


    public void Collect(ResourceManager resourceManager)
    {
        if (isCollected)
            return;

        if (resourceManager == null)
        {
            Debug.LogError("Resource Manager is missing!");
            return;
        }

        if (wasteType == ResourceType.Seed)
        {
            Debug.LogError("Waste cannot use the Seed resource type!");
            return;
        }

        if (wasteAmount <= 0)
        {
            Debug.LogError("Waste amount must be greater than zero!");
            return;
        }

        resourceManager.AddResource(wasteType, wasteAmount);

        isCollected = true;

        Debug.Log(wasteType + " collected: " + wasteAmount);

        gameObject.SetActive(false);
    }
}