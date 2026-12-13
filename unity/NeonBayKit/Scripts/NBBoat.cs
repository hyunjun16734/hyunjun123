// 배: W/S 앞뒤 · A/D 돌기 · 물 위에 떠서 살짝 흔들림
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NBBoat : NBControl
{
    public Transform hull;              // 흔들리는 보이는 부분
    public float waterY = -.3f, draft = 2f;
    public float maxSpeed = 9f, turnDeg = 12f, accel = 1.2f;

    Rigidbody rb; float speed, yawV;

    public override float SpeedKmh { get { return speed * 3.6f; } }
    public override float CamBack { get { var b = GetComponent<BoxCollider>(); return (b != null ? b.size.z * .5f : 5f) + 14f; } }
    public override float CamHeight { get { return 10f; } }
    public override string Help { get { return "W/S 앞뒤   A/D 돌기"; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); rb.useGravity = false; rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; bool me = Me;
        float f = me ? NBInput.Axis(NBInput.K.Down, NBInput.K.Up) : 0f, t = me ? NBInput.Axis(NBInput.K.Left, NBInput.K.Right) : 0f;
        speed = Mathf.MoveTowards(speed, f * maxSpeed * (f < 0f ? .4f : 1f), dt * accel);
        yawV = Mathf.MoveTowards(yawV, t * turnDeg * Mathf.Clamp01(Mathf.Abs(speed) / 2f + .2f), dt * 8f);
        rb.MoveRotation(Quaternion.Euler(0f, transform.eulerAngles.y + yawV * dt, 0f));
        SetVel(rb, transform.forward * speed);
        rb.angularVelocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (hull == null) return;
        float t = Time.time + GetInstanceID() * .1f;
        hull.localRotation = Quaternion.Euler(Mathf.Sin(t * .7f) * 1.2f, 0f, Mathf.Sin(t * .53f) * 1.8f - yawV * .15f);
        hull.localPosition = new Vector3(0f, Mathf.Sin(t * .9f) * .15f, 0f);
    }

    void OnCollisionEnter() { speed *= -.2f; }
}
