// 걸어 다니는 사람: W/S 앞뒤 · A/D 돌기 · Shift 뛰기 · Space 점프 · F 가까운 탈것 타기
// 몸은 기본 도형(공 · 캡슐)으로 자동으로 만들고, 걸을 때 팔다리를 흔듦
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class NBPlayer : NBControl
{
    public static NBPlayer Instance;
    public float walk = 2.2f, run = 6.5f, turnDeg = 150f, jump = 5f;
    public Color shirt = new Color(.16f, .42f, .78f), pants = new Color(.15f, .16f, .2f), skin = new Color(.86f, .67f, .52f);

    CharacterController cc;
    float vy, phase, speed;
    Transform armL, armR, legL, legR;

    public override bool IsVehicle { get { return false; } }
    public override float SpeedKmh { get { return speed * 3.6f; } }
    public override float CamBack { get { return 4.2f; } }
    public override float CamHeight { get { return 2.2f; } }
    public override string Help
    {
        get
        {
            var n = Nearest();
            return "W/S 앞뒤   A/D 돌기   Shift 뛰기   Space 점프" + (n != null ? "\nF  " + n.displayName + " 타기" : "\n(탈것 가까이 가면 F로 탈 수 있어요)");
        }
    }

    void Awake()
    {
        Instance = this; cc = GetComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = .32f; cc.center = new Vector3(0f, .9f, 0f); cc.stepOffset = .4f;
        if (transform.Find("Body") == null) BuildBody();
    }

    protected override void Update()
    {
        if (!Me) return;
        if (NBInput.Pressed(NBInput.K.F))
        {
            var n = Nearest();
            if (n != null && TrySwitch()) { Enter(n); return; }
        }
        if (NBInput.Pressed(NBInput.K.Tab) && Vehicles.Count > 0 && TrySwitch()) { Enter(Vehicles[0]); return; }

        float dt = Time.deltaTime;
        transform.Rotate(0f, NBInput.Axis(NBInput.K.Left, NBInput.K.Right) * turnDeg * dt, 0f);
        float f = NBInput.Axis(NBInput.K.Down, NBInput.K.Up);
        float want = f * (NBInput.Held(NBInput.K.Shift) ? run : walk) * (f < 0f ? .6f : 1f);
        speed = Mathf.MoveTowards(speed, want, dt * 14f);
        if (cc.isGrounded) { vy = -1f; if (NBInput.Pressed(NBInput.K.Space)) vy = jump; }
        else vy -= 9.81f * dt;
        cc.Move((transform.forward * speed + Vector3.up * vy) * dt);
        if (transform.position.y < -20f) transform.position = new Vector3(transform.position.x, 2f, transform.position.z);

        // 팔다리 흔들기
        phase += Mathf.Abs(speed) * dt * 2.6f;
        float a = Mathf.Sin(phase) * Mathf.Clamp01(Mathf.Abs(speed) / 2f) * (Mathf.Abs(speed) > 4f ? 50f : 30f);
        if (!cc.isGrounded) a = 25f;
        if (armL != null) { armL.localRotation = Quaternion.Euler(a, 0f, 0f); armR.localRotation = Quaternion.Euler(-a, 0f, 0f); legL.localRotation = Quaternion.Euler(-a, 0f, 0f); legR.localRotation = Quaternion.Euler(a, 0f, 0f); }
    }

    // 손 닿는 거리(차 크기 + 2.5m) 안에서 가장 가까운 탈것
    public NBControl Nearest()
    {
        NBControl best = null; float bd = float.MaxValue; Vector3 p = transform.position;
        foreach (var v in Vehicles)
        {
            if (v == null) continue;
            var col = v.GetComponent<Collider>(); Vector3 q = col != null ? col.ClosestPoint(p) : v.transform.position;
            float d = Vector3.Distance(new Vector3(q.x, 0f, q.z), new Vector3(p.x, 0f, p.z));
            if (d < 2.5f && d < bd) { bd = d; best = v; }
        }
        return best;
    }

    void Enter(NBControl v)
    {
        Current = v;
        gameObject.SetActive(false);   // 타는 동안 사람은 숨김
    }

    // 탈것 왼쪽 문 옆으로 내림 (막혀 있으면 오른쪽 · 위)
    public void ExitFrom(NBControl v)
    {
        var col = v.GetComponent<BoxCollider>();
        float half = col != null ? col.size.x * .5f + .9f : 2f;
        Vector3 c = v.transform.position;
        Vector3[] tries = { c - v.transform.right * half, c + v.transform.right * half, c - v.transform.forward * ((col != null ? col.size.z * .5f : 3f) + 1.2f) };
        Vector3 spot = c + Vector3.up * 3f;
        foreach (var t in tries)
        {
            Vector3 q = new Vector3(t.x, 0f, t.z); RaycastHit h;
            if (Physics.Raycast(q + Vector3.up * 60f, Vector3.down, out h, 120f, ~0, QueryTriggerInteraction.Ignore)) q.y = h.point.y + .05f;
            else q.y = Mathf.Max(0f, c.y);
            if (!Physics.CheckCapsule(q + Vector3.up * .45f, q + Vector3.up * 1.5f, .3f, ~0, QueryTriggerInteraction.Ignore)) { spot = q; break; }
        }
        cc.enabled = false; transform.position = spot; transform.rotation = Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f); cc.enabled = true;
        vy = 0f; speed = 0f;
        gameObject.SetActive(true);
        Current = this;
    }

    void BuildBody()
    {
        var body = new GameObject("Body").transform; body.SetParent(transform, false);
        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        System.Func<Color, Material> M = c => { var m = new Material(sh); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); m.color = c; return m; };
        Material mShirt = M(shirt), mPants = M(pants), mSkin = M(skin), mHair = M(new Color(.08f, .06f, .05f)), mShoe = M(new Color(.1f, .1f, .1f));
        System.Func<PrimitiveType, Transform, Vector3, Vector3, Material, Transform> P = (t, par, pos, sc, m) =>
        {
            var g = GameObject.CreatePrimitive(t); DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(par, false); g.transform.localPosition = pos; g.transform.localScale = sc; g.GetComponent<Renderer>().sharedMaterial = m; return g.transform;
        };
        P(PrimitiveType.Capsule, body, new Vector3(0f, 1.22f, 0f), new Vector3(.42f, .33f, .26f), mShirt);         // 몸통
        P(PrimitiveType.Sphere, body, new Vector3(0f, 1.66f, 0f), new Vector3(.23f, .26f, .24f), mSkin);           // 머리
        P(PrimitiveType.Sphere, body, new Vector3(0f, 1.73f, -.02f), new Vector3(.25f, .17f, .25f), mHair);        // 머리카락
        P(PrimitiveType.Capsule, body, new Vector3(0f, 1.5f, 0f), new Vector3(.1f, .06f, .1f), mSkin);             // 목
        System.Func<float, float, Transform> Limb = (x, y) => { var p = new GameObject("Joint").transform; p.SetParent(body, false); p.localPosition = new Vector3(x, y, 0f); return p; };
        armL = Limb(-.27f, 1.45f); armR = Limb(.27f, 1.45f); legL = Limb(-.11f, .9f); legR = Limb(.11f, .9f);
        foreach (var arm in new[] { armL, armR }) { P(PrimitiveType.Capsule, arm, new Vector3(0f, -.3f, 0f), new Vector3(.12f, .3f, .12f), mShirt); P(PrimitiveType.Sphere, arm, new Vector3(0f, -.62f, 0f), Vector3.one * .1f, mSkin); }
        foreach (var leg in new[] { legL, legR }) { P(PrimitiveType.Capsule, leg, new Vector3(0f, -.44f, 0f), new Vector3(.16f, .44f, .16f), mPants); P(PrimitiveType.Cube, leg, new Vector3(0f, -.86f, .06f), new Vector3(.13f, .08f, .27f), mShoe); }
    }
}
