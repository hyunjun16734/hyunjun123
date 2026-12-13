// 차 운전 (WheelCollider 물리): W/S 가속·브레이크·후진 · A/D 핸들 · Space 사이드브레이크 · Tab 다른 차로 · R 뒤집힌 차 세우기
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NBCar : MonoBehaviour
{
    public static readonly List<NBCar> All = new List<NBCar>();
    public static NBCar Current;

    [Header("이름 (화면 표시)")] public string displayName = "차";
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
    public bool startHere;
    public Vector3 centerOfMass = new Vector3(0f, .6f, 0f);
    [Header("전조등 (밤에 켜짐)")] public Light[] headlights;
    [HideInInspector] public bool aiDrive;          // NBTraffic이 운전 중
    [HideInInspector] public float aiThrottle, aiSteer;

    Rigidbody rb;
    static int switchFrame = -1;

    void Awake() { rb = GetComponent<Rigidbody>(); rb.centerOfMass = centerOfMass; }
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); if (Current == this) Current = null; }
    void Start()
    {
        if (startHere || Current == null) Current = this;
    }

    public float SpeedKmh { get { return Vector3.Dot(Vel, transform.forward) * 3.6f; } }

    Vector3 Vel
    {
#if UNITY_6000_0_OR_NEWER
        get { return rb.linearVelocity; }
        set { rb.linearVelocity = value; }
#else
        get { return rb.velocity; }
        set { rb.velocity = value; }
#endif
    }

    void Update()
    {
        if (headlights != null) foreach (var h in headlights) if (h != null && h.enabled != NBDayNight.IsNight) h.enabled = NBDayNight.IsNight;
        if (Current != this) return;
        if (NBInput.Pressed(NBInput.K.Tab) && All.Count > 1 && switchFrame != Time.frameCount)
        {
            switchFrame = Time.frameCount;
            int i = All.IndexOf(this);
            Current = All[(i + 1) % All.Count];
        }
        if (NBInput.Pressed(NBInput.K.R))
        {
            transform.position += Vector3.up * 1.5f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vel = Vector3.zero; rb.angularVelocity = Vector3.zero;
        }
    }

    void FixedUpdate()
    {
        if (wheels == null) return;
        bool me = Current == this;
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
        float steerAng = st * maxSteer * Mathf.Lerp(1f, .35f, Mathf.Clamp01(Mathf.Abs(v) / 90f));

        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            w.motorTorque = drive[i] && nDrive > 0 ? motor / nDrive : 0f;
            w.brakeTorque = brake + (hand && !steer[i] ? brakeTorque * 2f : 0f);
            if (steer[i]) w.steerAngle = steerAng;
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
