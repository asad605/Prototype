using UnityEngine;
using UnityEngine.InputSystem;

// On-screen virtual joystick for mobile. Works with touch OR mouse (for testing in Editor).
// Single touch on the LEFT half of the screen activates it.
public class VirtualJoystick : MonoBehaviour
{
    public static VirtualJoystick Instance { get; private set; }

    public float radius = 95f;
    public float marginFromEdge = 130f;

    Vector2 baseCenter;      // in OnGUI (top-left origin) screen coords
    Vector2 knobOffset;      // offset from base center
    bool active;

    public Vector2 Value { get; private set; }

    static Texture2D circleTex;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // Keep anchored to bottom-left even if the screen resizes.
        baseCenter = new Vector2(marginFromEdge, Screen.height - marginFromEdge);

        Vector2 pointerInputPos;
        bool pressed, justPressed;
        ReadPointer(out pointerInputPos, out pressed, out justPressed);

        if (!pressed)
        {
            active = false;
            knobOffset = Vector2.MoveTowards(knobOffset, Vector2.zero, radius * 12f * Time.unscaledDeltaTime);
            Value = Vector2.zero;
            return;
        }

        // Input System position uses bottom-left origin; OnGUI uses top-left.
        var guiPos = new Vector2(pointerInputPos.x, Screen.height - pointerInputPos.y);

        if (justPressed && guiPos.x < Screen.width * 0.5f)
            active = true;

        if (!active) return;

        var offset = guiPos - baseCenter;
        if (offset.magnitude > radius) offset = offset.normalized * radius;
        knobOffset = offset;

        // Output value: right = +x, up = +y (so negate GUI-y)
        Value = new Vector2(offset.x / radius, -offset.y / radius);
    }

    static void ReadPointer(out Vector2 pos, out bool pressed, out bool justPressed)
    {
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            pos = ts.primaryTouch.position.ReadValue();
            pressed = true;
            justPressed = ts.primaryTouch.press.wasPressedThisFrame;
            return;
        }
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            pos = mouse.position.ReadValue();
            pressed = true;
            justPressed = mouse.leftButton.wasPressedThisFrame;
            return;
        }
        pos = Vector2.zero;
        pressed = false;
        justPressed = false;
    }

    static Texture2D GetCircleTexture()
    {
        if (circleTex != null) return circleTex;
        int size = 128;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
        };
        var cen = new Vector2(size * 0.5f, size * 0.5f);
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), cen);
            float a = Mathf.Clamp01(r - d);
            t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        t.Apply();
        circleTex = t;
        return t;
    }

    void OnGUI()
    {
        if (Time.timeScale == 0f) return; // don't show during paused menus

        var tex = GetCircleTexture();
        var old = GUI.color;

        GUI.color = new Color(1f, 1f, 1f, 0.22f);
        GUI.DrawTexture(new Rect(baseCenter.x - radius, baseCenter.y - radius, radius * 2f, radius * 2f), tex);

        float knobR = radius * 0.45f;
        GUI.color = new Color(1f, 1f, 1f, active ? 0.75f : 0.45f);
        GUI.DrawTexture(new Rect(baseCenter.x + knobOffset.x - knobR, baseCenter.y + knobOffset.y - knobR,
            knobR * 2f, knobR * 2f), tex);

        GUI.color = old;
    }
}
