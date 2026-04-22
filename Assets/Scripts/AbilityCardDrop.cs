using UnityEngine;

public class AbilityCardDrop : MonoBehaviour
{
    public float magnetRange = 5f;
    public float magnetSpeed = 14f;
    public float pickupRadius = 0.9f;
    public float spinSpeed = 220f;
    public float bobAmplitude = 0.2f;
    public float bobFrequency = 3f;

    Transform player;
    float baseY;
    float bobPhase;

    public static AbilityCardDrop Spawn(Vector3 position, Transform player)
    {
        var prefab = PrefabDatabase.Instance != null ? PrefabDatabase.Instance.abilityCardDrop : null;
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position + Vector3.up * 0.8f, Quaternion.identity);
            go.name = "AbilityCard";
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "AbilityCard";
            go.transform.position = position + Vector3.up * 0.8f;
            go.transform.localScale = new Vector3(0.45f, 0.6f, 0.05f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        var d = go.GetComponent<AbilityCardDrop>();
        if (d == null) d = go.AddComponent<AbilityCardDrop>();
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
                TryTriggerChoice();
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

    void TryTriggerChoice()
    {
        var ctrl = PerkChoiceController.Instance;
        if (ctrl == null)
        {
            // No choice controller — grant random directly.
            if (PlayerAbilities.Instance != null)
                PlayerAbilities.Instance.Grant(AbilityDB.RandomAbility());
            Destroy(gameObject);
            return;
        }
        // Let the controller queue this pickup
        ctrl.TriggerChoice();
        Destroy(gameObject);
    }
}
