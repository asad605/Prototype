using UnityEngine;

public class ResourceDrop : MonoBehaviour
{
    public ResourceType type;
    public int amount = 1;

    public float magnetRange = 4f;
    public float magnetSpeed = 14f;
    public float pickupRadius = 0.7f;
    public float spinSpeed = 180f;
    public float bobAmplitude = 0.15f;
    public float bobFrequency = 4f;

    Transform player;
    float baseY;
    float bobPhase;

    public void Init(ResourceType type, int amount, Transform player)
    {
        this.type = type;
        this.amount = amount;
        this.player = player;
        baseY = transform.position.y;
        bobPhase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        bobPhase += Time.deltaTime * bobFrequency;
        float bob = Mathf.Sin(bobPhase) * bobAmplitude;

        float magnetBonus = PlayerAbilities.Instance != null ? PlayerAbilities.Instance.magnetBonus : 0f;
        float effMagnet = magnetRange * (1f + magnetBonus);

        if (player != null)
        {
            var to = player.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            if (dist <= pickupRadius)
            {
                if (GameStats.Instance != null) GameStats.Instance.AddResource(type, amount);
                Destroy(gameObject);
                return;
            }

            if (dist < effMagnet)
            {
                var dir = to / Mathf.Max(0.0001f, dist);
                float t = 1f - dist / effMagnet;
                float s = Mathf.Lerp(2f, magnetSpeed, t);
                transform.position += dir * s * Time.deltaTime;
            }
        }

        var p = transform.position;
        p.y = baseY + bob;
        transform.position = p;

        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    public static ResourceDrop Spawn(Vector3 position, ResourceType type, int amount, Transform player)
    {
        var prefab = PrefabDatabase.Instance != null ? PrefabDatabase.Instance.resourceDrop : null;
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position + Vector3.up * 0.5f, Quaternion.identity);
            go.name = $"Drop_{type}";
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Drop_{type}";
            go.transform.position = position + Vector3.up * 0.5f;
            go.transform.localScale = Vector3.one * 0.35f;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            var color = ColorFor(type);
            var mat = rend.material; // instance material
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
        }

        var d = go.GetComponent<ResourceDrop>();
        if (d == null) d = go.AddComponent<ResourceDrop>();
        d.Init(type, amount, player);
        return d;
    }

    static Color ColorFor(ResourceType t) => t switch
    {
        ResourceType.Arrow   => new Color(1.00f, 0.82f, 0.20f),
        ResourceType.Crystal => new Color(0.40f, 0.85f, 1.00f),
        ResourceType.Shard   => new Color(0.85f, 0.40f, 1.00f),
        _ => Color.white,
    };
}
