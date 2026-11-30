using UnityEngine;

public class ObjectiveDisplay : MonoBehaviour
{
    [SerializeField] private string objective = "Reach the logging camp.";
    private GUIStyle style;

    // Called by trigger zones (On Entered) to change the objective.
    public void SetObjective(string text)
    {
        objective = text;
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(objective)) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                padding = new RectOffset(16, 16, 10, 10)
            };
            style.normal.textColor = Color.white;
        }
        string line = "Objective: " + objective;
        float w = 420f;
        float h = style.CalcHeight(new GUIContent(line), w);
        GUI.Box(new Rect(20f, Screen.height - h - 20f, w, h), line, style);
    }
}