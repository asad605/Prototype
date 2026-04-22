using UnityEngine;

// World-space health bar built from two flat quads (bg + fill).
// Laid flat on XZ plane so a top-down camera sees it clearly.
[RequireComponent(typeof(Health))]
public class HealthBar : MonoBehaviour
{
    public Vector3 offset = new Vector3(0f, 2.3f, 0f);
    public float width = 1.6f;
    public float thickness = 0.25f;
    public Color fillColor = new Color(0.25f, 1f, 0.35f);
    public Color backgroundColor = new Color(0.08f, 0.08f, 0.08f);

    Health health;
    Transform bg;
    Transform fill;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void Start()
    {
        bg = MakeQuad(backgroundColor, "HPBar_BG");
        fill = MakeQuad(fillColor, "HPBar_Fill");
    }

    Transform MakeQuad(Color color, string name)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    void LateUpdate()
    {
        if (health == null || bg == null || fill == null) return;

        float pct = Mathf.Clamp01(health.HP / Mathf.Max(1f, health.maxHP));
        Vector3 basePos = transform.position + offset;
        var lay = Quaternion.Euler(90f, 0f, 0f);

        bg.SetPositionAndRotation(basePos, lay);
        bg.localScale = new Vector3(width, thickness, 1f);

        float leftEdge = -width * 0.5f;
        fill.SetPositionAndRotation(
            basePos + new Vector3(leftEdge + width * pct * 0.5f, 0.02f, 0f),
            lay);
        fill.localScale = new Vector3(width * pct, thickness * 0.7f, 1f);
    }

    void OnDestroy()
    {
        if (bg != null) Destroy(bg.gameObject);
        if (fill != null) Destroy(fill.gameObject);
    }
}
