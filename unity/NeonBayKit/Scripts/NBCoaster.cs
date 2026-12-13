// 롤러코스터: 차량 3대가 선로를 따라 달림 (체인으로 올라가고 · 중력으로 내려오고 · 역에서 잠깐 섬)
using System.Collections.Generic;
using UnityEngine;

public class NBCoaster : MonoBehaviour
{
    public Transform[] cars;
    public float gap = 2.05f;
    readonly List<Vector3> pts = new List<Vector3>(); readonly List<float> cum = new List<float>();
    float L, s, v, wait = 3f, top; bool stopped = true;

    void Start()
    {
        var P = NBCoasterPath.P; int n = P.Length / 3; var raw = new Vector3[n];
        for (int i = 0; i < n; i++) raw[i] = new Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]);
        // 점 사이를 캣멀-롬 곡선으로 촘촘하게
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = raw[(i - 1 + n) % n], p1 = raw[i], p2 = raw[(i + 1) % n], p3 = raw[(i + 2) % n];
            for (int k = 0; k < 4; k++)
            {
                float t = k / 4f, t2 = t * t, t3 = t2 * t;
                pts.Add(.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        cum.Add(0f); for (int i = 1; i <= pts.Count; i++) cum.Add(cum[i - 1] + (pts[i % pts.Count] - pts[i - 1]).magnitude);
        L = cum[pts.Count]; top = -99f; foreach (var p in raw) top = Mathf.Max(top, p.y); top += .4f;
    }

    Vector3 At(float d)
    {
        d = Mathf.Repeat(d, L); int lo = 0, hi = pts.Count;
        while (hi - lo > 1) { int m = (lo + hi) / 2; if (cum[m] <= d) lo = m; else hi = m; }
        float seg = cum[lo + 1] - cum[lo], t = seg > 1e-4f ? (d - cum[lo]) / seg : 0f;
        return transform.TransformPoint(Vector3.Lerp(pts[lo], pts[(lo + 1) % pts.Count], t));
    }

    void Update()
    {
        if (L <= 0f || cars == null) return;
        float dt = Time.deltaTime, u = s / L;
        if (wait > 0f) { wait -= dt; v = 0f; }
        else if (u > .146f && u < .335f) v = 2.6f;
        else if (u > .93f || u < .07f) v = Mathf.Max(1.4f, v - dt * 3.5f);
        else v = Mathf.Max(2.6f, Mathf.Sqrt(Mathf.Max(0f, 2f * 9.8f * (top - transform.InverseTransformPoint(At(s)).y))) * .9f);
        if (!stopped && u > .05f && u < .1f) { stopped = true; wait = 4f; }
        if (u > .5f) stopped = false;
        s = Mathf.Repeat(s + v * dt, L);
        for (int i = 0; i < cars.Length; i++)
        {
            if (cars[i] == null) continue;
            float d = s - i * gap; Vector3 a = At(d), b = At(d + .4f);
            cars[i].position = a; if ((b - a).sqrMagnitude > 1e-6f) cars[i].rotation = Quaternion.LookRotation(b - a);
        }
    }
}
