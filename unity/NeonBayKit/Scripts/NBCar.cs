// 바퀴 달린 탈것 (WheelCollider 물리): 승용차 · 버스 · 소방차 · 구급차 · 지프 · 트럭 · 장갑차 · 탱크(무한궤도)
// W/S 가속·브레이크·후진 · A/D 핸들 · Space 사이드브레이크
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NBCar : NBControl
{
    [Header("바퀴 (콜라이더 · 보이는 바퀴 · 조향 · 구동)")]
    public WheelCollider[] wheels;
    public Transform[] visuals;
    public bool[] steer;
    public bool[] drive;
    [Header("힘")]
    public float motorTorque = 3000f;   // 구동 바퀴 전체 합
    public float brakeTorque = 3000f;   // 바퀴 하나당
    public float maxSteer = 32f;
    public float topSpeedKmh = 140f;
    [Tooltip("탱크처럼 제자리에서 도는 무한궤도")] public bool skidSteer;
    public float skidTurnDeg = 40f;
    public Vector3 centerOfMass = new Vector3(0f, .6f, 0f);
    [Header("전조등 (밤에 켜짐)")] public Light[] headlights;
    [HideInInspector] public bool aiDrive;          // NBTraffic이 운전 중
    [HideInInspector] public float aiThrottle, aiSteer;

    Rigidbody rb;

    void Awake() { rb = GetComponent<Rigidbody>(); rb.centerOfMass = centerOfMass; }

    public override float SpeedKmh { get { return Vector3.Dot(GetVel(rb), transform.forward) * 3.6f; } }
    public override string Help
    {
        get
        {
            string s = "W/S 가속·후진   A/D " + (skidSteer ? "제자리 회전" : "핸들") + "   Space 브레이크";
            if (GetComponent<NBSiren>() != null) s += "   H 사이렌";
            if (GetComponent<NBWeapon>() != null) s += "\nQ/E 포탑 돌리기   G 발사";
            return s;
        }
    }
    public override float CamBack
    {
        get { var b = GetComponent<BoxCollider>(); return (b != null ? b.size.z * .5f : 2.5f) + 5f; }
    }
    public override float CamHeight
    {
        get { var b = GetComponent<BoxCollider>(); return 2.6f + (b != null ? b.size.z * .12f : .6f); }
    }

    protected override void Update()
    {
        base.Update();
        if (headlights != null) foreach (var h in headlights) if (h != null && h.enabled != NBDayNight.IsNight) h.enabled = NBDayNight.IsNight;
    }

    void FixedUpdate()
    {
        if (wheels == null) return;
        bool me = Me;
        bool ai = !me && aiDrive;
        float thr = me ? NBInput.Axis(NBInput.K.Down, NBInput.K.Up) : ai ? aiThrottle : 0f;
        float st = me ? NBInput.Axis(NBInput.K.Left, NBInput.K.Right) : ai ? aiSteer : 0f;
        bool hand = me ? NBInput.Held(NBInput.K.Space) : !ai;
        float v = SpeedKmh;

        int nDrive = 0; for (int i = 0; i < wheels.Length; i++) if (drive[i]) nDrive++;
        float motor = 0f, brake = 0f;
        if (thr > 0f) { if (v < -2f) brake = brakeTorque; else if (v < topSpeedKmh) motor = thr * motorTorque; }
        else if (thr < 0f) { if (v > 2f) brake = brakeTorque; else if (v > -25f) motor = thr * motorTorque * .6f; }
        else if (Mathf.Abs(v) < 3f) brake = brakeTorque * .3f;   // 가만히 있으면 살짝 잡아 둠
        float steerAng = skidSteer ? 0f : st * maxSteer * Mathf.Lerp(1f, .35f, Mathf.Clamp01(Mathf.Abs(v) / 90f));

        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            w.motorTorque = drive[i] && nDrive > 0 ? motor / nDrive : 0f;
            w.brakeTorque = brake + (hand && (skidSteer || !steer[i]) ? brakeTorque * 2f : 0f);
            if (steer[i]) w.steerAngle = steerAng;
        }
        // 무한궤도: 좌우 궤도 속도 차이 대신 차체를 직접 돌림
        if (skidSteer && Mathf.Abs(st) > .01f && !hand)
        {
            float dir = v < -1f ? -1f : 1f;
            var av = rb.angularVelocity; av.y = Mathf.MoveTowards(av.y, st * dir * skidTurnDeg * Mathf.Deg2Rad, Time.fixedDeltaTime * 3f);
            rb.angularVelocity = av;
        }
        // 빠를수록 바닥에 눌러 붙게 (뒤집힘 방지)
        rb.AddForce(-transform.up * Mathf.Abs(v) * rb.mass * .012f);
    }

    void LateUpdate()
    {
        if (wheels == null || visuals == null) return;
        for (int i = 0; i < wheels.Length && i < visuals.Length; i++)
        {
            if (visuals[i] == null) continue;
            Vector3 p; Quaternion q; wheels[i].GetWorldPose(out p, out q);
            visuals[i].SetPositionAndRotation(p, q);
        }
    }
}
