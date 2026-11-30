using UnityEngine;

public class SeedPickup : MonoBehaviour
{
    [Header("Seed Settings")]

    [SerializeField]
    private int seedAmount = 1;

    private bool isCollected = false;


    public bool IsCollected => isCollected;


    public void Collect(ResourceManager resourceManager)
    {
        // Prevent collecting the same seed twice
        if (isCollected)
            return;

        // Check Resource Manager
        if (resourceManager == null)
        {
            Debug.LogError("Resource Manager is missing!");
            return;
        }

        // Add seeds to inventory
        resourceManager.AddResource(
            ResourceType.Seed,
            seedAmount
        );

        // Mark this seed as collected
        isCollected = true;

        Debug.Log(seedAmount + " seed collected!");

        // Remove the seed from the scene
        gameObject.SetActive(false);
    }
}
