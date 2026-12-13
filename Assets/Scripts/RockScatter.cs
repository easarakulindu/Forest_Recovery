using UnityEngine;

public class RockScatter : MonoBehaviour
{
    public GameObject rock;
    public int count = 40;
    public bool solid = true;

    [ContextMenu("Scatter")]
    void Scatter()
    {
#if UNITY_EDITOR
        Bounds area = GameObject.Find("Ground").GetComponent<Collider>().bounds;
        int placed = 0;
        for (int i = 0; i < count * 10 && placed < count; i++)
        {
            Vector3 start = new Vector3(Random.Range(area.min.x, area.max.x), 100f,
                                        Random.Range(area.min.z, area.max.z));
            if (!Physics.Raycast(start, Vector3.down, out RaycastHit hit, 200f)
                || hit.collider.name != "Ground") continue;

            Quaternion turn = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * rock.transform.rotation;
            GameObject r = Instantiate(rock, hit.point, turn, transform);
            r.transform.localScale = rock.transform.localScale * Random.Range(0.5f, 1.5f);
            if (solid) r.AddComponent<MeshCollider>();
            UnityEditor.Undo.RegisterCreatedObjectUndo(r, "Scatter rocks");
            placed++;
        }
#endif
    }
}