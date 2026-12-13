// AI 운전: 정해진 길(꼭짓점 목록)을 오른쪽 차선으로 계속 돎 · 모퉁이 앞에서 감속 · 앞에 차가 있으면 멈춤 · 빨간불이면 정지선에 섬
// 플레이어가 Tab으로 이 차를 타면 AI는 잠시 쉼 → 내리면(다른 차로 Tab) 가까운 길로 돌아감
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(NBCar))]
public class NBTraffic : MonoBehaviour
{
    public Vector3[] corners;          // 길 꼭짓점 (반복)
    public float cruiseKmh = 38f;
    public float cornerKmh = 11f;
    public float cornerRadius = 8f;

    NBCar car;
    readonly List<Vector3> path = new List<Vector3>();
    readonly List<float> turn = new List<float>();   // 각 점에서 앞으로 꺾이는 정도 (0 = 직선)
    int idx;
    float stuckT, reverseT;

    void Start()
    {
        car = GetComponent<NBCar>();
        Build();
        idx = Nearest();
    }

    // 꼭짓점 → 모서리를 둥글게 깎은 촘촘한 점 (2.5m 간격)
    void Build()
    {
        path.Clear(); turn.Clear();
        if (corners == null || corners.Length < 2) return;
        int n = corners.Length;
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = corners[(i - 1 + n) % n], p1 = corners[i], p2 = corners[(i + 1) % n];
            Vector3 d1 = (p1 - p0).normalized, d2 = (p2 - p1).normalized;
            float r = Mathf.Min(cornerRadius, (p1 - p0).magnitude * .45f, (p2 - p1).magnitude * .45f);
            Vector3 a = p1 - d1 * r, b = p1 + d2 * r;
            // 앞 모서리 끝(이전 b)에서 a까지 직선
            Vector3 prevB = p0 + d1 * Mathf.Min(cornerRadius, (p1 - p0).magnitude * .45f);
            float len = (a - prevB).magnitude; int steps = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
            for (int k = 0; k < steps; k++) { path.Add(Vector3.Lerp(prevB, a, (float)k / steps)); turn.Add(0f); }
            // 모퉁이: 2차 베지어
            float ang = Vector3.Angle(d1, d2);
            for (int k = 0; k < 6; k++)
            {
                float t = k / 6f; Vector3 q = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * p1 + t * t * b;
                path.Add(q); turn.Add(ang);
            }
        }
    }

    int Nearest()
    {
        int best = 0; float bd = float.MaxValue; Vector3 p = transform.position, f = transform.forward;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 d = path[i] - p; d.y = 0f; float m = d.sqrMagnitude;
            if (Vector3.Dot(d, f) < 0f) m += 400f;   // 뒤쪽 점은 덜 좋아함
            if (m < bd) { bd = m; best = i; }
        }
        return best;
    }

    void FixedUpdate()
    {
        if (path.Count == 0) return;
        if (car.Me) { car.aiDrive = false; idx = -1; return; }
        if (idx < 0) idx = Nearest();
        car.aiDrive = true;

        Vector3 pos = transform.position; float v = car.SpeedKmh / 3.6f;
        // 지나간 점 넘기기
        for (int guard = 0; guard < 8; guard++)
        {
            Vector3 d = path[idx] - pos; d.y = 0f;
            if (d.magnitude < 2.5f || Vector3.Dot(d, transform.forward) < 0f) idx = (idx + 1) % path.Count; else break;
        }
        // 앞쪽 목표점 (속도가 빠를수록 멀리)
        float look = 2.5f + Mathf.Abs(v) * .2f; int ti = idx; float acc = 0f;
        while (acc < look) { int nx = (ti + 1) % path.Count; acc += (path[nx] - path[ti]).magnitude; ti = nx; if (ti == idx) break; }
        Vector3 local = transform.InverseTransformPoint(path[ti]);
        float steerDeg = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        car.aiSteer = Mathf.Clamp(steerDeg / Mathf.Max(5f, car.maxSteer), -1f, 1f);

        // 목표 속도: 모퉁이가 가까우면 줄임
        float target = cruiseKmh, ahead = 0f; int si = idx;
        for (int k = 0; k < 16; k++) { int nx = (si + 1) % path.Count; ahead += (path[nx] - path[si]).magnitude; si = nx; if (turn[si] > 30f) { target = Mathf.Lerp(cornerKmh, cruiseKmh, Mathf.Clamp01(ahead / 40f)); break; } }
        // 앞차 감지 (차 높이 1m · 폭 1.2m 공 굴리기)
        var col = GetComponent<BoxCollider>(); float half = col != null ? col.size.z * .5f : 2.5f;
        RaycastHit hit;
        Vector3 from = pos + Vector3.up * 1.0f + transform.forward * (half - .5f);
        if (Physics.SphereCast(from, .6f, transform.forward, out hit, 6f + Mathf.Abs(v) * 1.4f, ~0, QueryTriggerInteraction.Ignore)
            && hit.rigidbody != null && hit.rigidbody.gameObject != gameObject)
        {
            float gap = hit.distance; target = Mathf.Min(target, Mathf.Max(0f, (gap - 3f) * 4f));
        }
        // 신호등 (사이렌 켠 긴급차는 무시하고 천천히 지나감)
        var sir = GetComponent<NBSiren>(); bool emerg = sir != null && sir.sirenOn;
        float line;
        if (!NBSignal.CanGo(pos + transform.forward * half, transform.forward, out line))
        {
            if (emerg) target = Mathf.Min(target, 18f);
            else target = Mathf.Min(target, line < .5f ? 0f : Mathf.Sqrt(2f * 3.5f * line) * 3.6f);   // 정지선까지 부드럽게 멈춤
        }
        float kmh = car.SpeedKmh;
        if (reverseT > 0f) { reverseT -= Time.fixedDeltaTime; car.aiThrottle = -1f; car.aiSteer = -car.aiSteer; return; }
        car.aiThrottle = target < 1f ? (kmh > .5f ? -1f : 0f) : Mathf.Clamp((target - kmh) * .15f, -1f, 1f);
        // 막혀서 오래 못 가면 살짝 후진
        if (target > 5f && Mathf.Abs(kmh) < 2f) { stuckT += Time.fixedDeltaTime; if (stuckT > 4f) { stuckT = 0f; reverseT = 1.5f; } } else stuckT = 0f;
    }
}
