// 무기: Q/E 포탑 돌리기 · G 발사 (탱크 포 · 장갑차 기관포 · 공격헬기 기관포 · 전투기 기관포)
// 포탄이 닿으면 폭발: 빛 + 불덩이 + 주변 물체를 날려 보냄
using UnityEngine;

public class NBWeapon : MonoBehaviour
{
    public Transform turret;           // Q/E로 도는 부분 (없으면 안 돎)
    public Transform muzzle;           // 포탄이 나가는 곳 (앞쪽 = +Z)
    public float turretDegPerSec = 40f;
    public float reload = 1.6f;        // 다음 발사까지 (초)
    public bool auto;                  // 누르고 있으면 연사
    public float shellSpeed = 160f;
    public float blastRadius = 7f, blastForce = 2600f;
    public float shellSize = .25f;
    public float recoil = 0f;

    NBControl owner; float cd; AudioSource src; static AudioClip boom, rat;

    void Start()
    {
        owner = GetComponent<NBControl>();
        src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.minDistance = 10f; src.maxDistance = 400f;
        if (boom == null) boom = MakeBoom(1.1f, 60f, "boom");
        if (rat == null) rat = MakeBoom(.12f, 300f, "rat");
    }

    void Update()
    {
        cd -= Time.deltaTime;
        if (owner == null || !owner.Me) return;
        if (turret != null) turret.Rotate(0f, NBInput.Axis(NBInput.K.Q, NBInput.K.E) * turretDegPerSec * Time.deltaTime, 0f, Space.Self);
        bool fire = auto ? NBInput.Held(NBInput.K.G) : NBInput.Pressed(NBInput.K.G);
        if (fire && cd <= 0f && muzzle != null) Fire();
    }

    void Fire()
    {
        cd = reload;
        var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere); shell.name = "Shell";
        shell.transform.position = muzzle.position + muzzle.forward * .6f; shell.transform.localScale = Vector3.one * shellSize;
        var r = shell.GetComponent<Renderer>(); r.material.color = new Color(1f, .8f, .3f);
        if (r.material.HasProperty("_EmissionColor")) { r.material.EnableKeyword("_EMISSION"); r.material.SetColor("_EmissionColor", new Color(1f, .6f, .2f) * 4f); }
        var rb = shell.AddComponent<Rigidbody>(); rb.mass = 1f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.useGravity = !auto;
        var myRb = GetComponent<Rigidbody>();
        NBControl.SetVel(rb, muzzle.forward * shellSpeed + (myRb != null ? NBControl.GetVel(myRb) : Vector3.zero));
        foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(shell.GetComponent<Collider>(), c);
        var s = shell.AddComponent<NBShell>(); s.radius = blastRadius; s.force = blastForce; s.big = !auto;
        Destroy(shell, 6f);
        Flash(muzzle.position + muzzle.forward * .8f, auto ? 1.5f : 4f, .06f);
        src.pitch = Random.Range(.9f, 1.1f); src.PlayOneShot(auto ? rat : boom, auto ? .5f : 1f);
        if (recoil > 0f && myRb != null) myRb.AddForceAtPosition(-muzzle.forward * recoil, muzzle.position, ForceMode.Impulse);
    }

    public static void Flash(Vector3 p, float intensity, float life)
    {
        var g = new GameObject("Flash"); g.transform.position = p;
        var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .7f, .35f); l.range = 6f + intensity * 4f; l.intensity = intensity * 3f;
        Destroy(g, life);
    }

    // 소리를 코드로 만듦 (쾅 / 탕)
    public static AudioClip MakeBoom(float len, float f0, string name)
    {
        const int rate = 22050; int n = (int)(rate * len); var d = new float[n]; var rnd = new System.Random(7); float lp = 0f; double ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n, env = Mathf.Exp(-t * 6f);
            lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * .18f; ph += 2 * System.Math.PI * f0 * (1f - t * .6f) / rate;
            d[i] = (lp * .8f + (float)System.Math.Sin(ph) * .5f) * env;
        }
        var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c;
    }
}
