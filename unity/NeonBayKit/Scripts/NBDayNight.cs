// 낮 / 밤 바꾸기 (N 키): 해 · 하늘빛 · 안개 · 가로등 · 전조등
using UnityEngine;

public class NBDayNight : MonoBehaviour
{
    public static bool IsNight;
    public Light sun;
    public Light[] streetLights;
    public bool startNight;

    float dayIntensity = 1.2f; Quaternion dayRot; Color dayFog, dayAmbient; float dayAmbInt;
    bool applied;

    void Start()
    {
        if (sun != null) { dayIntensity = sun.intensity; dayRot = sun.transform.rotation; }
        dayFog = RenderSettings.fogColor; dayAmbient = RenderSettings.ambientLight; dayAmbInt = RenderSettings.ambientIntensity;
        IsNight = startNight; Apply();
    }

    void Update()
    {
        if (NBInput.Pressed(NBInput.K.N)) { IsNight = !IsNight; Apply(); }
    }

    void Apply()
    {
        if (sun != null)
        {
            sun.intensity = IsNight ? .08f : dayIntensity;
            sun.color = IsNight ? new Color(.55f, .65f, 1f) : Color.white;
            sun.transform.rotation = IsNight ? Quaternion.Euler(35f, 150f, 0f) : dayRot;
        }
        RenderSettings.fogColor = IsNight ? new Color(.03f, .04f, .08f) : dayFog;
        RenderSettings.ambientIntensity = IsNight ? .15f : dayAmbInt;
        RenderSettings.ambientLight = IsNight ? new Color(.05f, .06f, .1f) : dayAmbient;
        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = IsNight ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox; cam.backgroundColor = new Color(.02f, .03f, .07f); }
        if (streetLights != null) foreach (var l in streetLights) if (l != null) l.enabled = IsNight;
        DynamicGI.UpdateEnvironment();
        applied = true;
    }

    public bool Applied { get { return applied; } }
}
