// 교차로 신호등: 남북 초록 → 노랑 → 모두 빨강 → 동서 초록 → 노랑 → 모두 빨강 (모든 교차로가 같이 바뀜)
// AI 차는 CanGo()로 물어보고 빨간불이면 정지선 앞에 섬
using System.Collections.Generic;
using UnityEngine;

public class NBSignal : MonoBehaviour
{
    public static readonly List<NBSignal> All = new List<NBSignal>();
    public const float Green = 14f, Yellow = 3f, AllRed = 1.5f, Cycle = (Green + Yellow + AllRed) * 2f;

    public float stopLine = 10.5f;             // 교차로 가운데에서 정지선까지
    public Renderer[] nsRed, nsYellow, nsGreen, ewRed, ewYellow, ewGreen;
    public Material redOn, yellowOn, greenOn, lensOff;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // 0 빨강 · 1 노랑 · 2 초록
    public static int State(bool ns)
    {
        float t = Mathf.Repeat(Time.time, Cycle); if (!ns) t = Mathf.Repeat(t - Cycle * .5f, Cycle);
        return t < Green ? 2 : t < Green + Yellow ? 1 : 0;
    }

    int last = -1;
    void Update()
    {
        int s = State(true) * 3 + State(false);
        if (s == last) return; last = s;
        Show(State(true), nsRed, nsYellow, nsGreen); Show(State(false), ewRed, ewYellow, ewGreen);
    }

    void Show(int st, Renderer[] r, Renderer[] y, Renderer[] g)
    {
        Set(r, st == 0 ? redOn : lensOff); Set(y, st == 1 ? yellowOn : lensOff); Set(g, st == 2 ? greenOn : lensOff);
    }
    static void Set(Renderer[] rs, Material m) { if (rs != null) foreach (var x in rs) if (x != null) x.sharedMaterial = m; }

    // 이 위치·방향으로 가는 차가 앞 교차로를 지나가도 되는지. 안 되면 정지선까지 남은 거리
    public static bool CanGo(Vector3 pos, Vector3 dir, out float distToLine)
    {
        distToLine = 999f;
        dir.y = 0f; if (dir.sqrMagnitude < .01f) return true; dir.Normalize();
        foreach (var s in All)
        {
            Vector3 d = s.transform.position - pos; d.y = 0f;
            float along = Vector3.Dot(d, dir), side = Mathf.Abs(Vector3.Dot(d, new Vector3(dir.z, 0f, -dir.x)));
            if (along < s.stopLine - 1.5f || along > s.stopLine + 30f || side > 8f) continue;   // 이미 들어섰거나 멀거나 옆 길
            bool ns = Mathf.Abs(dir.z) > Mathf.Abs(dir.x);
            int st = State(ns);
            if (st == 2) return true;
            float line = along - s.stopLine;
            if (st == 1 && line < 6f) return true;          // 노란불인데 이미 가까우면 그냥 지나감
            distToLine = line; return false;
        }
        return true;
    }
}
