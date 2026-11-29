using UnityEngine;

public class ScreenMessage : MonoBehaviour
{
    private static ScreenMessage instance;
    private string text = "";
    private float hideAt;
    private GUIStyle style;

    public static void Show(string message, float seconds = 7f)
    {
        if (instance == null)
        {
            var go = new GameObject("ScreenMessage");
            instance = go.AddComponent<ScreenMessage>();
        }
        instance.text = message;
        instance.hideAt = Time.time + seconds;
    }

    private void OnGUI()
    {
        if (Time.time > hideAt || string.IsNullOrEmpty(text)) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                padding = new RectOffset(20, 20, 14, 14)
            };
            style.normal.textColor = Color.white;
        }
        float w = Mathf.Min(Screen.width - 40f, 900f);
        float h = style.CalcHeight(new GUIContent(text), w);
        GUI.Box(new Rect((Screen.width - w) / 2f, 30f, w, h), text, style);
    }
}