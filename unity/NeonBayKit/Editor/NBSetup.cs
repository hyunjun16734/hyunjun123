// Neon Bay 데모 도시 자동 만들기
// - 이 폴더를 넣으면 한 번 물어보고 자동으로 만듦
// - 다시 만들려면 위쪽 메뉴: Neon Bay → 데모 도시 만들기
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NBSetup
{
    const string Root = "Assets/NeonBayKit";
    const string ScenePath = Root + "/NeonBayDemo.unity";
    const string MatDir = Root + "/Generated";

    static NBSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("nb_asked", false) || File.Exists(ScenePath) || Find("veh_fire") == null) return;
            SessionState.SetBool("nb_asked", true);
            if (EditorUtility.DisplayDialog("Neon Bay", "데모 도시를 자동으로 만들까요?\n(도로 · 병원 · 경찰서 · 야자수 · 운전 가능한 소방차)", "만들기", "나중에")) Build();
        };
    }

    [MenuItem("Neon Bay/데모 도시 만들기")]
    public static void Build()
    {
        if (Find("veh_fire") == null)
        {
            EditorUtility.DisplayDialog("Neon Bay", "모델을 못 찾았어요.\nNeonBay_FBX 폴더를 먼저 Assets에 넣어 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(MatDir);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 재질
        var asphalt = Mat("Asphalt", new Color(.17f, .17f, .18f), .85f);
        var walk = Mat("Sidewalk", new Color(.62f, .61f, .58f), .9f);
        var yellow = Mat("LineYellow", new Color(.95f, .75f, .1f), .7f);
        var whiteL = Mat("LineWhite", new Color(.92f, .92f, .9f), .7f);
        var grass = Mat("Grass", new Color(.28f, .42f, .2f), .95f);
        var redOn = Mat("SirenRed", new Color(1f, .1f, .08f), .3f, new Color(1f, .08f, .05f) * 6f);
        var whiteOn = Mat("SirenWhite", new Color(1f, 1f, 1f), .3f, new Color(1f, .97f, .92f) * 6f);
        var lampOff = Mat("SirenOff", new Color(.18f, .06f, .06f), .3f);

        var city = new GameObject("City").transform;
        var streetLights = new List<Light>();
        // 땅 · 도로 (도로 폭 14m, 60m 간격 격자) · 인도 블록 46×46
        Box("Ground", city, new Vector3(60f, -.05f, 60f), new Vector3(240f, .1f, 240f), asphalt, true);
        Box("Grass", city, new Vector3(60f, -.04f, 175f), new Vector3(240f, .1f, 50f), grass, false);
        string[] bld = { "hospital", "sb_police", "sb_hotel", "sb_mall" };
        int bi = 0;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                Vector3 c = new Vector3(30f + 60f * i, 0f, 30f + 60f * j);
                Box("Sidewalk", city, c + Vector3.up * .075f, new Vector3(46f, .15f, 46f), walk, true);
                var b = Place(bld[bi++], c + Vector3.up * .15f, 0f, city);
                if (b != null) AddBoundsCollider(b);
                // 야자수 · 가로등
                for (int k = 0; k < 4; k++)
                {
                    float t = -16f + k * 10.7f;
                    Place("palmfan", c + new Vector3(t, .15f, -21f), k * 37f, city);
                    Place("palmfan", c + new Vector3(t, .15f, 21f), k * 53f, city);
                    Place("palmfan", c + new Vector3(-21f, .15f, t), k * 71f, city);
                    Place("palmfan", c + new Vector3(21f, .15f, t), k * 29f, city);
                }
                foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                {
                    var lp = Place("lamp", c + new Vector3(sx * 21.5f, .15f, sz * 21.5f), 0f, city); if (lp == null) continue;
                    var lb = WorldBounds(lp); var lg = new GameObject("StreetLight"); lg.transform.SetParent(lp.transform, false);
                    lg.transform.position = new Vector3(lb.center.x, lb.max.y - .4f, lb.center.z);
                    var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 24f; li.intensity = 2.2f; li.color = new Color(1f, .82f, .6f); li.enabled = false;
                    streetLights.Add(li);
                }
            }
        Place("hydrant", new Vector3(26f, .15f, 8.2f), 0f, city);
        Place("bench", new Vector3(34f, .15f, 8.6f), 180f, city);
        Place("busstop", new Vector3(88f, .15f, 9f), 180f, city);
        Place("bin", new Vector3(85f, .15f, 8.4f), 0f, city);
        // 차선 (가운데 노란 점선 · 교차로는 비움)
        foreach (float r in new[] { 0f, 60f, 120f })
            for (float t = -55f; t < 175f; t += 6f)
            {
                bool cross = false; foreach (float q in new[] { 0f, 60f, 120f }) if (Mathf.Abs(t + 1.5f - q) < 9f) cross = true;
                if (cross) continue;
                Box("Line", city, new Vector3(t + 1.5f, .012f, r), new Vector3(3f, .02f, .15f), yellow, false);
                Box("Line", city, new Vector3(r, .012f, t + 1.5f), new Vector3(.15f, .02f, 3f), yellow, false);
            }
        // 횡단보도
        foreach (float q in new[] { 0f, 60f, 120f })
            foreach (float r in new[] { 0f, 60f, 120f })
                for (int k = -5; k <= 5; k++)
                {
                    Box("Cross", city, new Vector3(q + k * 1.2f, .012f, r - 9f), new Vector3(.6f, .02f, 3f), whiteL, false);
                    Box("Cross", city, new Vector3(q + 9f, .012f, r + k * 1.2f), new Vector3(3f, .02f, .6f), whiteL, false);
                }

        // 차 (모두 Tab으로 바꿔 탈 수 있음 · 소방차부터 시작)
        var cars = new GameObject("Vehicles").transform;
        var fire = Vehicle("veh_fire", "소방차", cars, .5f, 1f, 1.0f, 3.0f, -1.7f, 8000f, 16000f, 14000f, 105f, new Vector3(12f, .1f, -3.5f), 90f);
        if (fire != null)
        {
            fire.GetComponent<NBCar>().startHere = true;
            Siren(fire, redOn, whiteOn, lampOff, new[] {
                L(.58f, 2.93f, 4.2f, .8f, .14f, .36f), L(-.58f, 2.93f, 4.2f, .8f, .14f, .36f),
                L(1.1f, 2.25f, -4.78f, .18f, .26f, .03f), L(-1.1f, 2.25f, -4.78f, .18f, .26f, .03f),
                L(1.27f, 2.32f, 1.0f, .03f, .14f, .3f), L(-1.27f, 2.32f, 1.0f, .03f, .14f, .3f) },
                new[] { L(0f, 2.93f, 4.2f, .3f, .14f, .36f) }, new Vector3(0f, 3.4f, 4.2f));
        }
        var amb = Vehicle("veh_ambu", "구급차", cars, .4f, .8f, .92f, 2.15f, -1.35f, 3500f, 7000f, 6000f, 130f, new Vector3(40f, .1f, 5.75f), -90f);
        if (amb != null) Siren(amb, redOn, whiteOn, lampOff, AmbReds(), AmbWhites(), new Vector3(0f, 3.3f, 0f));
        Vehicle("car_sedan", "세단 (주차)", cars, .33f, .66f, .775f, 1.38f, -1.34f, 1400f, 2600f, 2500f, 170f, new Vector3(22f, .1f, 5.75f), -90f);
        Vehicle("car_police", "경찰차 (주차)", cars, .33f, .66f, .775f, 1.38f, -1.34f, 1500f, 3400f, 3000f, 200f, new Vector3(95f, .1f, 5.75f), -90f);
        Vehicle("car_sport", "스포츠카 (주차)", cars, .36f, .72f, .825f, 1.32f, -1.36f, 1250f, 3600f, 3000f, 230f, new Vector3(50f, .1f, 54.25f), 90f);

        // AI 교통: 오른쪽 차선으로 도는 길 4개
        var ccw = new[] { new Vector3(-3.5f, 0, -3.5f), new Vector3(123.5f, 0, -3.5f), new Vector3(123.5f, 0, 123.5f), new Vector3(-3.5f, 0, 123.5f) };   // 바깥 (왼쪽으로 돎)
        var cw = new[] { new Vector3(3.5f, 0, 3.5f), new Vector3(3.5f, 0, 116.5f), new Vector3(116.5f, 0, 116.5f), new Vector3(116.5f, 0, 3.5f) };       // 바깥 (오른쪽으로 돎)
        var blkA = new[] { new Vector3(3.5f, 0, 3.5f), new Vector3(3.5f, 0, 56.5f), new Vector3(56.5f, 0, 56.5f), new Vector3(56.5f, 0, 3.5f) };       // 병원 블록
        var blkB = new[] { new Vector3(63.5f, 0, 63.5f), new Vector3(63.5f, 0, 116.5f), new Vector3(116.5f, 0, 116.5f), new Vector3(116.5f, 0, 63.5f) };
        AI(Vehicle("car_sedan", "세단", cars, .33f, .66f, .775f, 1.38f, -1.34f, 1400f, 2600f, 2500f, 170f, Vector3.zero, 0f), ccw, 1, .5f, 40f);
        AI(Vehicle("car_van", "밴", cars, .36f, .72f, .845f, 1.62f, -1.55f, 1900f, 3000f, 2800f, 150f, Vector3.zero, 0f), ccw, 2, .3f, 34f);
        AI(Vehicle("car_kestrel", "케스트렐 GT", cars, .36f, .72f, .83f, 1.45f, -1.35f, 1300f, 3600f, 3000f, 230f, Vector3.zero, 0f), ccw, 3, .6f, 44f);
        AI(Vehicle("car_taxi", "택시", cars, .33f, .66f, .775f, 1.38f, -1.34f, 1400f, 2600f, 2500f, 170f, Vector3.zero, 0f), cw, 1, .4f, 38f);
        AI(Vehicle("car_muscle", "머슬카", cars, .35f, .7f, .815f, 1.45f, -1.42f, 1550f, 3400f, 3000f, 200f, Vector3.zero, 0f), cw, 2, .7f, 42f);
        AI(Vehicle("car_classic", "클래식카", cars, .33f, .66f, .8f, 1.5f, -1.45f, 1500f, 2400f, 2500f, 150f, Vector3.zero, 0f), blkB, 0, .5f, 32f);
        var amb2 = Vehicle("veh_ambu", "구급차 (출동)", cars, .4f, .8f, .92f, 2.15f, -1.35f, 3500f, 7000f, 6000f, 130f, Vector3.zero, 0f);
        if (amb2 != null)
        {
            AI(amb2, blkA, 1, .5f, 45f);
            Siren(amb2, redOn, whiteOn, lampOff, AmbReds(), AmbWhites(), new Vector3(0f, 3.3f, 0f)).sirenOn = true;
        }
        foreach (var nc in cars.GetComponentsInChildren<NBCar>()) Headlights(nc.gameObject);

        // 해 · 카메라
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
            cam.gameObject.AddComponent<NBFollowCam>();
            cam.transform.position = new Vector3(-2f, 6f, -3.5f); cam.transform.LookAt(new Vector3(12f, 1.5f, -3.5f));
            cam.farClipPlane = 800f;
        }
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 120f; RenderSettings.fogEndDistance = 420f;
        RenderSettings.fogColor = new Color(.72f, .78f, .85f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath)) { list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Neon Bay", "데모 도시 완성!\n위쪽 가운데 ▶ (Play) 버튼을 누르면 소방차를 운전할 수 있어요.\n\nW/S 가속·후진 · A/D 핸들 · H 사이렌 · Tab 다른 차 · N 낮/밤", "좋아요");
    }

    // ── 도우미 ──
    static GameObject Find(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Model"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
        }
        return null;
    }

    static GameObject Place(string name, Vector3 pos, float rotY, Transform parent)
    {
        var pf = Find(name); if (pf == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        return go;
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

    static void AddBoundsCollider(GameObject go)
    {
        var b = WorldBounds(go); var bc = go.AddComponent<BoxCollider>();
        bc.center = b.center - go.transform.position; bc.size = b.size;
    }

    // 차 만들기: 몸체 모델 + 바퀴 4개(veh_rwheel) + WheelCollider + 운전 스크립트
    static GameObject Vehicle(string model, string label, Transform parent, float R, float wscale, float wx, float zf, float zr,
        float mass, float motor, float brake, float topKmh, Vector3 pos, float rotY)
    {
        var pf = Find(model); if (pf == null) return null;
        var root = new GameObject(label); root.transform.SetParent(parent, false);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(pf); body.transform.SetParent(root.transform, false);
        var b = WorldBounds(body);
        var bc = root.AddComponent<BoxCollider>(); float y0 = Mathf.Max(b.min.y, R * 1.15f);
        bc.center = new Vector3(b.center.x, (y0 + b.max.y) * .5f, b.center.z); bc.size = new Vector3(b.size.x, b.max.y - y0, b.size.z);
        var rb = root.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var wpf = Find("veh_rwheel"); const float susp = .3f;
        var cols = new List<WheelCollider>(); var vis = new List<Transform>(); var steer = new List<bool>(); var drive = new List<bool>();
        foreach (var z in new[] { zf, zr })
            foreach (var x in new[] { -wx, wx })
            {
                var wgo = new GameObject(z > 0 ? "WheelCollider Front" : "WheelCollider Rear"); wgo.transform.SetParent(root.transform, false);
                wgo.transform.localPosition = new Vector3(x, R + susp * .5f, z);
                var wc = wgo.AddComponent<WheelCollider>(); wc.radius = R; wc.suspensionDistance = susp; wc.mass = Mathf.Max(20f, mass / 80f);
                wc.forceAppPointDistance = R * .6f;
                var sp = wc.suspensionSpring; sp.spring = mass * 9.81f / 4f / (susp * .5f); sp.damper = sp.spring * .08f; sp.targetPosition = .5f; wc.suspensionSpring = sp;
                var sf = wc.sidewaysFriction; sf.stiffness = 1.4f; wc.sidewaysFriction = sf;
                var ff = wc.forwardFriction; ff.stiffness = 1.3f; wc.forwardFriction = ff;
                var v = new GameObject("Wheel"); v.transform.SetParent(root.transform, false); v.transform.localPosition = new Vector3(x, R, z);
                if (wpf != null)
                {
                    var wm = (GameObject)PrefabUtility.InstantiatePrefab(wpf); wm.transform.SetParent(v.transform, false);
                    wm.transform.localScale = Vector3.one * wscale;
                    if (x > 0f) wm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // 바퀴 바깥 면이 바깥쪽으로
                }
                cols.Add(wc); vis.Add(v.transform); steer.Add(z > 0); drive.Add(z < 0);
            }
        var car = root.AddComponent<NBCar>();
        car.displayName = label; car.wheels = cols.ToArray(); car.visuals = vis.ToArray(); car.steer = steer.ToArray(); car.drive = drive.ToArray();
        car.motorTorque = motor; car.brakeTorque = brake; car.topSpeedKmh = topKmh; car.maxSteer = mass > 3000f ? 30f : 34f;
        car.centerOfMass = new Vector3(0f, R + (b.max.y - R) * .2f, (zf + zr) * .5f);
        root.transform.position = pos; root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        return root;
    }

    // 길 위 (꼭짓점 k → k+1 사이 t 지점)에 놓고 AI 운전 붙이기
    static void AI(GameObject car, Vector3[] corners, int k, float t, float kmh)
    {
        if (car == null) return;
        Vector3 a = corners[k % corners.Length], b = corners[(k + 1) % corners.Length], d = (b - a).normalized;
        car.transform.position = Vector3.Lerp(a, b, t) + Vector3.up * .1f;
        car.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        var ai = car.AddComponent<NBTraffic>(); ai.corners = corners; ai.cruiseKmh = kmh;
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
    static NBSiren Siren(GameObject car, Material on, Material won, Material off, LS[] reds, LS[] whites, Vector3 lightPos)
    {
        var s = car.AddComponent<NBSiren>(); s.redOn = on; s.whiteOn = won; s.off = off;
        var lf = new List<Renderer>(); var rt = new List<Renderer>(); var wh = new List<Renderer>();
        System.Func<LS, Renderer> mk = q =>
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "SirenLamp";
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(car.transform, false); g.transform.localPosition = q.p; g.transform.localScale = q.s;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = off; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r;
        };
        foreach (var q in reds) (q.p.x > 0f ? rt : lf).Add(mk(q));
        foreach (var q in whites) wh.Add(mk(q));
        s.left = lf.ToArray(); s.right = rt.ToArray(); s.white = wh.ToArray();
        var lg = new GameObject("SirenLight"); lg.transform.SetParent(car.transform, false); lg.transform.localPosition = lightPos;
        var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 18f; li.intensity = 3f; li.enabled = false; s.flash = li;
        return s;
    }
}
