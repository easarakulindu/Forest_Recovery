using UnityEngine.Events;
using UnityEngine;
using UnityEngine.InputSystem;

public class ZoneInteract : MonoBehaviour
{
    [SerializeField] private string actionMessage = "You added plant scraps to the compost.";
    [SerializeField] private string doneMessage = "Compost ready! It returns nutrients to the soil.";
    [SerializeField] private int timesNeeded = 3;

    private bool inside;
    private int done;
    public UnityEvent onCompleted;



    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<CharacterController>() != null) inside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<CharacterController>() != null) inside = false;
    }

    private void Update()
    {
        if (!inside || done >= timesNeeded) return;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            done++;
            string msg = done < timesNeeded
                ? actionMessage + " (" + done + "/" + timesNeeded + ")"
                : doneMessage;
            ScreenMessage.Show(msg, 4f);
            if (done == timesNeeded) onCompleted.Invoke();
        }
    }
}