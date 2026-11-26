using UnityEngine;

public class EnvironmentState : MonoBehaviour
{
    [SerializeField] private GameObject[] damagedObjects;
    [SerializeField] private GameObject[] restoredObjects;
    [Range(0, 100)]
    [SerializeField] private float progress = 0f;

    private float lastApplied = -1f;

    public float Progress => progress;

    // Called by the restoration system whenever its value changes.
    public void SetProgress(float percent)
    {
        progress = Mathf.Clamp(percent, 0f, 100f);
        Apply();
    }

    private void Start() { Apply(); }

    private void Update()
    {
        // Lets the slider work in the Inspector for testing.
        if (!Mathf.Approximately(progress, lastApplied)) Apply();
    }

    private void Apply()
    {
        lastApplied = progress;
        for (int i = 0; i < restoredObjects.Length; i++)
            if (restoredObjects[i] != null)
                restoredObjects[i].SetActive(progress >= Threshold(i, restoredObjects.Length));
        for (int i = 0; i < damagedObjects.Length; i++)
            if (damagedObjects[i] != null)
                damagedObjects[i].SetActive(progress < Threshold(i, damagedObjects.Length));
    }

    private static float Threshold(int index, int count)
    {
        return (index + 1) * 100f / count;
    }
}