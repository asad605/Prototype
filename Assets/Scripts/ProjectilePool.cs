using System.Collections.Generic;
using UnityEngine;

public class ProjectilePool : MonoBehaviour
{
    public static ProjectilePool Instance { get; private set; }

    public int prewarm = 64;

    readonly Stack<Projectile> pool = new();
    readonly Dictionary<int, Material> materialCache = new();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        for (int i = 0; i < prewarm; i++) pool.Push(CreateNew());
    }

    public Projectile Spawn(Vector3 position, Vector3 direction, bool fromPlayer,
        float speed, float damage, Color color)
    {
        Projectile p = pool.Count > 0 ? pool.Pop() : CreateNew();
        p.transform.SetPositionAndRotation(
            position,
            direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction.normalized) : Quaternion.identity);
        p.gameObject.SetActive(true);
        p.Init(fromPlayer, speed, damage, GetMaterial(color));
        return p;
    }

    public void Return(Projectile p)
    {
        if (p == null) return;
        p.gameObject.SetActive(false);
        pool.Push(p);
    }

    Projectile CreateNew()
    {
        var prefab = PrefabDatabase.Instance != null ? PrefabDatabase.Instance.projectile : null;
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, transform);
            go.SetActive(false);
            return go.GetComponent<Projectile>();
        }

        // Fallback if prefabs haven't been built yet.
        go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Projectile";
        go.transform.localScale = Vector3.one * 0.35f;
        go.transform.SetParent(transform, false);
        var col = go.GetComponent<Collider>();
        col.isTrigger = true;
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var p = go.AddComponent<Projectile>();
        go.SetActive(false);
        return p;
    }

    Material GetMaterial(Color color)
    {
        int key = ColorKey(color);
        if (!materialCache.TryGetValue(key, out var mat))
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            materialCache[key] = mat;
        }
        return mat;
    }

    static int ColorKey(Color c)
    {
        int r = Mathf.RoundToInt(c.r * 255f);
        int g = Mathf.RoundToInt(c.g * 255f);
        int b = Mathf.RoundToInt(c.b * 255f);
        int a = Mathf.RoundToInt(c.a * 255f);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
