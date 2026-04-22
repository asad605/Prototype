using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public float speed = 8f;
    public float turnSpeed = 15f;

    Rigidbody rb;
    Vector2 input;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void Update()
    {
        Vector2 kbInput = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    kbInput.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  kbInput.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbInput.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  kbInput.x -= 1f;
        }

        Vector2 joy = VirtualJoystick.Instance != null ? VirtualJoystick.Instance.Value : Vector2.zero;

        // Take whichever has larger magnitude — lets keyboard and touch coexist
        input = kbInput.sqrMagnitude >= joy.sqrMagnitude ? kbInput : joy;
        input = Vector2.ClampMagnitude(input, 1f);
    }

    void FixedUpdate()
    {
        var v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(input.x * speed, v.y, input.y * speed);

        if (input.sqrMagnitude > 0.01f)
        {
            var dir = new Vector3(input.x, 0f, input.y);
            var target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.fixedDeltaTime);
        }
    }
}
