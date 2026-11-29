using UnityEngine;
using TMPro;

public class ForestRestorationHUD : MonoBehaviour
{
    [Header("Restoration Manager")]
    [SerializeField]
    private ForestRestorationManager restorationManager;

    [Header("UI References")]
    [SerializeField]
    private TMP_Text plantedTreesText;

    [SerializeField]
    private TMP_Text forestHealthText;

    private void Update()
    {
        if (restorationManager == null)
            return;

        plantedTreesText.text =
            "Planted Trees: " +
            restorationManager.PlantedTreeCount + "/3";

        forestHealthText.text =
            "Forest Health: " +
            restorationManager.ForestHealth + "%";
    }
}