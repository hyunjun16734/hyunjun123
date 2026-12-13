// 천천히 좌우로 둘러보기 (대공포 · 미사일 발사대 포탑) 또는 계속 돌기 (레이더)
using UnityEngine;

public class NBSweep : MonoBehaviour
{
    public float range = 70f, period = 9f;   // range 0 = 계속 돎
    public float spinDeg = 0f;
    Quaternion baseRot; float ph;

    void Start() { baseRot = transform.localRotation; ph = Random.value * 10f; }

    void Update()
    {
        if (range <= 0f) { transform.Rotate(0f, spinDeg * Time.deltaTime, 0f, Space.Self); return; }
        transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin((Time.time + ph) * 2f * Mathf.PI / period) * range, 0f);
    }
}
