// 전투기: Shift 엔진 세게 · C 엔진 약하게 · W 기수 올리기 · S 기수 내리기 · A/D 기울여 돌기 · G 기관포
// 활주로에서 Shift로 속도를 올리고 시속 250km를 넘으면 W로 이륙 · 높이 올라가면 바퀴를 접음
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NBJet : NBControl
{
    public Transform gear;             // 바퀴 (높이 올라가면 숨김)
    public Transform[] burners;        // 엔진 불꽃 (세기에 따라 커짐)
    public float maxSpeed = 190f, takeoff = 70f, stall = 55f;
    public float pitchDeg = 45f, rollDeg = 100f;

    Rigidbody rb; float speed, throttle; bool grounded; Vector3 homePos; Quaternion homeRot; float crashT; AudioSource src;

    public override float SpeedKmh { get { return speed * 3.6f; } }
    public override float CamBack { get { return 22f; } }
    public override float CamHeight { get { return 6f; } }
    public override bool CamFollowPitch { get { return !grounded; } }
    public override string Help
    {
        get
        {
            return "Shift 엔진 세게   C 엔진 약하게 (지금 " + Mathf.RoundToInt(throttle * 100f) + "%)\nW 기수 올리기   S 기수 내리기   A/D 기울여 돌기   G 기관포"
                + (grounded ? "\n(시속 " + Mathf.RoundToInt(takeoff * 3.6f) + "km 넘으면 W로 이륙)" : "");
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        homePos = transform.position; homeRot = transform.rotation;
        src = gameObject.AddComponent<AudioSource>(); src.clip = MakeRoar(); src.loop = true; src.spatialBlend = 1f; src.minDistance = 20f; src.maxDistance = 800f;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (crashT > 0f)
        {
            crashT -= dt;
            if (crashT <= 0f) { transform.SetPositionAndRotation(homePos, homeRot); SetVel(rb, Vector3.zero); rb.angularVelocity = Vector3.zero; speed = throttle = 0f; SetVisible(true); }
            return;
        }
        bool me = Me;
        RaycastHit h; float alt = 99f;
        // 바퀴 상자 안에서 아래로 쏨 (자기 몸에는 안 맞음)
        if (Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out h, 80f, ~0, QueryTriggerInteraction.Ignore) && h.rigidbody != rb) alt = h.distance - .3f;
        grounded = alt < .5f;

        if (me) throttle = Mathf.Clamp01(throttle + ((NBInput.Held(NBInput.K.Shift) ? 1f : 0f) - (NBInput.Held(NBInput.K.C) ? 1f : 0f)) * dt * .5f);
        else if (grounded) throttle = 0f;
        float pitchIn = me ? NBInput.Axis(NBInput.K.Down, NBInput.K.Up) : 0f, rollIn = me ? NBInput.Axis(NBInput.K.Left, NBInput.K.Right) : 0f;

        Vector3 e = transform.eulerAngles; float pitch = Mathf.DeltaAngle(0f, e.x), roll = Mathf.DeltaAngle(0f, e.z), yaw = e.y;
        float target = throttle * maxSpeed;
        speed = Mathf.MoveTowards(speed, target, dt * (target > speed ? 9f + throttle * 14f : grounded && throttle < .05f ? 14f : 6f));
        if (!grounded) speed = Mathf.Max(0f, speed + Mathf.Sin(pitch * Mathf.Deg2Rad) * 9.81f * dt);   // 올라가면 느려지고 내려가면 빨라짐

        if (grounded)
        {
            yaw += rollIn * Mathf.Lerp(30f, 8f, speed / takeoff) * dt;
            roll = Mathf.MoveTowards(roll, 0f, dt * 60f);
            float want = pitchIn > 0f && speed > takeoff ? -12f : 0f;          // 유니티는 기수 올림이 음수
            pitch = Mathf.MoveTowards(pitch, want, dt * 10f);
        }
        else
        {
            pitch -= pitchIn * pitchDeg * dt * Mathf.Cos(roll * Mathf.Deg2Rad);
            roll -= rollIn * rollDeg * dt;
            if (Mathf.Abs(rollIn) < .01f) roll = Mathf.MoveTowards(roll, 0f, dt * 25f);   // 손을 떼면 수평으로
            if (!me) { roll = Mathf.MoveTowards(roll, 20f, dt * 20f); pitch = Mathf.MoveTowards(pitch, 0f, dt * 10f); throttle = .55f; }
            roll = Mathf.Clamp(roll, -80f, 80f); pitch = Mathf.Clamp(pitch, -70f, 70f);
            yaw += -Mathf.Sin(roll * Mathf.Deg2Rad) * Mathf.Clamp(speed, 0f, 120f) * .55f * dt;
        }
        rb.MoveRotation(Quaternion.Euler(pitch, yaw, roll));
        Vector3 v = transform.forward * speed;
        float lift = Mathf.Clamp01((speed - stall * .6f) / (stall * .4f));
        if (!grounded) v += Vector3.down * (1f - lift) * 18f;                    // 너무 느리면 떨어짐
        else if (v.y < 0f) v.y = 0f;
        SetVel(rb, v); rb.angularVelocity = Vector3.zero;

        if (gear != null) gear.gameObject.SetActive(alt < 15f);
        if (burners != null) foreach (var b in burners) if (b != null) b.localScale = Vector3.one * (.2f + throttle * throttle) * (1f + Random.value * .15f);
    }

    protected override void Update()
    {
        base.Update();
        if (!src.isPlaying && throttle > .01f) src.Play();
        if (src.isPlaying && throttle <= .01f) src.Stop();
        src.volume = .2f + throttle * .6f; src.pitch = .6f + throttle * .7f;
    }

    void OnCollisionEnter(Collision c)
    {
        if (crashT > 0f) return;
        Vector3 nrm = c.contactCount > 0 ? c.GetContact(0).normal : Vector3.up; float ny = nrm.y, hit = Mathf.Abs(Vector3.Dot(c.relativeVelocity, nrm));
        float roll = Mathf.Abs(Mathf.DeltaAngle(0f, transform.eulerAngles.z));
        if (hit > 12f || (ny < .6f && speed > 8f) || (roll > 30f && speed > 20f))   // 벽에 부딪히거나 너무 세게 · 기운 채로 내리면 폭발
        {
            NBShell.Explode(transform.position, 12f, 3000f, true);
            crashT = 2.5f; speed = throttle = 0f; SetVisible(false);
        }
    }

    void SetVisible(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }

    protected override void Recover() { transform.SetPositionAndRotation(homePos, homeRot); SetVel(rb, Vector3.zero); speed = throttle = 0f; }

    // 제트 엔진 "쉬익" 소리
    static AudioClip MakeRoar()
    {
        const int rate = 22050; int n = rate * 2; var d = new float[n]; var rnd = new System.Random(9); float a = 0f, b = 0f;
        for (int i = 0; i < n; i++) { float w = (float)rnd.NextDouble() * 2f - 1f; a += (w - a) * .3f; b += (w - b) * .04f; d[i] = (a * .35f + b * 1.2f) * .6f; }
        // 반복 이음매를 부드럽게
        int f = rate / 10; for (int i = 0; i < f; i++) { float k = (float)i / f; d[i] = d[i] * k + d[n - f + i] * (1f - k); }
        var c = AudioClip.Create("jet", n - f, 1, rate, false); var dd = new float[n - f]; System.Array.Copy(d, dd, n - f); c.SetData(dd, 0); return c;
    }
}
