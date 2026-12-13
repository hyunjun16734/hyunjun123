// 경광등 + 사이렌: H로 켜고 끔 (지금 운전 중인 차만) · 왼쪽/오른쪽 빨강이 번갈아, 가운데 흰색은 빠르게
using UnityEngine;

public class NBSiren : MonoBehaviour
{
    public Renderer[] left, right, white;
    public Material redOn, whiteOn, off;
    public Light flash;
    public bool sirenOn;

    AudioSource src;
    NBCar car;

    void Start()
    {
        car = GetComponent<NBCar>();
        src = gameObject.AddComponent<AudioSource>();
        src.clip = MakeWail(); src.loop = true; src.spatialBlend = 1f; src.minDistance = 8f; src.maxDistance = 200f; src.volume = .35f;
        Apply(false, false, false);
    }

    void Update()
    {
        if (car != null && NBCar.Current == car && NBInput.Pressed(NBInput.K.H)) sirenOn = !sirenOn;
        if (sirenOn && !src.isPlaying) src.Play();
        if (!sirenOn && src.isPlaying) src.Stop();
        if (!sirenOn) { Apply(false, false, false); return; }
        bool ph = Mathf.FloorToInt(Time.time * 5f) % 2 == 0, fw = Mathf.FloorToInt(Time.time * 9f) % 3 == 0;
        Apply(ph, !ph, fw);
    }

    void Apply(bool l, bool r, bool w)
    {
        Set(left, l ? redOn : off); Set(right, r ? redOn : off); Set(white, w ? whiteOn : off);
        if (flash != null) { flash.enabled = l || r || w; flash.color = w ? new Color(1f, .95f, .9f) : new Color(1f, .12f, .1f); }
    }

    static void Set(Renderer[] rs, Material m)
    {
        if (rs == null || m == null) return;
        foreach (var r in rs) if (r != null && r.sharedMaterial != m) r.sharedMaterial = m;
    }

    // 사이렌 소리를 코드로 만듦 (오르내리는 "위잉" 소리 · 2.2초 반복)
    static AudioClip MakeWail()
    {
        const int rate = 22050; float len = 2.2f; int n = (int)(rate * len);
        var d = new float[n]; double ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n, tri = t < .5f ? t * 2f : 2f - t * 2f;
            double f = 650 + 750 * tri; ph += 2 * System.Math.PI * f / rate;
            float s = (float)System.Math.Sin(ph), saw = (float)(ph / System.Math.PI % 2.0) - 1f;
            d[i] = (s * .7f + saw * .3f) * .5f;
        }
        var c = AudioClip.Create("siren", n, 1, rate, false); c.SetData(d, 0); return c;
    }
}
