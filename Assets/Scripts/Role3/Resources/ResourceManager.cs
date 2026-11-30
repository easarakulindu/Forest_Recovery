using UnityEngine;

public enum ResourceType
{
Seed,
ReusableWaste,
CompostableWaste,
HazardousWaste
}

public class ResourceManager : MonoBehaviour
{
[Header("Starting Resources")]

[SerializeField] private int seeds = 0;
[SerializeField] private int reusableWaste = 0;
[SerializeField] private int compostableWaste = 0;
[SerializeField] private int hazardousWaste = 0;


// Read-only access to resource amounts
public int Seeds => seeds;
public int ReusableWaste => reusableWaste;
public int CompostableWaste => compostableWaste;
public int HazardousWaste => hazardousWaste;


// Total waste collected
public int TotalWaste =>
    reusableWaste + compostableWaste + hazardousWaste;


// Add resources to the inventory
public void AddResource(ResourceType type, int amount)
{
    if (amount <= 0)
    {
        Debug.LogWarning("Resource amount must be greater than zero.");
        return;
    }

    switch (type)
    {
        case ResourceType.Seed:
            seeds += amount;
            break;

        case ResourceType.ReusableWaste:
            reusableWaste += amount;
            break;

        case ResourceType.CompostableWaste:
            compostableWaste += amount;
            break;

        case ResourceType.HazardousWaste:
            hazardousWaste += amount;
            break;
    }

    Debug.Log(type + " added. Current amount: " +
              GetResourceAmount(type));
}


// Check the current amount of a resource
public int GetResourceAmount(ResourceType type)
{
    switch (type)
    {
        case ResourceType.Seed:
            return seeds;

        case ResourceType.ReusableWaste:
            return reusableWaste;

        case ResourceType.CompostableWaste:
            return compostableWaste;

        case ResourceType.HazardousWaste:
            return hazardousWaste;

        default:
            return 0;
    }
}


// Try to consume resources
public bool TryUseResource(ResourceType type, int amount)
{
    if (amount <= 0)
    {
        Debug.LogWarning("Resource amount must be greater than zero.");
        return false;
    }

    if (GetResourceAmount(type) < amount)
    {
        Debug.Log("Not enough " + type + " available.");
        return false;
    }

    switch (type)
    {
        case ResourceType.Seed:
            seeds -= amount;
            break;

        case ResourceType.ReusableWaste:
            reusableWaste -= amount;
            break;

        case ResourceType.CompostableWaste:
            compostableWaste -= amount;
            break;

        case ResourceType.HazardousWaste:
            hazardousWaste -= amount;
            break;
    }

    Debug.Log(type + " used. Remaining amount: " +
              GetResourceAmount(type));

    return true;
}

}
