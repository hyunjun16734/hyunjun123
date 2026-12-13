// 운전 중인 차 뒤를 부드럽게 따라가는 카메라 + 화면 왼쪽 위 도움말 · 속도
using UnityEngine;

public class NBFollowCam : MonoBehaviour
{
    public float height = 3.2f, extraBack = 5f, smooth = 6f;

    void LateUpdate()
    {
        var c = NBCar.Current; if (c == null) return;
        float len = 5f; var b = c.GetComponent<BoxCollider>(); if (b != null) len = b.size.z;
        Vector3 fwd = c.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward; fwd.Normalize();
        Vector3 want = c.transform.position - fwd * (len * .5f + extraBack) + Vector3.up * (height + len * .12f);
        transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        transform.rotation = Quaternion.LookRotation(c.transform.position + Vector3.up * 1.4f - transform.position);
    }

    GUIStyle st;
    void OnGUI()
    {
        if (st == null) { st = new GUIStyle(GUI.skin.label); st.fontSize = 18; st.normal.textColor = Color.white; }
        var c = NBCar.Current;
        string s = (c != null ? c.displayName + "  " + Mathf.Abs(Mathf.RoundToInt(c.SpeedKmh)) + " km/h\n" : "")
            + "W/S 가속·후진   A/D 핸들   Space 사이드브레이크\nH 사이렌 (소방차·구급차)   Tab 다른 차 타기   R 차 세우기   N 낮/밤";
        GUI.color = new Color(0f, 0f, 0f, .55f); GUI.Box(new Rect(10, 10, 560, 86), GUIContent.none); GUI.color = Color.white;
        GUI.Label(new Rect(20, 16, 550, 80), s, st);
    }
}
