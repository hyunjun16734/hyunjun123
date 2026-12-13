using UnityEngine;

// 불덩이: 커졌다가 작아지며 사라짐
public class NBBlast : MonoBehaviour
{
    public float size = 5f; float t; Transform ball; Material m;
    void Start()
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(g.GetComponent<Collider>());
        ball = g.transform; ball.SetParent(transform, false);
        m = g.GetComponent<Renderer>().material; m.color = new Color(1f, .55f, .15f);
        if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, .45f, .1f) * 6f); }
        Destroy(gameObject, 1.8f);
    }
    void Update()
    {
        t += Time.deltaTime; float k = Mathf.Clamp01(t / .25f), fade = Mathf.Clamp01(1f - (t - .25f) / 1.2f);
        ball.localScale = Vector3.one * size * (.3f + .7f * k) * (.4f + .6f * fade);
        ball.localPosition = Vector3.up * t * 1.5f;
        Color c = Color.Lerp(new Color(.25f, .22f, .2f), new Color(1f, .55f, .15f), fade); m.color = c;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1f, .45f, .1f) * 6f * fade * fade);
    }
}
