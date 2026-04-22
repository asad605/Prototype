using UnityEngine;

public class SkinDrop : MonoBehaviour
{
    public float magnetRange = 5f;
    public float magnetSpeed = 14f;
    public float pickupRadius = 0.9f;
    public float spinSpeed = 220f;
    public float bobAmplitude = 0.25f;
    public float bobFrequency = 3f;

    Transform player;
    float baseY;
    float bobPhase;

    public static SkinDrop Spawn(Vector3 position, Transform player)
    {
        var prefab = PrefabDatabase.Instance != null ? PrefabDatabase.Instance.skinDrop : null;
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position + Vector3.up * 1f, Quaternion.Euler(35f, 45f, 0f));
            go.name = "SkinDrop";
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "SkinDrop";
            go.transform.position = position + Vector3.up * 1f;
            go.transform.localScale = Vector3.one * 0.55f;
            go.transform.rotation = Quaternion.Euler(35f, 45f, 0f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        var d = go.GetComponent<SkinDrop>();
        if (d == null) d = go.AddComponent<SkinDrop>();
        d.Init(player);
        return d;
    }

    public void Init(Transform player)
    {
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
                if (PlayerSkin.Instance != null) PlayerSkin.Instance.ApplyRandomExceptCurrent();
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
        transform.Rotate(new Vector3(0.4f, 1f, 0.25f).normalized, spinSpeed * Time.deltaTime, Space.World);
    }
}
