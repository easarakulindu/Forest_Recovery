using System.Collections.Generic;
using UnityEngine;

public class TreeScatter : MonoBehaviour
{
    [SerializeField] private GameObject[] prefabs;
    [SerializeField] private int count = 500;
    [SerializeField] private Vector2 areaSize = new Vector2(230f, 190f);
    [SerializeField] private float spacing = 4f;
    [SerializeField] private float margin = 3f;
    [SerializeField] private Transform[] keepOut;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnClear = 8f;
    [SerializeField] private Vector2 scaleRange = new Vector2(5f, 8f);

    [ContextMenu("Scatter")]
    public void Scatter()
    {
        Clear();
        var blocked = new List<Bounds>();
        foreach (var parent in keepOut)
        {
            if (parent == null) continue;
            foreach (var r in parent.GetComponentsInChildren<Renderer>())
            {
                var b = r.bounds;
                b.Expand(new Vector3(margin * 2f, 100f, margin * 2f));
                blocked.Add(b);
            }
        }

        var placedPos = new List<Vector2>();
        int tries = 0;
        while (placedPos.Count < count && tries < count * 50)
        {
            tries++;
            float x = Random.Range(-areaSize.x / 2f, areaSize.x / 2f);
            float z = Random.Range(-areaSize.y / 2f, areaSize.y / 2f);
            var p = new Vector2(x, z);

            bool bad = false;
            foreach (var b in blocked)
            {
                if (b.Contains(new Vector3(x, b.center.y, z))) { bad = true; break; }
            }
            if (bad) continue;

            if (spawnPoint != null &&
                Vector2.Distance(p, new Vector2(spawnPoint.position.x, spawnPoint.position.z)) < spawnClear)
                continue;

            foreach (var q in placedPos)
            {
                if (Vector2.Distance(p, q) < spacing) { bad = true; break; }
            }
            if (bad) continue;

            var tree = Instantiate(prefabs[Random.Range(0, prefabs.Length)], new Vector3(x, 0f, z),
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            tree.transform.localScale = Vector3.one * Random.Range(scaleRange.x, scaleRange.y);
            placedPos.Add(p);
        }
        Debug.Log("Placed " + placedPos.Count + " trees");
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}