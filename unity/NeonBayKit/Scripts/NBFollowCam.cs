// 지금 조종 중인 것(사람 · 차 · 헬기 · 전투기 · 배) 뒤를 부드럽게 따라가는 카메라 + 화면 왼쪽 위 도움말
using UnityEngine;

public class NBFollowCam : MonoBehaviour
{
    public float smooth = 6f;
    NBControl last;

    void LateUpdate()
    {
        var c = NBControl.Current; if (c == null) return;
        Vector3 fwd = c.CamFollowPitch ? c.transform.forward : Vector3.ProjectOnPlane(c.transform.forward, Vector3.up);
        if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward; fwd.Normalize();
        Vector3 up = c.CamFollowPitch ? Vector3.Lerp(Vector3.up, c.transform.up, .5f).normalized : Vector3.up;
        Vector3 want = c.transform.position - fwd * c.CamBack + up * c.CamHeight;
        // 벽 뒤로 숨지 않게
        Vector3 aim = c.transform.position + Vector3.up * 1.4f; RaycastHit h;
        if (Physics.Linecast(aim, want, out h, ~0, QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(c.transform)) want = h.point + (aim - want).normalized * .4f;
        float k = last != c ? 1f : 1f - Mathf.Exp(-smooth * Time.deltaTime); last = c;
        transform.position = Vector3.Lerp(transform.position, want, k);
        transform.rotation = Quaternion.LookRotation(aim + fwd * 2f - transform.position, up);
    }

    GUIStyle st;
    void OnGUI()
    {
        if (st == null) { st = new GUIStyle(GUI.skin.label); st.fontSize = 17; st.normal.textColor = Color.white; st.wordWrap = false; }
        var c = NBControl.Current;
        string s = c != null ? c.displayName + (c.IsVehicle ? "   " + Mathf.Abs(Mathf.RoundToInt(c.SpeedKmh)) + " km/h" : "") + "\n" + c.Help : "";
        s += "\n" + (c != null && c.IsVehicle ? "F 내리기   " : "") + "Tab 다른 탈것으로   R 세우기   N 낮/밤";
        int lines = 1; foreach (var ch in s) if (ch == '\n') lines++;
        GUI.color = new Color(0f, 0f, 0f, .55f); GUI.Box(new Rect(10, 10, 640, lines * 22 + 16), GUIContent.none); GUI.color = Color.white;
        GUI.Label(new Rect(20, 16, 630, lines * 22 + 8), s, st);
    }
}
