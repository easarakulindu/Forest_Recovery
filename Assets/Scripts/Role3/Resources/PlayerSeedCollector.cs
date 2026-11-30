using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSeedCollector : MonoBehaviour
{
    [Header("Resource Settings")]
    [SerializeField] private ResourceManager resourceManager;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 2.2f;
    [SerializeField] private Transform interactionPoint;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            CollectNearestResource();
        }
    }

    private void CollectNearestResource()
    {
        if (resourceManager == null || interactionPoint == null)
            return;

        Collider[] nearbyObjects = Physics.OverlapSphere(
            interactionPoint.position,
            interactionRange,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide
        );

        SeedPickup nearestSeed = null;
        WastePickup nearestWaste = null;
        PlantingPlot nearestPlot = null;

        float nearestDistance = interactionRange;

        foreach (Collider nearbyObject in nearbyObjects)
        {
            SeedPickup seed =
                nearbyObject.GetComponentInParent<SeedPickup>();

            WastePickup waste =
                nearbyObject.GetComponentInParent<WastePickup>();

            PlantingPlot plot =
                nearbyObject.GetComponentInParent<PlantingPlot>();

            if (seed == null && waste == null && plot == null)
                continue;

            if (seed != null && seed.IsCollected)
                continue;

            if (waste != null && waste.IsCollected)
                continue;

            if (plot != null && plot.IsPlanted)
                continue;

            Vector3 targetPosition;

            if (seed != null)
                targetPosition = seed.transform.position;
            else if (waste != null)
                targetPosition = waste.transform.position;
            else
                targetPosition = plot.transform.position;

            float distance = Vector3.Distance(
                interactionPoint.position,
                targetPosition
            );

            if (distance >= nearestDistance)
                continue;

            if (!IsTargetVisible(
                targetPosition, seed, waste, plot, distance))
                continue;

            nearestDistance = distance;

            nearestSeed = seed;
            nearestWaste = waste;
            nearestPlot = plot;
        }

        if (nearestSeed != null)
        {
            nearestSeed.Collect(resourceManager);
        }
        else if (nearestWaste != null)
        {
            nearestWaste.Collect(resourceManager);
        }
        else if (nearestPlot != null)
        {
            nearestPlot.TryPlant(resourceManager);
        }
        else
        {
            Debug.Log("No valid interaction nearby.");
        }
    }

    private bool IsTargetVisible(
        Vector3 targetPosition,
        SeedPickup seed,
        WastePickup waste,
        PlantingPlot plot,
        float distance)
    {
        Vector3 direction =
            (targetPosition - interactionPoint.position).normalized;

        RaycastHit[] hits = Physics.RaycastAll(
            interactionPoint.position,
            direction,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestHitDistance = float.MaxValue;
        RaycastHit nearestHit = new RaycastHit();

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform) ||
                hit.collider.transform == transform)
                continue;

            if (hit.distance < nearestHitDistance)
            {
                nearestHitDistance = hit.distance;
                nearestHit = hit;
            }
        }

        if (nearestHit.collider == null)
            return false;

        SeedPickup hitSeed =
            nearestHit.collider.GetComponentInParent<SeedPickup>();

        WastePickup hitWaste =
            nearestHit.collider.GetComponentInParent<WastePickup>();

        PlantingPlot hitPlot =
            nearestHit.collider.GetComponentInParent<PlantingPlot>();

        return hitSeed == seed &&
               hitWaste == waste &&
               hitPlot == plot;
    }

    private void OnDrawGizmosSelected()
    {
        if (interactionPoint == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            interactionPoint.position,
            interactionRange
        );
    }
}