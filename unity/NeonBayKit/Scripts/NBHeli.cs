// 헬리콥터: Space 위로 · C(또는 Ctrl) 아래로 · W/S 앞뒤 · A/D 돌기 · Q/E 옆으로
// 타면 날개가 천천히 돌기 시작해서 다 돌면 뜰 수 있음 · 내리면 엔진이 꺼지고 땅으로 내려옴
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NBHeli : NBControl
{
    public Transform body;            // 기울어지는 몸체 (보이는 부분)
    public Transform rotor, tailRotor;
    public float maxSpeed = 55f, climb = 9f, yawDeg = 70f, strafe = 14f;

    Rigidbody rb; float spin; Vector3 tilt; AudioSource src;

    public override float SpeedKmh { get { return GetVel(rb).magnitude * 3.6f; } }
    public override float CamBack { get { return 15f; } }
    public override float CamHeight { get { return 5f; } }
    public override string Help
    {
        get
        {
            string s = "Space 위로   C 아래로   W/S 앞뒤   A/D 돌기   Q/E 옆으로";
            if (GetComponent<NBWeapon>() != null) s += "   G 기관포";
            if (spin < .95f && Me) s += "\n(날개가 다 돌 때까지 잠깐 기다려요 " + Mathf.RoundToInt(spin * 100f) + "%)";
            return s;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        src = gameObject.AddComponent<AudioSource>(); src.clip = MakeChop(); src.loop = true; src.spatialBlend = 1f; src.minDistance = 10f; src.maxDistance = 400f;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        bool me = Me;
        spin = Mathf.MoveTowards(spin, me ? 1f : 0f, dt * (me ? .35f : .15f));
        bool fly = spin > .95f;
        rb.useGravity = !fly;
        if (!fly) { tilt = Vector3.Lerp(tilt, Vector3.zero, dt * 2f); return; }

        float f = NBInput.Axis(NBInput.K.Down, NBInput.K.Up), s = NBInput.Axis(NBInput.K.Q, NBInput.K.E);
        float y = (NBInput.Held(NBInput.K.Space) ? 1f : 0f) - (NBInput.Held(NBInput.K.C) ? 1f : 0f);
        Vector3 fw = transform.forward; fw.y = 0f; fw.Normalize(); Vector3 rt = Vector3.Cross(Vector3.up, fw);
        Vector3 want = fw * f * maxSpeed + rt * s * strafe + Vector3.up * y * climb;
        Vector3 v = GetVel(rb);
        SetVel(rb, Vector3.Lerp(v, want, dt * (Mathf.Abs(f) > .01f ? .55f : 1.1f)));
        var av = rb.angularVelocity; av.y = Mathf.Lerp(av.y, NBInput.Axis(NBInput.K.Left, NBInput.K.Right) * yawDeg * Mathf.Deg2Rad, dt * 3f); rb.angularVelocity = av;
        // 보이는 몸체 기울기: 앞으로 가면 앞으로 숙이고, 돌면 옆으로 기울어짐
        Vector3 lv = transform.InverseTransformDirection(GetVel(rb));
        tilt = Vector3.Lerp(tilt, new Vector3(Mathf.Clamp(lv.z / maxSpeed * 14f, -10f, 14f), 0f, Mathf.Clamp(-lv.x / strafe * 10f - av.y * 8f, -18f, 18f)), dt * 2.5f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (rotor != null) rotor.Rotate(0f, spin * 1400f * dt, 0f, Space.Self);
        if (tailRotor != null) tailRotor.Rotate(spin * 2200f * dt, 0f, 0f, Space.Self);
        if (body != null) body.localRotation = Quaternion.Euler(tilt);
        if (spin > .05f && !src.isPlaying) src.Play();
        if (spin <= .05f && src.isPlaying) src.Stop();
        src.volume = spin * .6f; src.pitch = .5f + spin * .5f;
    }

    // "두두두" 날개 소리
    static AudioClip MakeChop()
    {
        const int rate = 22050; int n = rate; var d = new float[n]; var rnd = new System.Random(3); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate, beat = Mathf.Repeat(t * 18f, 1f), env = Mathf.Exp(-beat * 9f);
            lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * .12f; d[i] = lp * (.25f + env) * .9f;
        }
        var c = AudioClip.Create("chop", n, 1, rate, false); c.SetData(d, 0); return c;
    }
}
