using UnityEngine;
using TMPro;

public class ResourceHUD : MonoBehaviour
{
[Header("Resource Manager")]
[SerializeField] private ResourceManager resourceManager;

[Header("Inventory Text")]
[SerializeField] private TMP_Text seedsText;
[SerializeField] private TMP_Text reusableWasteText;
[SerializeField] private TMP_Text compostableWasteText;
[SerializeField] private TMP_Text hazardousWasteText;

private void Start()
{
    if (resourceManager == null)
    {
        Debug.LogError("ResourceManager is not assigned to ResourceHUD!");
        enabled = false;
        return;
    }

    UpdateInventoryDisplay();
}

private void Update()
{
    UpdateInventoryDisplay();
}

private void UpdateInventoryDisplay()
{
    seedsText.text = "Seeds: " +
        resourceManager.GetResourceAmount(ResourceType.Seed);

    reusableWasteText.text = "Reusable Waste: " +
        resourceManager.GetResourceAmount(ResourceType.ReusableWaste);

    compostableWasteText.text = "Compostable Waste: " +
        resourceManager.GetResourceAmount(ResourceType.CompostableWaste);

    hazardousWasteText.text = "Hazardous Waste: " +
        resourceManager.GetResourceAmount(ResourceType.HazardousWaste);
}

}
