using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class LocationPanel : MonoBehaviour
{
    [SerializeField] LocationManager locations;
    [SerializeField] SurfacePlacement placement;
    static readonly Rect Panel = new(8, 8, 384, 112);
#if UNITY_EDITOR
    static readonly Rect Add = new(18, 75, 206, 36);
    static readonly Rect Move = new(232, 75, 150, 36);
#else
    static readonly Rect Add = new(18, 75, 364, 36);
#endif

    static float Scale => Mathf.Min(Screen.safeArea.width / 400f,
        Application.isEditor ? 1f : Screen.safeArea.height / 470f);
    static Vector2 Origin => new(Screen.safeArea.x, Screen.height - Screen.safeArea.yMax);

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return;

        var point = pointer.position.ReadValue();
        var ui = (new Vector2(point.x, Screen.height - point.y) - Origin) / Scale;
        if (Add.Contains(ui))
            locations.AddHere();
#if UNITY_EDITOR
        else if (Move.Contains(ui))
            locations.TogglePosition();
#endif
        else if (!Panel.Contains(ui))
            placement.Place(point);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        GUI.matrix = Matrix4x4.TRS(Origin, Quaternion.identity, Vector3.one * Scale);
        Fill(Panel, new Color(0.04f, 0.1f, 0.17f, 0.94f));
        var label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
        var poi = locations.Active;
        string title = !locations.HasPosition ? "Ожидание геолокации" :
            poi == null ? "Вне зоны · размещение недоступно" : $"№{poi.id} · Наведите камеру на поверхность";
        GUI.Label(new Rect(18, 14, 364, 24), title, label);

        label.fontSize = 13;
        string nearby = locations.Nearby.Length == 0 ? "Нет меток в радиусе 150 м" :
            "Рядом   " + string.Join("    ", locations.Nearby.Select(x => $"№{x.poi.id} · {x.meters:F0} м"));
        GUI.Label(new Rect(18, 41, 364, 24), nearby, label);

        label.fontSize = 14;
        label.alignment = TextAnchor.MiddleCenter;
        Fill(Add, locations.HasPosition ? new Color(0.03f, 0.38f, 0.73f) : Color.gray);
        GUI.Label(Add, "Поставить метку здесь", label);
#if UNITY_EDITOR
        Fill(Move, new Color(0.18f, 0.29f, 0.41f));
        GUI.Label(Move, locations.Away ? "Вернуться" : "Отойти на 60 м", label);
#endif
    }

    static void Fill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
