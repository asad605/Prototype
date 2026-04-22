using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public abstract class EnemyBase : MonoBehaviour
{
    public float speed = 3f;
    public float preferredDistance = 8f;
    public float fireRate = 1f;
    public float firstShotDelay = 1f;

    protected Transform player;
    protected Rigidbody rb;
    float nextShotTime;

    // Slow state
    float slowMultiplier = 1f;
    float slowEndTime;
    public float CurrentSpeed => speed * slowMultiplier;

    public void ApplySlow(float factor, float duration)
    {
        factor = Mathf.Clamp01(factor);
        slowMultiplier = 1f - factor;
        slowEndTime = Mathf.Max(slowEndTime, Time.time + duration);
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.linearDamping = 6f;
    }

    protected virtual void Start()
    {
        nextShotTime = Time.time + firstShotDelay;
    }

    public void SetPlayer(Transform p) => player = p;

    void FixedUpdate()
    {
        if (player == null)
        {
            var v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(0f, v.y, 0f);
            return;
        }

        var to = player.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        var dir = dist > 0.001f ? to / dist : Vector3.forward;

        float useSpeed = CurrentSpeed;
        var vel = rb.linearVelocity;
        if (dist > preferredDistance)
            rb.linearVelocity = new Vector3(dir.x * useSpeed, vel.y, dir.z * useSpeed);
        else
            rb.linearVelocity = new Vector3(0f, vel.y, 0f);

        if (to.sqrMagnitude > 0.01f) transform.forward = dir;
    }

    void Update()
    {
        if (slowMultiplier < 1f && Time.time >= slowEndTime)
            slowMultiplier = 1f;

        if (player == null) return;
        if (Time.time >= nextShotTime)
        {
            Shoot();
            nextShotTime = Time.time + 1f / Mathf.Max(0.01f, fireRate);
        }
    }

    protected abstract void Shoot();

    protected Vector3 MuzzlePosition(Vector3 dir) => transform.position + Vector3.up * 0.4f + dir * 0.9f;
}
