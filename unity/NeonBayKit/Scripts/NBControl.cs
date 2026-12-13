// 조종할 수 있는 것(사람 · 차 · 탱크 · 헬기 · 전투기 · 배)의 공통 부분
// - Current: 지금 조종 중인 것 (카메라가 따라감)
// - F: 가까운 탈것에 타기 / 내리기 · Tab: 다른 탈것으로 바로 옮겨 타기 · R: 뒤집힌 탈것 세우기
using System.Collections.Generic;
using UnityEngine;

public abstract class NBControl : MonoBehaviour
{
    public static readonly List<NBControl> Vehicles = new List<NBControl>();
    public static NBControl Current;
    static int switchFrame = -1;

    [Header("이름 (화면 표시)")] public string displayName = "탈것";
    public bool startHere;

    public virtual bool IsVehicle { get { return true; } }
    public virtual float SpeedKmh { get { return 0f; } }
    public virtual string Help { get { return ""; } }
    public virtual float CamBack { get { return 6f; } }
    public virtual float CamHeight { get { return 3f; } }
    public virtual bool CamFollowPitch { get { return false; } }
    public bool Me { get { return Current == this; } }

    protected virtual void OnEnable() { if (IsVehicle) Vehicles.Add(this); }
    protected virtual void OnDisable() { Vehicles.Remove(this); if (Current == this) Current = null; }
    protected virtual void Start() { if (startHere || Current == null) Current = this; }

    // 한 프레임에 한 번만 갈아타기 (F 한 번에 탔다가 바로 내리는 것 방지)
    public static bool TrySwitch()
    {
        if (switchFrame == Time.frameCount) return false;
        switchFrame = Time.frameCount; return true;
    }

    protected virtual void Update()
    {
        if (!Me || !IsVehicle) return;
        if (NBInput.Pressed(NBInput.K.F) && NBPlayer.Instance != null && TrySwitch()) { NBPlayer.Instance.ExitFrom(this); return; }
        if (NBInput.Pressed(NBInput.K.Tab) && Vehicles.Count > 1 && TrySwitch())
        {
            int i = Vehicles.IndexOf(this);
            Current = Vehicles[(i + 1) % Vehicles.Count];
            return;
        }
        if (NBInput.Pressed(NBInput.K.R)) Recover();
    }

    protected virtual void Recover()
    {
        transform.position += Vector3.up * 1.5f;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        var rb = GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) { SetVel(rb, Vector3.zero); rb.angularVelocity = Vector3.zero; }
    }

    // Unity 6에서 velocity 이름이 바뀜
    public static Vector3 GetVel(Rigidbody rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
    public static void SetVel(Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
