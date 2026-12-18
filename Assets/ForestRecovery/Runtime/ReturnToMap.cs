using ForestRecovery;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturnToMap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        var mission = FindFirstObjectByType<WorksiteMission>();
        if (mission == null) return;
        var go = new GameObject("ReturnToMap");
        var r = go.AddComponent<ReturnToMap>();
        mission.onMissionCompleted.AddListener(r.Go);
    }

    private void Go() { StartCoroutine(Wait()); }

    private IEnumerator Wait()
    {
        yield return new WaitForSeconds(6f);
        SceneManager.LoadScene("ForestMap");
    }
}