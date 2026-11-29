using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class AreaTrigger : MonoBehaviour
{
    [SerializeField] private string message = "Area reached.";
    [SerializeField] private float duration = 7f;
    [SerializeField] private bool onlyOnce = true;
    [Tooltip("Optional: this zone only works after that zone has fired.")]
    [SerializeField] private AreaTrigger requires;

    public UnityEvent onEntered;
    public UnityEvent onExited;

    private bool fired;
    public bool HasFired => fired;

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private static bool IsRanger(Collider other)
    {
        return other.GetComponent<CharacterController>() != null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsRanger(other)) return;
        Debug.Log(name + ": ranger entered");
        if (onlyOnce && fired) return;
        if (requires != null && !requires.HasFired)
        {
            Debug.Log(name + ": waiting for " + requires.name);
            return;
        }

        fired = true;
        if (!string.IsNullOrEmpty(message)) ScreenMessage.Show(message, duration);
        onEntered.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsRanger(other)) onExited.Invoke();
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.3f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}