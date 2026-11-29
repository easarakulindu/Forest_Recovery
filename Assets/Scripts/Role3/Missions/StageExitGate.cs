using UnityEngine;
using UnityEngine.SceneManagement;

public class StageExitGate : MonoBehaviour
{
    [Header("Mission Settings")]
    [SerializeField]
    private Stage1MissionManager missionManager;

    [Header("Scene Settings")]
    [SerializeField]
    private string nextSceneName = "Stage2_LoggingWorkplace";

    private bool transitionStarted = false;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Exit trigger detected: " + other.name);

        // Check whether the player or its parent has the Player tag.
        bool isPlayer =
            other.CompareTag("Player") ||
            (other.GetComponentInParent<Transform>() != null &&
             other.transform.root.CompareTag("Player"));

        if (!isPlayer)
        {
            Debug.Log("The entering object is not the Player.");
            return;
        }

        Debug.Log("Player entered the exit.");

        if (missionManager == null)
        {
            Debug.LogError("Stage1MissionManager is not assigned!");
            return;
        }

        if (!missionManager.MissionCompleted)
        {
            Debug.LogWarning("Complete Stage 1 before exiting!");
            return;
        }

        if (transitionStarted)
            return;

        transitionStarted = true;

        Debug.Log("Loading Stage 2: " + nextSceneName);

        SceneManager.LoadScene(nextSceneName);
    }
}