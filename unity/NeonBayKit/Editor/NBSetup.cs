// Neon Bay 도시 자동 만들기 (v3: 모든 모델 · 모든 탈것)
// - 이 폴더를 넣으면 한 번 물어보고 자동으로 만듦
// - 다시 만들려면 위쪽 메뉴: Neon Bay → 도시 만들기
//
// 지도 (위에서 본 모습 · 위쪽 = 북쪽 +Z)
//   북쪽: 할리우드 언덕 · 공항(활주로 · 터미널 · 여객기 · 전투기)
//   가운데: 시내 5×4 블록 (병원 · 경찰서 · 호텔 · 고층 타워 · 시청 …) + 신호등 + AI 교통
//   동쪽: 군부대 (탱크 · 장갑차 · 지프 · 트럭 · 공격헬기 · 대공포 · 미사일)
//   서쪽: 주택가 · 가구 전시장 · 놀이공원(관람차 · 롤러코스터) · 해변 · 바다 · 여객선
//   남쪽: 명소 공원 (그리피스 천문대 · 게티 · 디즈니 콘서트홀 · 알카트라즈 · 말리부 …)
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class NBSetup
{
    const string Root = "Assets/NeonBayKit";
    const string ScenePath = Root + "/NeonBayCity.unity";
    const string MatDir = Root + "/Generated";

    static NBSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("nb_asked3", false) || File.Exists(ScenePath) || Find("veh_fire") == null) return;
            SessionState.SetBool("nb_asked3", true);
            if (EditorUtility.DisplayDialog("Neon Bay", "도시 전체를 자동으로 만들까요?\n(시내 · 공항 · 군부대 · 놀이공원 · 바다 · 명소 · 걸어 다니는 사람)\n\n1~3분 걸려요.", "만들기", "나중에")) Build();
        };
    }

    static Dictionary<string, GameObject> models;
    static Transform city;
    static Material asphalt, walk, yellow, whiteL, grass, sand, concrete, water, redOn, whiteOn, lampOff, sigRed, sigYellow, sigGreen, sigOff, glow;
    static List<Light> streetLights;

    [MenuItem("Neon Bay/도시 만들기")]
    public static void Build()
    {
        models = null;
        if (Find("veh_fire") == null)
        {
            EditorUtility.DisplayDialog("Neon Bay", "모델을 못 찾았어요.\nNeonBayKit 폴더 안에 Models 폴더가 있는지 확인해 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(MatDir);
        try
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Progress("재질", 0f);
            asphalt = Mat("Asphalt", new Color(.17f, .17f, .18f), .85f);
            walk = Mat("Sidewalk", new Color(.62f, .61f, .58f), .9f);
            yellow = Mat("LineYellow", new Color(.95f, .75f, .1f), .7f);
            whiteL = Mat("LineWhite", new Color(.92f, .92f, .9f), .7f);
            grass = Mat("Grass", new Color(.3f, .44f, .2f), .95f);
            sand = Mat("Sand", new Color(.86f, .78f, .6f), .95f);
            concrete = Mat("Concrete", new Color(.5f, .5f, .47f), .9f);
            water = Mat("Water", new Color(.08f, .3f, .42f), .05f);
            redOn = Mat("SirenRed", new Color(1f, .1f, .08f), .3f, new Color(1f, .08f, .05f) * 6f);
            whiteOn = Mat("SirenWhite", Color.white, .3f, new Color(1f, .97f, .92f) * 6f);
            lampOff = Mat("SirenOff", new Color(.18f, .06f, .06f), .3f);
            sigRed = Mat("SignalRed", new Color(1f, .1f, .05f), .2f, new Color(1f, .06f, .03f) * 5f);
            sigYellow = Mat("SignalYellow", new Color(1f, .7f, .05f), .2f, new Color(1f, .6f, .02f) * 5f);
            sigGreen = Mat("SignalGreen", new Color(.1f, 1f, .5f), .2f, new Color(.05f, 1f, .45f) * 5f);
            sigOff = Mat("SignalOff", new Color(.08f, .08f, .08f), .3f);
            glow = Mat("Afterburner", new Color(1f, .6f, .3f), .3f, new Color(1f, .5f, .2f) * 8f);

            var root = new GameObject("Neon Bay");
            city = new GameObject("City").transform; city.SetParent(root.transform);
            streetLights = new List<Light>();

            Progress("땅 · 바다", .05f); Ground();
            Progress("시내", .1f); Downtown();
            Progress("신호등", .25f); Signals();
            Progress("공항", .35f); Airport();
            Progress("군부대", .45f); MilitaryBase();
            Progress("명소 공원", .55f); LandmarkPark();
            Progress("놀이공원 · 바다", .65f); Seaside();
            Progress("주택가 · 전시장", .72f); Residential();
            Progress("탈것 · AI 교통", .8f); var veh = Vehicles(root.transform);
            Progress("사람 · 카메라 · 해", .92f);

            // 걸어 다니는 사람 (처음엔 이 사람으로 시작 · 병원 앞)
            var p = new GameObject("나 (걷기)"); p.transform.SetParent(root.transform);
            p.transform.position = new Vector3(20f, .2f, 9f); p.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            p.AddComponent<CharacterController>(); var pl = p.AddComponent<NBPlayer>(); pl.displayName = "걷는 중"; pl.startHere = true;

            Light sun = null;
            foreach (var go in scene.GetRootGameObjects()) { var l = go.GetComponent<Light>(); if (l != null && l.type == LightType.Directional) sun = l; }
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f); sun.shadows = LightShadows.Soft; sun.intensity = 1.2f;
                var dn = sun.gameObject.AddComponent<NBDayNight>(); dn.sun = sun; dn.streetLights = streetLights.ToArray();
            }
            var cam = Camera.main;
            if (cam != null)
            {
                cam.gameObject.AddComponent<NBFollowCam>(); cam.farClipPlane = 2500f;
                cam.transform.position = new Vector3(20f, 3f, 14f); cam.transform.LookAt(new Vector3(20f, 1.4f, 9f));
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 250f; RenderSettings.fogEndDistance = 1400f;
            RenderSettings.fogColor = new Color(.72f, .78f, .85f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath)) { list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            AssetDatabase.SaveAssets();
            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog("Neon Bay", "도시 완성! 탈것 " + veh + "대\n\n위쪽 가운데 ▶ 버튼을 누르면 걸어 다닐 수 있어요.\n탈것 가까이 가서 F를 누르면 타요.\n\nW/S 앞뒤 · A/D 돌기 · F 타기/내리기 · Tab 다른 탈것 · N 낮/밤", "좋아요");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    static void Progress(string what, float t) { EditorUtility.DisplayProgressBar("Neon Bay 도시 만드는 중", what, t); }

    // ───────────────────────── 땅 ─────────────────────────
    static void Ground()
    {
        var g = Group("땅");
        Box("풀밭", g, new Vector3(250f, -.06f, 0f), new Vector3(1100f, .1f, 1300f), grass, true);
        Box("모래 해변", g, new Vector3(-245f, -.05f, 0f), new Vector3(90f, .1f, 1300f), sand, true);
        Box("바다", g, new Vector3(-790f, -.35f, 0f), new Vector3(1000f, .1f, 1300f), water, false);
        Box("바다 밑", g, new Vector3(-790f, -6f, 0f), new Vector3(1000f, .2f, 1300f), sand, true);
        // 바다 가장자리 벽 (보이지 않음 · 사람이 물에 빠지지 않게)
        var wall = Box("물가", g, new Vector3(-291f, 0f, 0f), new Vector3(2f, 3f, 1300f), sand, true); wall.GetComponent<Renderer>().enabled = false;
        // 할리우드 언덕 (북쪽)
        var hill = Hill("할리우드 언덕", g, new Vector3(150f, -30f, 600f), new Vector3(420f, 80f, 150f));
        string word = "HOLLYWOOD";
        for (int k = 0; k < word.Length; k++)
        {
            float x = 150f + (k - 4) * 16f, z = 575f;
            var L = Place("hs_" + word[k], new Vector3(x, GroundY(x, z) - 1.2f + (k % 3 == 1 ? .8f : 0f), z), 180f, g);
            if (L != null) L.name = "할리우드 글자 " + word[k];
        }
        if (hill != null) for (int i = 0; i < 70; i++)
        {
            float x = Random.Range(-20f, 320f), z = Random.Range(585f, 650f);
            Place(i % 3 == 0 ? "oak" : i % 3 == 1 ? "shrub" : "cypress", new Vector3(x, GroundY(x, z) - .1f, z), Random.Range(0f, 360f), g);
        }
    }

    // ───────────────────────── 시내 ─────────────────────────
    const float CELL = 60f, BLK = 46f;
    const int NX = 5, NZ = 4;            // 블록 수 → 도로는 x = 0,60,…,300 · z = 0,60,…,240
    static void Downtown()
    {
        var g = Group("시내");
        float X1 = NX * CELL, Z1 = NZ * CELL;
        Box("시내 도로", g, new Vector3(X1 * .5f, -.04f, Z1 * .5f), new Vector3(X1 + 14f, .1f, Z1 + 14f), asphalt, true);
        // 바깥으로 이어지는 길: 동쪽(군부대) · 북쪽(공항) · 서쪽(놀이공원) · 남쪽(명소 공원)
        Box("군부대 가는 길", g, new Vector3(X1 + 60f, -.04f, 120f), new Vector3(120f, .1f, 14f), asphalt, true);
        Box("공항 가는 길", g, new Vector3(120f, -.04f, Z1 + 30f), new Vector3(14f, .1f, 60f), asphalt, true);
        Box("바닷가 가는 길", g, new Vector3(-100f, -.04f, 60f), new Vector3(200f, .1f, 14f), asphalt, true);
        Box("공원 가는 길", g, new Vector3(150f, -.04f, -30f), new Vector3(14f, .1f, 60f), asphalt, true);

        string[,] bld = {
            { "hospital", "sb_police", "sb_gas", "sb_food", "sb_gym" },
            { "sb_mall", "sb_hotel", "cityhall", "union", "sb_club" },
            { "sb_apt", "tw_usbank", "tw_pyr", "tw_spire", "tw_sf" },
            { "sb_salon", "chinese", "capitol", "stadium", "coliseum" } };
        for (int j = 0; j < NZ; j++)
            for (int i = 0; i < NX; i++)
            {
                Vector3 c = new Vector3(30f + CELL * i, 0f, 30f + CELL * j);
                Box("인도", g, c + Vector3.up * .075f, new Vector3(BLK, .15f, BLK), walk, true);
                var b = PlaceCentered(bld[j, i], c, .15f, 0f, g, BLK - 4f);
                if (b != null) MeshColliders(b);
                // 가로수 · 가로등
                for (int k = 0; k < 4; k++)
                {
                    float t = -16f + k * 10.7f;
                    foreach (var q in new[] { new Vector3(t, 0f, -21.2f), new Vector3(t, 0f, 21.2f), new Vector3(-21.2f, 0f, t), new Vector3(21.2f, 0f, t) })
                    {
                        if (Mathf.Abs(q.x) < 6f && q.z < 0f && j == 0) continue;          // 맨 아래 줄 정문 앞은 비움
                        Place((i + j + k) % 3 == 2 ? "palmdate" : "palmfan", c + q + Vector3.up * .15f, (i * 37 + j * 53 + k * 71) % 360, g);
                    }
                }
                foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) StreetLamp(c + new Vector3(sx * 21.6f, .15f, sz * 21.6f), g);
                // 소화전 · 벤치 · 쓰레기통 · 정류장 · 실외기
                Place("hydrant", c + new Vector3(-10f, .15f, -21.8f), 0f, g);
                Place("bin", c + new Vector3(10.5f, .15f, -21.9f), 0f, g);
                if ((i + j) % 2 == 0) Place("bench", c + new Vector3(4f, .15f, -22.1f), 180f, g);
                if ((i + j) % 3 == 0) Place("busstop", c + new Vector3(-4f, .15f, 22.2f), 0f, g);
                if ((i + j) % 4 == 1) Place("ac", c + new Vector3(21.8f, .15f, 8f), 90f, g);
            }
        // 차선 (가운데 노란 점선 · 교차로는 비움) · 횡단보도
        for (int r = 0; r <= NZ; r++)
            for (float t = -1f; t < X1; t += 6f)
                if (!NearGrid(t + 1.5f, X1)) Box("차선", g, new Vector3(t + 1.5f, .012f, r * CELL), new Vector3(3f, .02f, .15f), yellow, false);
        for (int r = 0; r <= NX; r++)
            for (float t = -1f; t < Z1; t += 6f)
                if (!NearGrid(t + 1.5f, Z1)) Box("차선", g, new Vector3(r * CELL, .012f, t + 1.5f), new Vector3(.15f, .02f, 3f), yellow, false);
        for (int i = 0; i <= NX; i++)
            for (int j = 0; j <= NZ; j++)
            {
                float q = i * CELL, r = j * CELL;
                for (int k = -5; k <= 5; k++)
                {
                    if (r > 0f) Box("횡단보도", g, new Vector3(q + k * 1.2f, .012f, r - 9f), new Vector3(.6f, .02f, 3f), whiteL, false);
                    if (r < Z1) Box("횡단보도", g, new Vector3(q + k * 1.2f, .012f, r + 9f), new Vector3(.6f, .02f, 3f), whiteL, false);
                    if (q > 0f) Box("횡단보도", g, new Vector3(q - 9f, .012f, r + k * 1.2f), new Vector3(3f, .02f, .6f), whiteL, false);
                    if (q < X1) Box("횡단보도", g, new Vector3(q + 9f, .012f, r + k * 1.2f), new Vector3(3f, .02f, .6f), whiteL, false);
                }
            }
    }

    static bool NearGrid(float t, float max)
    {
        for (float q = 0f; q <= max + 1f; q += CELL) if (Mathf.Abs(t - q) < 11f) return true;
        return false;
    }

    static void StreetLamp(Vector3 p, Transform g)
    {
        var lp = Place("lamp", p, 0f, g); if (lp == null) return;
        var lb = WorldBounds(lp); var lg = new GameObject("가로등 불빛"); lg.transform.SetParent(lp.transform, false);
        lg.transform.position = new Vector3(lb.center.x, lb.max.y - .4f, lb.center.z);
        var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 24f; li.intensity = 2.2f; li.color = new Color(1f, .82f, .6f); li.enabled = false;
        li.shadows = LightShadows.None;
        streetLights.Add(li);
    }

    // ───────────────────────── 신호등 ─────────────────────────
    // 교차로마다 모서리 4곳에 기둥 + 신호등 (각자 다가오는 차를 바라봄)
    static void Signals()
    {
        var g = Group("신호등");
        for (int i = 0; i <= NX; i++)
            for (int j = 0; j <= NZ; j++)
            {
                var c = new Vector3(i * CELL, 0f, j * CELL);
                var s = new GameObject("교차로 " + i + "-" + j); s.transform.SetParent(g, false); s.transform.position = c;
                var sig = s.AddComponent<NBSignal>(); sig.redOn = sigRed; sig.yellowOn = sigYellow; sig.greenOn = sigGreen; sig.lensOff = sigOff;
                var nsR = new List<Renderer>(); var nsY = new List<Renderer>(); var nsG = new List<Renderer>();
                var ewR = new List<Renderer>(); var ewY = new List<Renderer>(); var ewG = new List<Renderer>();
                // (모서리 위치, 바라보는 방향, 남북 신호인지)
                var corners = new[] {
                    new { p = new Vector3(8.2f, 0f, -8.2f), face = 180f, ns = true },    // 남쪽에서 북쪽으로 오는 차가 봄
                    new { p = new Vector3(-8.2f, 0f, 8.2f), face = 0f, ns = true },      // 북쪽에서 남쪽으로
                    new { p = new Vector3(8.2f, 0f, 8.2f), face = 90f, ns = false },     // 동쪽에서 서쪽으로
                    new { p = new Vector3(-8.2f, 0f, -8.2f), face = -90f, ns = false } };// 서쪽에서 동쪽으로
                foreach (var k in corners)
                {
                    Vector3 wp = c + k.p;
                    if (wp.x < -1f || wp.z < -1f || wp.x > NX * CELL + 1f || wp.z > NZ * CELL + 1f) continue;   // 시내 바깥 모서리는 생략
                    var pole = Place("sigpole", wp + Vector3.up * .15f, k.face + 45f, s.transform);
                    var head = Place("sighead", wp + new Vector3(0f, 4.86f + .15f, 0f), k.face, s.transform);
                    if (head == null) continue;
                    var rs = new Renderer[3];
                    for (int n = 0; n < 3; n++)
                    {
                        var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere); lens.name = n == 0 ? "빨강" : n == 1 ? "노랑" : "초록";
                        Object.DestroyImmediate(lens.GetComponent<Collider>());
                        lens.transform.SetParent(head.transform, false); lens.transform.localPosition = new Vector3(0f, .48f - n * .36f, .17f);
                        lens.transform.localScale = new Vector3(.22f, .22f, .1f);
                        var r = lens.GetComponent<Renderer>(); r.sharedMaterial = sigOff; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rs[n] = r;
                    }
                    (k.ns ? nsR : ewR).Add(rs[0]); (k.ns ? nsY : ewY).Add(rs[1]); (k.ns ? nsG : ewG).Add(rs[2]);
                }
                sig.nsRed = nsR.ToArray(); sig.nsYellow = nsY.ToArray(); sig.nsGreen = nsG.ToArray();
                sig.ewRed = ewR.ToArray(); sig.ewYellow = ewY.ToArray(); sig.ewGreen = ewG.ToArray();
            }
    }

    // ───────────────────────── 공항 (시내 북쪽) ─────────────────────────
    static void Airport()
    {
        var g = Group("공항");
        Box("계류장", g, new Vector3(320f, -.03f, 345f), new Vector3(640f, .1f, 110f), concrete, true);
        Box("활주로", g, new Vector3(340f, -.02f, 420f), new Vector3(1000f, .1f, 45f), asphalt, true);
        for (float x = -140f; x < 820f; x += 30f) Box("활주로 가운데 선", g, new Vector3(x, .04f, 420f), new Vector3(15f, .02f, .9f), whiteL, false);
        foreach (float z in new[] { 399.5f, 440.5f }) Box("활주로 가장자리 선", g, new Vector3(340f, .04f, z), new Vector3(1000f, .02f, .6f), whiteL, false);
        foreach (float xe in new[] { -150f, 820f }) for (int k = -7; k <= 7; k++) Box("활주로 끝 표시", g, new Vector3(xe + (xe < 0f ? 20f : -20f), .04f, 420f + k * 2.6f), new Vector3(30f, .02f, 1.5f), whiteL, false);
        MeshColliders(PlaceCentered("air_term", new Vector3(320f, 0f, 282f), -.03f, 180f, g, 0f));
        MeshColliders(PlaceCentered("air_tower", new Vector3(560f, 0f, 282f), -.03f, 0f, g, 0f));
        MeshColliders(PlaceCentered("air_hangar", new Vector3(60f, 0f, 330f), -.03f, 180f, g, 0f));
        MeshColliders(Place("jet", new Vector3(320f, 0f, 345f), 0f, g));          // 여객기
        Place("air_stair", new Vector3(326f, 0f, 352f), -90f, g);
        Place("air_bus", new Vector3(345f, 0f, 330f), 90f, g);
        Place("air_fuel", new Vector3(296f, 0f, 330f), 0f, g);
        Place("air_cater", new Vector3(339f, 0f, 362f), 0f, g);
        Place("air_belt", new Vector3(312f, 0f, 368f), 0f, g);
        Place("air_tug", new Vector3(320f, 0f, 378f), 180f, g);
        for (int k = 0; k < 4; k++) Place("air_cart", new Vector3(300f - k * 4.5f, 0f, 372f), 90f, g);
        for (int k = 0; k < 8; k++) StreetLamp(new Vector3(40f + k * 80f, 0f, 395f), g);
        // 경찰 헬기장
        Box("헬기장", g, new Vector3(150f, .03f, 330f), new Vector3(22f, .05f, 22f), asphalt, false);
        Box("헬기장 H", g, new Vector3(146f, .07f, 330f), new Vector3(1.2f, .02f, 9f), whiteL, false);
        Box("헬기장 H", g, new Vector3(154f, .07f, 330f), new Vector3(1.2f, .02f, 9f), whiteL, false);
        Box("헬기장 H", g, new Vector3(150f, .07f, 330f), new Vector3(8f, .02f, 1.2f), whiteL, false);
    }

    // ───────────────────────── 군부대 (시내 동쪽) ─────────────────────────
    static Transform milG;
    static void MilitaryBase()
    {
        var g = Group("군부대"); milG = g;
        float x0 = 420f, x1 = 720f, z0 = 0f, z1 = 240f;
        Box("부대 바닥", g, new Vector3((x0 + x1) * .5f, -.03f, (z0 + z1) * .5f), new Vector3(x1 - x0, .1f, z1 - z0), concrete, true);
        // 울타리 (3m마다 기둥 · 정문만 비움) + 보이지 않는 벽
        for (float x = x0; x <= x1; x += 3f) { Place("mil_post", new Vector3(x, 0f, z0), 0f, g); Place("mil_post", new Vector3(x, 0f, z1), 180f, g); }
        for (float z = z0; z <= z1; z += 3f)
        {
            if (Mathf.Abs(z - 120f) > 9f) Place("mil_post", new Vector3(x0, 0f, z), 90f, g);
            Place("mil_post", new Vector3(x1, 0f, z), -90f, g);
        }
        foreach (var w in new[] { new[] { (x0 + x1) * .5f, z0, x1 - x0, .3f }, new[] { (x0 + x1) * .5f, z1, x1 - x0, .3f }, new[] { x1, (z0 + z1) * .5f, .3f, z1 - z0 },
                                 new[] { x0, (z0 + 111f) * .5f, .3f, 111f - z0 }, new[] { x0, (129f + z1) * .5f, .3f, z1 - 129f } })
        {
            var b = Box("울타리 벽", g, new Vector3(w[0], 1.5f, w[1]), new Vector3(w[2], 3f, w[3]), concrete, true); b.GetComponent<Renderer>().enabled = false;
        }
        Place("mil_booth", new Vector3(x0 + 6f, 0f, 111f), 90f, g);
        foreach (var p in new[] { new Vector2(x0 + 8f, z0 + 8f), new Vector2(x1 - 8f, z0 + 8f), new Vector2(x0 + 8f, z1 - 8f), new Vector2(x1 - 8f, z1 - 8f) }) MeshColliders(Place("mil_wtower", new Vector3(p.x, 0f, p.y), 0f, g));
        MeshColliders(PlaceCentered("mil_bar1", new Vector3(510f, 0f, 205f), 0f, 0f, g, 0f));
        MeshColliders(PlaceCentered("mil_bar2", new Vector3(600f, 0f, 205f), 0f, 0f, g, 0f));
        MeshColliders(PlaceCentered("mil_bar2", new Vector3(670f, 0f, 205f), 0f, 0f, g, 0f));
        MeshColliders(PlaceCentered("mil_hangar", new Vector3(660f, 0f, 60f), 0f, -90f, g, 0f));
        MeshColliders(PlaceCentered("mil_tower", new Vector3(470f, 0f, 40f), 0f, 0f, g, 0f));
        var radar = PlaceCentered("mil_radar", new Vector3(540f, 0f, 30f), 0f, 0f, g, 0f); MeshColliders(radar);
        MeshColliders(PlaceCentered("mil_bunk", new Vector3(600f, 0f, 140f), 0f, 0f, g, 0f));
        MeshColliders(PlaceCentered("mil_bunk", new Vector3(600f, 0f, 105f), 0f, 180f, g, 0f));
        foreach (var p in new[] { new Vector2(470f, 150f), new Vector2(520f, 150f) })
        {
            MeshColliders(Place("mil_sbring", new Vector3(p.x, 0f, p.y), 0f, g));
            for (int k = 0; k < 6; k++) Place("mil_sbwall", new Vector3(p.x - 5f + k * 2f, 0f, p.y - 9f), 0f, g);
        }
        for (int k = 0; k < 10; k++) Place("mil_crate", new Vector3(560f + (k % 5) * 2.6f, (k / 5) * 1.8f, 165f), (k * 23) % 30, g);
        string[] cc = { "카키", "파랑", "빨강" };
        for (int k = 0; k < 6; k++) { var ct = Place("mil_cont", new Vector3(630f + (k % 3) * 7f, (k / 3) * 2.6f, 160f), 0f, g); if (ct != null) ct.name = "컨테이너 " + cc[k % 3]; }
        // 대공포 2문 · 지대공 미사일 2기 (천천히 하늘을 둘러봄)
        foreach (var p in new[] { new Vector2(700f, 20f), new Vector2(700f, 220f) })
        {
            var a = new GameObject("대공포").transform; a.SetParent(g, false); a.position = new Vector3(p.x, 0f, p.y);
            Place("mil_aa_b", a.position, 0f, a);
            var tur = Empty("포탑", a, new Vector3(0f, .6f, 0f)); Child("mil_aa_t", tur);
            var gun = Empty("포신", tur, new Vector3(0f, 1.15f, .25f)); gun.localRotation = Quaternion.Euler(-35f, 0f, 0f); Child("mil_aa_g", gun);
            tur.gameObject.AddComponent<NBSweep>();
        }
        foreach (var p in new[] { new Vector2(440f, 210f), new Vector2(440f, 30f) })
        {
            var s = new GameObject("지대공 미사일").transform; s.SetParent(g, false); s.position = new Vector3(p.x + 10f, 0f, p.y);
            Place("mil_sam_b", s.position, 0f, s);
            var tur = Empty("회전대", s, new Vector3(0f, 1.25f, -.6f)); Child("mil_sam_t", tur);
            var rack = Empty("발사관", tur, new Vector3(0f, .75f, 0f)); rack.localRotation = Quaternion.Euler(-40f, 0f, 0f); Child("mil_sam_r", rack);
            var sw = tur.gameObject.AddComponent<NBSweep>(); sw.range = 50f; sw.period = 14f;
        }
        // 헬기 착륙장
        Box("헬기장", g, new Vector3(480f, .02f, 100f), new Vector3(24f, .05f, 24f), asphalt, false);
        Box("헬기장 H", g, new Vector3(476f, .06f, 100f), new Vector3(1.2f, .02f, 9f), whiteL, false);
        Box("헬기장 H", g, new Vector3(484f, .06f, 100f), new Vector3(1.2f, .02f, 9f), whiteL, false);
        Box("헬기장 H", g, new Vector3(480f, .06f, 100f), new Vector3(8f, .02f, 1.2f), whiteL, false);
        for (int k = 0; k < 6; k++) StreetLamp(new Vector3(440f + k * 50f, 0f, 120f + 9f), g);
    }

    // ───────────────────────── 명소 공원 (시내 남쪽) ─────────────────────────
    static void LandmarkPark()
    {
        var g = Group("명소 공원");
        string[] lm = { "griffith", "gettyv", "gettyc", "lacma", "pfa", "pepp", "zoo", "theme", "disney", "alcatraz", "ggtower",
                        "mal_pier", "mal_tune", "mal_golf", "mal_arcade", "mal_dive", "mal_lodge", "mal_vine" };
        Box("공원 길 (가로)", g, new Vector3(260f, -.035f, -60f), new Vector3(700f, .1f, 12f), asphalt, true);
        Box("공원 길 (가로)", g, new Vector3(260f, -.035f, -180f), new Vector3(700f, .1f, 12f), asphalt, true);
        Box("공원 길 (가로)", g, new Vector3(260f, -.035f, -300f), new Vector3(700f, .1f, 12f), asphalt, true);
        for (int i = 0; i < 6; i++)
        {
            float x = -30f + i * 110f;
            Box("공원 길 (세로)", g, new Vector3(x + 55f, -.035f, -240f), new Vector3(10f, .1f, 360f), asphalt, true);
        }
        for (int k = 0; k < lm.Length; k++)
        {
            int col = k % 6, row = k / 6;
            Vector3 c = new Vector3(-30f + col * 110f, 0f, -120f - row * 120f);
            Box("광장", g, c + Vector3.up * -.03f, new Vector3(96f, .1f, 100f), walk, true);
            var b = PlaceCentered(lm[k], c, 0f, 0f, g, 92f);
            if (b != null) { MeshColliders(b); b.name = Pretty(lm[k]); }
            for (int t = 0; t < 6; t++) Place(t % 2 == 0 ? "oak" : "cypress", c + new Vector3(-46f + t * 18f, 0f, 48f), t * 40f, g);
            Place("bench", c + new Vector3(10f, 0f, 46f), 180f, g); Place("bin", c + new Vector3(14f, 0f, 46f), 0f, g);
            StreetLamp(c + new Vector3(-44f, 0f, 46f), g); StreetLamp(c + new Vector3(44f, 0f, 46f), g);
        }
        for (int i = 0; i < 120; i++)   // 광장 사이 풀밭에만 풀
        {
            int c = Random.Range(0, 6); float x = -30f + c * 110f + 55f + Random.Range(-4f, 4f) * (Random.value < .5f ? 1f : -1f) + (Random.value < .5f ? 8f : -8f);
            Place("grass", new Vector3(x, 0f, Random.Range(-420f, -70f)), Random.Range(0f, 360f), g);
        }
    }

    static string Pretty(string n)
    {
        switch (n)
        {
            case "griffith": return "그리피스 천문대"; case "gettyv": return "게티 빌라"; case "gettyc": return "게티 센터"; case "lacma": return "LACMA 미술관";
            case "pfa": return "공연 예술 센터"; case "pepp": return "페퍼다인 대학"; case "zoo": return "동물원"; case "theme": return "테마 빌딩";
            case "disney": return "디즈니 콘서트홀"; case "alcatraz": return "알카트라즈"; case "ggtower": return "금문교 탑";
            case "mal_pier": return "말리부 피어"; case "mal_tune": return "말리부 튠업"; case "mal_golf": return "말리부 미니골프";
            case "mal_arcade": return "말리부 오락실"; case "mal_dive": return "말리부 다이빙숍"; case "mal_lodge": return "말리부 산장"; case "mal_vine": return "말리부 포도밭";
        }
        return n;
    }

    // ───────────────────────── 바닷가 (시내 서쪽) ─────────────────────────
    static void Seaside()
    {
        var g = Group("놀이공원 · 바닷가");
        Box("놀이공원 바닥", g, new Vector3(-155f, -.03f, 20f), new Vector3(110f, .1f, 70f), walk, true);
        // 관람차
        var wheel = new GameObject("관람차").transform; wheel.SetParent(g, false); wheel.position = new Vector3(-140f, 0f, 20f);
        MeshColliders(Place("wheelbase", wheel.position, 0f, wheel));
        var hub = Empty("바퀴 축", wheel, new Vector3(0f, 15.5f, 0f));
        var ring = Empty("바퀴", hub, Vector3.zero); Child("wheelring", ring);
        var gs = new List<Transform>();
        for (int k = 0; k < 20; k++) { var gd = Empty("곤돌라 " + (k + 1), hub, Vector3.zero); Child("gondola", gd); gs.Add(gd); }
        var fw = hub.gameObject.AddComponent<NBFerris>(); fw.ring = ring; fw.gondolas = gs.ToArray(); fw.radius = 12f;
        // 롤러코스터 (관람차 옆)
        var co = new GameObject("롤러코스터").transform; co.SetParent(g, false); co.position = new Vector3(-140f - 27.75f, 0f, 20f);
        MeshColliders(Place("coaster", co.position, 0f, co));
        var cars = new List<Transform>();
        for (int k = 0; k < 3; k++) { var c = Empty("코스터 차량 " + (k + 1), co, Vector3.zero); Child("ccar", c); cars.Add(c); }
        co.gameObject.AddComponent<NBCoaster>().cars = cars.ToArray();
        for (int k = 0; k < 10; k++) Place("palmfan", new Vector3(-205f, 0f, -120f + k * 30f), k * 31f, g);
        for (int k = 0; k < 6; k++) StreetLamp(new Vector3(-200f + k * 18f, 0f, -16f), g);
        for (int k = 0; k < 4; k++) Place("bench", new Vector3(-190f + k * 9f, 0f, -14f), 180f, g);
    }

    // ───────────────────────── 주택가 · 가구 전시장 (시내 서쪽 위) ─────────────────────────
    static void Residential()
    {
        var g = Group("주택가");
        Box("동네 길", g, new Vector3(-100f, -.035f, 180f), new Vector3(200f, .1f, 10f), asphalt, true);
        Box("동네 길", g, new Vector3(-100f, -.035f, 120f), new Vector3(10f, .1f, 120f), asphalt, true);
        string[] houses = { "hhouse1", "hhouse2", "hhouse3", "hhouse1", "hhouse2", "hhouse3" };
        for (int k = 0; k < houses.Length; k++)
        {
            float x = new[] { -180f, -140f, -60f }[k % 3], z = k < 3 ? 160f : 200f;
            var h = PlaceCentered(houses[k], new Vector3(x, 0f, z), 0f, k < 3 ? 180f : 0f, g, 0f);
            if (h != null) MeshColliders(h);
            Place("oak", new Vector3(x + 9f, 0f, z + (k < 3 ? -6f : 6f)), k * 50f, g);
            Place("shrub", new Vector3(x - 8f, 0f, z + (k < 3 ? -7f : 7f)), k * 30f, g);
        }
        // 가구 전시장: 바닥 + 벽 2면 (안을 들여다볼 수 있게)
        var show = new GameObject("가구 전시장").transform; show.SetParent(g, false); show.position = new Vector3(-60f, 0f, 220f);
        Box("전시장 바닥", show, show.position + new Vector3(0f, .05f, 0f), new Vector3(30f, .1f, 16f), walk, true);
        Box("전시장 벽", show, show.position + new Vector3(0f, 2f, 8f), new Vector3(30f, 4f, .2f), concrete, true);
        Box("전시장 벽", show, show.position + new Vector3(-15f, 2f, 0f), new Vector3(.2f, 4f, 16f), concrete, true);
        string[] fur = { "bed", "nightstand", "sofa", "tvunit", "chair", "floorlamp", "fridge", "washer", "tub", "toilet", "coffeemk", "ulamp" };
        for (int k = 0; k < fur.Length; k++) Place(fur[k], show.position + new Vector3(-12f + (k % 6) * 4.5f, .1f, k < 6 ? 4f : -2f), 0f, show);
        // 건물 외벽 · 간판 조각 전시
        string[] kit = { "fu0", "fu1", "fu2", "fu3", "fg0", "fg1", "fg2", "fg3" };
        // 옥상 설비 (실외기 · 물탱크 · 계단실)
        Place("rf_hvac", new Vector3(-40f, 0f, 275f), 0f, g); Place("rf_tank", new Vector3(-30f, 0f, 275f), 0f, g); Place("rf_stair", new Vector3(-20f, 0f, 275f), 0f, g);
        for (int k = 0; k < kit.Length; k++) Place(kit[k], new Vector3(-20f + (k % 4) * 20f, 0f, 260f + (k / 4) * 6f), 180f, g);
        Place("signbox", new Vector3(-60f, 2.5f, 211.8f), 0f, g);
    }

    // ───────────────────────── 탈것 ─────────────────────────
    struct W { public float R, sc, x; public float[] z; public bool[] st; public string m; }
    static W Wh(string m, float R, float sc, float x, params float[] zs)
    {
        var st = new bool[zs.Length]; st[0] = true;
        return new W { m = m, R = R, sc = sc, x = x, z = zs, st = st };
    }
    static W Car(float R, float x, float zf, float zr) { return Wh("veh_rwheel", R, R / .5f, x, zf, zr); }

    static int Vehicles(Transform root)
    {
        var cars = new GameObject("탈것").transform; cars.SetParent(root, false);

        // ── 긴급차 (병원 앞) ──
        var fire = Wheeled("veh_fire", "소방차", cars, Car(.5f, 1.0f, 3.0f, -1.7f), 8000f, 16000f, 14000f, 105f, new Vector3(14f, .1f, 6f), -90f);
        if (fire != null) Siren(fire, new[] {
                L(.58f, 2.93f, 4.2f, .8f, .14f, .36f), L(-.58f, 2.93f, 4.2f, .8f, .14f, .36f),
                L(1.1f, 2.25f, -4.78f, .18f, .26f, .03f), L(-1.1f, 2.25f, -4.78f, .18f, .26f, .03f),
                L(1.27f, 2.32f, 1.0f, .03f, .14f, .3f), L(-1.27f, 2.32f, 1.0f, .03f, .14f, .3f) },
                new[] { L(0f, 2.93f, 4.2f, .3f, .14f, .36f) }, new Vector3(0f, 3.4f, 4.2f));
        var amb = Wheeled("veh_ambu", "구급차", cars, Wh("veh_rwheel", .4f, .8f, .92f, 2.15f, -1.35f), 3500f, 7000f, 6000f, 130f, new Vector3(36f, .1f, 6f), -90f);
        if (amb != null) Siren(amb, AmbReds(), AmbWhites(), new Vector3(0f, 3.3f, 0f));

        // ── 주차된 승용차 (모두 타 볼 수 있음) ──
        var specs = new[] {
            new { m = "car_sedan", n = "세단", w = Car(.33f, .775f, 1.38f, -1.34f), mass = 1400f, top = 170f },
            new { m = "car_sport", n = "스포츠카", w = Car(.36f, .825f, 1.32f, -1.36f), mass = 1250f, top = 240f },
            new { m = "car_muscle", n = "머슬카", w = Car(.35f, .815f, 1.45f, -1.42f), mass = 1550f, top = 210f },
            new { m = "car_kestrel", n = "케스트렐 GT", w = Car(.36f, .82f, 1.45f, -1.35f), mass = 1300f, top = 235f },
            new { m = "car_spyder", n = "스파이더 로드스터", w = Car(.34f, .79f, 1.3f, -1.28f), mass = 1150f, top = 230f },
            new { m = "car_vortex", n = "볼텍스 슈퍼카", w = Car(.365f, .845f, 1.38f, -1.42f), mass = 1350f, top = 280f },
            new { m = "car_zephyr", n = "제퍼 하이퍼카", w = Car(.37f, .86f, 1.45f, -1.5f), mass = 1400f, top = 300f },
            new { m = "car_suv", n = "SUV", w = Car(.41f, .825f, 1.45f, -1.45f), mass = 2000f, top = 180f },
            new { m = "car_classic", n = "클래식카", w = Car(.36f, .85f, 1.55f, -1.5f), mass = 1500f, top = 160f },
            new { m = "car_van", n = "밴", w = Car(.36f, .845f, 1.62f, -1.55f), mass = 1900f, top = 150f },
            new { m = "car_taxi", n = "택시", w = Car(.33f, .775f, 1.38f, -1.34f), mass = 1400f, top = 170f },
            new { m = "car_police", n = "경찰차", w = Car(.33f, .775f, 1.38f, -1.34f), mass = 1500f, top = 200f } };
        for (int k = 0; k < specs.Length; k++)
        {
            var s = specs[k];
            // 시내 맨 아래 블록들 앞 도로 가장자리에 한 줄로 주차 (북쪽 차선 바깥쪽)
            float x = new[] { 70f, 82f, 94f, 136f, 148f, 160f, 196f, 208f, 220f, 256f, 268f, 280f }[k];   // 교차로는 피해서
            var car = Wheeled(s.m, s.n, cars, s.w, s.mass, s.mass * 2.3f, s.mass * 2f, s.top, new Vector3(x, .1f, 5.9f), -90f);
            if (car == null) continue;
            if (s.m == "car_taxi") Child("taxi_kit", car.transform.Find("Body"));
            if (s.m == "car_police") Child("pol_kit", car.transform.Find("Body"));
        }

        // ── AI 교통 ──
        float X1 = NX * CELL, Z1 = NZ * CELL;
        var outerCCW = Loop(0f, 0f, X1, Z1, true); var outerCW = Loop(0f, 0f, X1, Z1, false);
        var midCW = Loop(60f, 60f, 240f, 180f, false); var midCCW = Loop(60f, 60f, 240f, 180f, true);
        var west = Loop(0f, 0f, 120f, 120f, false); var east = Loop(180f, 120f, 300f, 240f, true);
        AI(Wheeled("car_sedan", "세단", cars, specs[0].w, 1400f, 2600f, 2500f, 170f, Vector3.zero, 0f), outerCCW, 0, .3f, 42f);
        AI(Wheeled("car_van", "밴", cars, specs[9].w, 1900f, 3000f, 2800f, 150f, Vector3.zero, 0f), outerCCW, 1, .5f, 36f);
        AI(Wheeled("car_kestrel", "케스트렐 GT", cars, specs[3].w, 1300f, 3600f, 3000f, 230f, Vector3.zero, 0f), outerCCW, 2, .4f, 46f);
        AI(Wheeled("car_suv", "SUV", cars, specs[7].w, 2000f, 4000f, 3600f, 180f, Vector3.zero, 0f), outerCCW, 3, .6f, 40f);
        AI(Wheeled("car_taxi", "택시", cars, specs[10].w, 1400f, 2600f, 2500f, 170f, Vector3.zero, 0f), outerCW, 0, .5f, 40f, "taxi_kit");
        AI(Wheeled("car_muscle", "머슬카", cars, specs[2].w, 1550f, 3400f, 3000f, 210f, Vector3.zero, 0f), outerCW, 1, .3f, 44f);
        AI(Wheeled("car_zephyr", "제퍼 하이퍼카", cars, specs[6].w, 1400f, 3800f, 3000f, 300f, Vector3.zero, 0f), outerCW, 2, .7f, 48f);
        AI(Wheeled("car_classic", "클래식카", cars, specs[8].w, 1500f, 2400f, 2500f, 160f, Vector3.zero, 0f), midCW, 0, .5f, 34f);
        AI(Wheeled("car_spyder", "스파이더 로드스터", cars, specs[4].w, 1150f, 3000f, 2600f, 230f, Vector3.zero, 0f), midCCW, 2, .5f, 42f);
        AI(Wheeled("car_sport", "스포츠카", cars, specs[1].w, 1250f, 3600f, 3000f, 240f, Vector3.zero, 0f), west, 1, .5f, 40f);
        AI(Wheeled("car_vortex", "볼텍스 슈퍼카", cars, specs[5].w, 1350f, 3800f, 3000f, 280f, Vector3.zero, 0f), east, 3, .5f, 42f);
        AI(Wheeled("cbus", "시내버스", cars, Wh("veh_rwheel", .5f, 1f, 1.07f, 3.35f, -2.85f), 9000f, 18000f, 16000f, 90f, Vector3.zero, 0f), midCCW, 0, .4f, 30f);
        var police = Wheeled("car_police", "경찰차 (순찰)", cars, specs[11].w, 1500f, 3400f, 3000f, 200f, Vector3.zero, 0f);
        if (police != null) { Child("pol_kit", police.transform.Find("Body")); AI(police, midCW, 2, .5f, 40f); }
        var amb2 = Wheeled("veh_ambu", "구급차 (출동)", cars, Wh("veh_rwheel", .4f, .8f, .92f, 2.15f, -1.35f), 3500f, 7000f, 6000f, 130f, Vector3.zero, 0f);
        if (amb2 != null) { AI(amb2, west, 3, .4f, 46f); Siren(amb2, AmbReds(), AmbWhites(), new Vector3(0f, 3.3f, 0f)).sirenOn = true; }

        // ── 군용 (군부대) ──
        for (int k = 0; k < 3; k++) Tank(cars, new Vector3(500f + k * 12f, .2f, 95f), 0f, k == 0 ? "전차" : "전차 " + (k + 1));
        Apc(cars, new Vector3(545f, .2f, 60f), 0f, "장갑차");
        Apc(cars, new Vector3(557f, .2f, 60f), 0f, "장갑차 2");
        Wheeled("veh_jeep", "군용 지프", cars, Wh("veh_mwheel", .43f, .78f, .84f, 1.33f, -1.33f), 1700f, 4200f, 3600f, 150f, new Vector3(455f, .1f, 125f), 90f);
        Wheeled("veh_jeep", "군용 지프 2", cars, Wh("veh_mwheel", .43f, .78f, .84f, 1.33f, -1.33f), 1700f, 4200f, 3600f, 150f, new Vector3(455f, .1f, 132f), 90f);
        Wheeled("veh_truck", "군용 트럭", cars, Wh("veh_mwheel", .55f, 1f, 1.0f, 2.55f, -1.35f, -2.55f), 6000f, 12000f, 10000f, 100f, new Vector3(580f, .1f, 60f), 0f);
        Wheeled("veh_truck", "군용 트럭 2", cars, Wh("veh_mwheel", .55f, 1f, 1.0f, 2.55f, -1.35f, -2.55f), 6000f, 12000f, 10000f, 100f, new Vector3(592f, .1f, 60f), 0f);

        // ── 하늘 ──
        Heli(cars, "veh_heli", "veh_heli_r", "veh_heli_t", new Vector3(0f, 3.27f, .35f), new Vector3(-.18f, 2.55f, -6.25f), "공격헬기", new Vector3(480f, .1f, 100f), 90f, true);
        Heli(cars, "veh_pheli", "veh_pheli_r", "veh_pheli_t", new Vector3(0f, 3.08f, -.15f), new Vector3(.16f, 2.35f, -6.12f), "경찰 헬기", new Vector3(150f, .1f, 330f), 180f, false);
        Jet(cars, new Vector3(-120f, 0f, 420f), 90f);

        // ── 바다 ──
        Boat(cars, new Vector3(-340f, -.35f, 40f), 0f);

        int n = 0; foreach (Transform t in cars) n++;
        foreach (var nc in cars.GetComponentsInChildren<NBCar>()) if (nc.GetComponent<NBWeapon>() == null) Headlights(nc.gameObject);
        return n;
    }

    // 사각형 길 (오른쪽 차선): ccw = 위에서 봤을 때 시계 반대 방향
    static Vector3[] Loop(float x0, float z0, float x1, float z1, bool ccw)
    {
        const float o = 3.5f;
        if (ccw) return new[] { new Vector3(x0 - o, 0, z0 - o), new Vector3(x1 + o, 0, z0 - o), new Vector3(x1 + o, 0, z1 + o), new Vector3(x0 - o, 0, z1 + o) };
        return new[] { new Vector3(x0 + o, 0, z0 + o), new Vector3(x0 + o, 0, z1 - o), new Vector3(x1 - o, 0, z1 - o), new Vector3(x1 - o, 0, z0 + o) };
    }

    // 바퀴 달린 탈것: 몸체 모델 + 바퀴(축 여러 개) + WheelCollider + 운전 스크립트
    static GameObject Wheeled(string model, string label, Transform parent, W w, float mass, float motor, float brake, float topKmh, Vector3 pos, float rotY)
    {
        var pf = Find(model); if (pf == null) return null;
        var root = new GameObject(label); root.transform.SetParent(parent, false);
        var bodyT = Empty("Body", root.transform, Vector3.zero);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(pf); body.transform.SetParent(bodyT, false);
        var b = WorldBounds(body);
        var bc = root.AddComponent<BoxCollider>(); float y0 = Mathf.Max(b.min.y, w.R * 1.15f);
        bc.center = new Vector3(b.center.x, (y0 + b.max.y) * .5f, b.center.z); bc.size = new Vector3(b.size.x, b.max.y - y0, b.size.z);
        var rb = root.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var cols = new List<WheelCollider>(); var vis = new List<Transform>(); var steer = new List<bool>(); var drive = new List<bool>();
        for (int a = 0; a < w.z.Length; a++)
            foreach (var x in new[] { -w.x, w.x })
            {
                var v = AddWheel(root, w.m, w.R, w.sc, mass, w.z.Length * 2, new Vector3(x, 0f, w.z[a]), cols, vis);
                steer.Add(w.st[a]); drive.Add(w.z.Length > 2 || !w.st[a] || mass > 5000f);
            }
        var car = root.AddComponent<NBCar>();
        car.displayName = label; car.wheels = cols.ToArray(); car.visuals = vis.ToArray(); car.steer = steer.ToArray(); car.drive = drive.ToArray();
        car.motorTorque = motor; car.brakeTorque = brake; car.topSpeedKmh = topKmh; car.maxSteer = mass > 3000f ? 30f : 34f;
        float zc = 0f; foreach (var z in w.z) zc += z; zc /= w.z.Length;
        car.centerOfMass = new Vector3(0f, w.R + (b.max.y - w.R) * .18f, zc);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        return root;
    }

    static Transform AddWheel(GameObject root, string model, float R, float sc, float mass, int count, Vector3 at, List<WheelCollider> cols, List<Transform> vis)
    {
        const float susp = .3f;
        var wgo = new GameObject(at.z > 0 ? "WheelCollider Front" : "WheelCollider Rear"); wgo.transform.SetParent(root.transform, false);
        wgo.transform.localPosition = new Vector3(at.x, R + susp * .5f, at.z);
        var wc = wgo.AddComponent<WheelCollider>(); wc.radius = R; wc.suspensionDistance = susp; wc.mass = Mathf.Max(20f, mass / 80f);
        wc.forceAppPointDistance = R * .6f;
        var sp = wc.suspensionSpring; sp.spring = mass * 9.81f / count / (susp * .5f); sp.damper = sp.spring * .08f; sp.targetPosition = .5f; wc.suspensionSpring = sp;
        var sf = wc.sidewaysFriction; sf.stiffness = 1.4f; wc.sidewaysFriction = sf;
        var ff = wc.forwardFriction; ff.stiffness = 1.3f; wc.forwardFriction = ff;
        cols.Add(wc);
        var v = new GameObject("Wheel"); v.transform.SetParent(root.transform, false); v.transform.localPosition = new Vector3(at.x, R, at.z);
        var wpf = model != null ? Find(model) : null;
        if (wpf != null)
        {
            var wm = (GameObject)PrefabUtility.InstantiatePrefab(wpf); wm.transform.SetParent(v.transform, false);
            wm.transform.localScale = Vector3.one * sc;
            if (at.x > 0f) wm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // 바퀴 바깥 면이 바깥쪽으로
        }
        vis.Add(v.transform);
        return v.transform;
    }

    // 전차: 차체 + 포탑(Q/E) + 포신 · 무한궤도(보이지 않는 바퀴 8개, 제자리 회전)
    static void Tank(Transform parent, Vector3 pos, float rotY, string label)
    {
        if (Find("veh_tank_h") == null) return;
        var root = new GameObject(label); root.transform.SetParent(parent, false);
        var body = Empty("Body", root.transform, Vector3.zero); Child("veh_tank_h", body);
        var tur = Empty("포탑", body, new Vector3(0f, 1.5f, -.3f)); Child("veh_tank_t", tur);
        var gun = Empty("포신", tur, new Vector3(0f, .42f, 1.4f)); Child("veh_tank_g", gun);
        var muz = Empty("포구", gun, new Vector3(0f, 0f, 4.8f));
        var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 1.25f, 0f); bc.size = new Vector3(3.6f, 1.5f, 7.2f);
        var tc = tur.gameObject.AddComponent<BoxCollider>(); tc.center = new Vector3(0f, .45f, -.4f); tc.size = new Vector3(3.2f, .9f, 4.2f);
        var rb = root.AddComponent<Rigidbody>(); rb.mass = 40000f; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var cols = new List<WheelCollider>(); var vis = new List<Transform>();
        foreach (var z in new[] { 2.6f, .9f, -.9f, -2.6f }) foreach (var x in new[] { -1.35f, 1.35f }) AddWheel(root, null, .45f, 1f, 40000f, 8, new Vector3(x, 0f, z), cols, vis);
        foreach (var w in cols) { var sf = w.sidewaysFriction; sf.stiffness = .7f; w.sidewaysFriction = sf; }
        var car = root.AddComponent<NBCar>(); car.displayName = label; car.wheels = cols.ToArray(); car.visuals = new Transform[0];
        car.steer = new bool[8]; car.drive = new[] { true, true, true, true, true, true, true, true };
        car.motorTorque = 90000f; car.brakeTorque = 60000f; car.topSpeedKmh = 60f; car.skidSteer = true; car.skidTurnDeg = 35f;
        car.centerOfMass = new Vector3(0f, .9f, 0f);
        var wpn = root.AddComponent<NBWeapon>(); wpn.turret = tur; wpn.muzzle = muz; wpn.reload = 1.8f; wpn.shellSpeed = 170f; wpn.blastRadius = 8f; wpn.blastForce = 3500f; wpn.recoil = 30000f;
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
    }

    // 장갑차: 8바퀴 + 포탑 기관포
    static void Apc(Transform parent, Vector3 pos, float rotY, string label)
    {
        var w = Wh("veh_mwheel", .55f, 1f, 1.2f, 2.4f, .8f, -.8f, -2.4f); w.st[1] = true;
        var root = Wheeled("veh_apc", label, parent, w, 14000f, 30000f, 24000f, 100f, pos, rotY); if (root == null) return;
        var body = root.transform.Find("Body");
        var tur = Empty("포탑", body, new Vector3(0f, 2.33f, -.4f)); Child("veh_apc_t", tur);
        var gun = Empty("포신", tur, new Vector3(0f, .32f, 1.3f)); Child("veh_apc_g", gun);
        var muz = Empty("포구", gun, new Vector3(0f, 0f, 2.8f));
        var wpn = root.AddComponent<NBWeapon>(); wpn.turret = tur; wpn.muzzle = muz; wpn.auto = true; wpn.reload = .14f; wpn.shellSpeed = 220f; wpn.shellSize = .12f; wpn.blastRadius = 2.5f; wpn.blastForce = 500f;
    }

    static void Heli(Transform parent, string bodyM, string rotorM, string tailM, Vector3 rotorAt, Vector3 tailAt, string label, Vector3 pos, float rotY, bool gun)
    {
        if (Find(bodyM) == null) return;
        var root = new GameObject(label); root.transform.SetParent(parent, false);
        var body = Empty("Body", root.transform, Vector3.zero); Child(bodyM, body);
        var rotor = Empty("주 날개", body, rotorAt); Child(rotorM, rotor);
        var tail = Empty("꼬리 날개", body, tailAt); Child(tailM, tail);
        var b = WorldBounds(body.Find(bodyM) != null ? body.Find(bodyM).gameObject : body.gameObject);
        var bc = root.AddComponent<BoxCollider>(); bc.center = b.center - root.transform.position; bc.size = b.size;
        var rb = root.AddComponent<Rigidbody>(); rb.mass = 3000f;
#if UNITY_6000_0_OR_NEWER
        rb.linearDamping = .2f;
#else
        rb.drag = .2f;
#endif
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var h = root.AddComponent<NBHeli>(); h.displayName = label; h.body = body; h.rotor = rotor; h.tailRotor = tail;
        if (gun)
        {
            var muz = Empty("기관포", body, new Vector3(0f, .95f, 3.6f));
            var wpn = root.AddComponent<NBWeapon>(); wpn.muzzle = muz; wpn.auto = true; wpn.reload = .1f; wpn.shellSpeed = 260f; wpn.shellSize = .12f; wpn.blastRadius = 3f; wpn.blastForce = 700f;
            muz.localRotation = Quaternion.Euler(6f, 0f, 0f);
        }
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
    }

    static void Jet(Transform parent, Vector3 pos, float rotY)
    {
        if (Find("veh_jet") == null) return;
        var root = new GameObject("전투기"); root.transform.SetParent(parent, false);
        var body = Empty("Body", root.transform, Vector3.zero); Child("veh_jet", body);
        var gear = Empty("바퀴", body, Vector3.zero); Child("veh_jet_gear", gear);
        var burners = new List<Transform>();
        foreach (var x in new[] { -.58f, .58f })
        {
            var f = GameObject.CreatePrimitive(PrimitiveType.Sphere); f.name = "엔진 불꽃"; Object.DestroyImmediate(f.GetComponent<Collider>());
            f.transform.SetParent(body, false); f.transform.localPosition = new Vector3(x, 1.7f, -6.7f); f.transform.localScale = Vector3.one * .2f;
            var r = f.GetComponent<Renderer>(); r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            burners.Add(f.transform);
        }
        var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 2.3f, 1f); bc.size = new Vector3(3.2f, 2.6f, 15f);
        var wc = root.AddComponent<BoxCollider>(); wc.center = new Vector3(0f, 2.5f, -1.5f); wc.size = new Vector3(11.5f, .4f, 5f);
        var gc = root.AddComponent<BoxCollider>(); gc.center = new Vector3(0f, .55f, 1.2f); gc.size = new Vector3(3f, 1.1f, 6.5f);   // 바퀴 (땅에 닿는 부분)
        #if UNITY_6000_0_OR_NEWER
        gc.sharedMaterial = new PhysicsMaterial("JetGear") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
#else
        gc.sharedMaterial = new PhysicMaterial("JetGear") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicMaterialCombine.Minimum };
#endif
        var rb = root.AddComponent<Rigidbody>(); rb.mass = 12000f;
        var j = root.AddComponent<NBJet>(); j.displayName = "전투기"; j.gear = gear; j.burners = burners.ToArray();
        var muz = Empty("기관포", body, new Vector3(-.9f, 1.7f, 7.2f));
        var wpn = root.AddComponent<NBWeapon>(); wpn.muzzle = muz; wpn.auto = true; wpn.reload = .07f; wpn.shellSpeed = 420f; wpn.shellSize = .12f; wpn.blastRadius = 3f; wpn.blastForce = 700f;
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
    }

    static void Boat(Transform parent, Vector3 pos, float rotY)
    {
        if (Find("ferry") == null) return;
        var root = new GameObject("여객선"); root.transform.SetParent(parent, false);
        var hull = Empty("Hull", root.transform, Vector3.zero); var m = Child("ferry", hull);
        if (m != null) m.transform.localPosition = new Vector3(0f, -1.8f, 0f);   // 물에 잠기는 깊이
        var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 2f, 0f); bc.size = new Vector3(18f, 6f, 36f);
        var rb = root.AddComponent<Rigidbody>(); rb.mass = 200000f;
        var bt = root.AddComponent<NBBoat>(); bt.displayName = "여객선"; bt.hull = hull; bt.maxSpeed = 9f; bt.turnDeg = 9f;
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
    }

    // 길 위 (꼭짓점 k → k+1 사이 t 지점)에 놓고 AI 운전 붙이기
    static void AI(GameObject car, Vector3[] corners, int k, float t, float kmh, string kit = null)
    {
        if (car == null) return;
        Vector3 a = corners[k % corners.Length], b = corners[(k + 1) % corners.Length], d = (b - a).normalized;
        car.transform.position = Vector3.Lerp(a, b, t) + Vector3.up * .1f;
        car.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        var ai = car.AddComponent<NBTraffic>(); ai.corners = corners; ai.cruiseKmh = kmh;
        if (kit != null) Child(kit, car.transform.Find("Body"));
    }

    // 전조등 2개 (밤에만 켜짐)
    static void Headlights(GameObject car)
    {
        var nc = car.GetComponent<NBCar>(); var bc = car.GetComponent<BoxCollider>(); if (nc == null || bc == null) return;
        var ls = new List<Light>();
        foreach (var sx in new[] { -1f, 1f })
        {
            var g = new GameObject("Headlight"); g.transform.SetParent(car.transform, false);
            g.transform.localPosition = new Vector3(sx * bc.size.x * .32f, bc.center.y - bc.size.y * .2f, bc.center.z + bc.size.z * .5f + .05f);
            g.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 70f; l.range = 32f; l.intensity = 3f; l.color = new Color(1f, .96f, .88f); l.enabled = false;
            l.shadows = LightShadows.None;
            ls.Add(l);
        }
        nc.headlights = ls.ToArray();
    }

    static LS[] AmbReds()
    {
        return new[] {
            L(1.17f, 2.91f, .765f, .07f, .1f, .2f), L(-1.17f, 2.91f, .765f, .07f, .1f, .2f),
            L(1.17f, 2.91f, -3.065f, .07f, .1f, .2f), L(-1.17f, 2.91f, -3.065f, .07f, .1f, .2f),
            L(.85f, 2.88f, .975f, .24f, .12f, .05f), L(-.85f, 2.88f, .975f, .24f, .12f, .05f),
            L(.85f, 2.86f, -3.28f, .24f, .12f, .04f), L(-.85f, 2.86f, -3.28f, .24f, .12f, .04f),
            L(.44f, 2.32f, 1.3f, .56f, .1f, .28f), L(-.44f, 2.32f, 1.3f, .56f, .1f, .28f) };
    }
    static LS[] AmbWhites() { return new[] { L(0f, 2.32f, 1.3f, .24f, .1f, .28f), L(0f, .66f, 3.33f, .3f, .06f, .03f) }; }

    struct LS { public Vector3 p, s; }
    static LS L(float x, float y, float z, float sx, float sy, float sz) { return new LS { p = new Vector3(x, y, z), s = new Vector3(sx, sy, sz) }; }

    // 경광등 조각 (+x 쪽 = right, -x 쪽 = left, 가운데 = white) + 번쩍이는 빛
    static NBSiren Siren(GameObject car, LS[] reds, LS[] whites, Vector3 lightPos)
    {
        var s = car.AddComponent<NBSiren>(); s.redOn = redOn; s.whiteOn = whiteOn; s.off = lampOff;
        var lf = new List<Renderer>(); var rt = new List<Renderer>(); var wh = new List<Renderer>();
        System.Func<LS, Renderer> mk = q =>
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "SirenLamp";
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(car.transform, false); g.transform.localPosition = q.p; g.transform.localScale = q.s;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = lampOff; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r;
        };
        foreach (var q in reds) (q.p.x > 0f ? rt : lf).Add(mk(q));
        foreach (var q in whites) wh.Add(mk(q));
        s.left = lf.ToArray(); s.right = rt.ToArray(); s.white = wh.ToArray();
        var lg = new GameObject("SirenLight"); lg.transform.SetParent(car.transform, false); lg.transform.localPosition = lightPos;
        var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 18f; li.intensity = 3f; li.enabled = false; s.flash = li;
        return s;
    }

    // ───────────────────────── 도우미 ─────────────────────────
    static GameObject Find(string name)
    {
        if (models == null)
        {
            models = new Dictionary<string, GameObject>();
            foreach (var g in AssetDatabase.FindAssets("t:Model"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var n = Path.GetFileNameWithoutExtension(p);
                if (!models.ContainsKey(n) || p.StartsWith(Root)) { var a = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (a != null) models[n] = a; }
            }
        }
        GameObject r; return models.TryGetValue(name, out r) ? r : null;
    }

    static Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(city, false); return t; }

    static Transform Empty(string name, Transform parent, Vector3 localPos)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = localPos; return t;
    }

    static GameObject Child(string model, Transform parent)
    {
        var pf = Find(model); if (pf == null || parent == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf); go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
        return go;
    }

    static GameObject Place(string name, Vector3 pos, float rotY, Transform parent)
    {
        var pf = Find(name); if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.isStatic = true; foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        return go;
    }

    // 모델의 바닥 가운데가 c에 오도록 놓기 (fit > 0이면 그 폭에 맞게 줄임)
    static GameObject PlaceCentered(string name, Vector3 c, float y, float rotY, Transform parent, float fit)
    {
        var go = Place(name, new Vector3(c.x, y, c.z), rotY, parent); if (go == null) return null;
        var b = WorldBounds(go);
        if (fit > 0f) { float m = Mathf.Max(b.size.x, b.size.z); if (m > fit) { go.transform.localScale *= fit / m; b = WorldBounds(go); } }
        go.transform.position += new Vector3(c.x - b.center.x, 0f, c.z - b.center.z);
        return go;
    }

    static float GroundY(float x, float z)
    {
        Physics.SyncTransforms();
        RaycastHit h;
        return Physics.Raycast(new Vector3(x, 500f, z), Vector3.down, out h, 1000f) ? h.point.y : 0f;
    }

    static GameObject Hill(string name, Transform parent, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = name;
        go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = size;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        go.GetComponent<Renderer>().sharedMaterial = grass; go.isStatic = true;
        return go;
    }

    static void MeshColliders(GameObject go)
    {
        if (go == null) return;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
    }

    static Material Mat(string name, Color col, float rough, Color? emit = null)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            m = new Material(sh); AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 1f - rough);
        if (emit.HasValue)
        {
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collide)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = true;
        return go;
    }

    static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(); var b = new Bounds(go.transform.position, Vector3.zero);
        for (int i = 0; i < rs.Length; i++) if (i == 0) b = rs[i].bounds; else b.Encapsulate(rs[i].bounds);
        return b;
    }
}
