// 관람차: 바퀴는 천천히 돌고 곤돌라는 항상 똑바로 매달려 있음
using UnityEngine;

public class NBFerris : MonoBehaviour
{
    public Transform ring;             // 도는 바퀴 (가로축 = 로컬 X)
    public Transform[] gondolas;
    public float radius = 12f, degPerSec = 5.7f, hang = 0f;
    float a;

    void Update()
    {
        a += degPerSec * Time.deltaTime;
        if (ring != null) ring.localRotation = Quaternion.Euler(a, 0f, 0f);
        if (gondolas == null) return;
        for (int k = 0; k < gondolas.Length; k++)
        {
            if (gondolas[k] == null) continue;
            float t = (a + k * 360f / gondolas.Length) * Mathf.Deg2Rad;
            gondolas[k].localPosition = new Vector3(0f, radius * Mathf.Cos(t) - hang, radius * Mathf.Sin(t));
            gondolas[k].localRotation = Quaternion.identity;
        }
    }
}
