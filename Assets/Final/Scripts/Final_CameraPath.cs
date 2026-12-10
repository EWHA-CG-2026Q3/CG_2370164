using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// [기말] ⑥ 카메라 경로
// 경유점(pathRoot의 자식, 순서대로)을 지나는 곡선을 따라 카메라가 움직인다.
// 경유점 두 개 사이마다 3차 베지어 제어점을 자동으로 만들고(Catmull-Rom 방식),
// 곡선 위의 점은 S22에서 배운 De Casteljau로 구한다. 방향은 경유점의 회전을 부드럽게 섞는다.
// Play 중 C 키: 경로 재생 / 정지
public class Final_CameraPath : MonoBehaviour
{
    public Transform pathRoot;               // 경유점들의 부모
    public float secondsPerPoint = 6f;       // 경유점 하나를 지나는 데 걸리는 시간
    public bool playOnStart = false;
    public Behaviour[] disableWhilePlaying;  // 재생 중 끌 스크립트 (예: 자유 카메라)

    readonly List<Transform> points = new List<Transform>();
    bool playing;
    float t;

    void Start()
    {
        Collect();
        if (playOnStart) StartPath();
    }

    void Collect()
    {
        points.Clear();
        if (pathRoot == null) return;
        foreach (Transform child in pathRoot) points.Add(child);
    }

    void Update()
    {
        if (PressedC())
        {
            if (playing) StopPath();
            else StartPath();
        }
        if (!playing || points.Count < 2) return;

        t += Time.deltaTime / secondsPerPoint;
        int last = points.Count - 1;
        if (t >= last)
        {
            Apply(last);
            StopPath();
            return;
        }
        Apply(t);
    }

    void Apply(float time)
    {
        int i = Mathf.Min(Mathf.FloorToInt(time), points.Count - 2);
        float u = time - i;
        transform.position = PointOnPath(i, u);
        float s = u * u * (3f - 2f * u);   // 방향은 천천히 시작해서 천천히 끝나게
        transform.rotation = Quaternion.Slerp(points[i].rotation, points[i + 1].rotation, s);
    }

    // i번째 경유점에서 i+1번째 경유점까지의 곡선 위, 비율 u의 점
    Vector3 PointOnPath(int i, float u)
    {
        Vector3 p0 = points[Mathf.Max(i - 1, 0)].position;
        Vector3 p1 = points[i].position;
        Vector3 p2 = points[i + 1].position;
        Vector3 p3 = points[Mathf.Min(i + 2, points.Count - 1)].position;

        // 앞뒤 경유점을 보고 제어점을 정함 → 경유점을 지날 때 꺾이지 않고 부드럽게 이어짐
        Vector3 b0 = p1;
        Vector3 b1 = p1 + (p2 - p0) / 6f;
        Vector3 b2 = p2 - (p3 - p1) / 6f;
        Vector3 b3 = p2;
        return DeCasteljau(b0, b1, b2, b3, u);
    }

    // De Casteljau: 선분의 u 지점을 반복해서 줄여 감 (점 4개 → 3 → 2 → 1)
    static Vector3 DeCasteljau(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
    {
        Vector3 ab = Vector3.Lerp(a, b, u);
        Vector3 bc = Vector3.Lerp(b, c, u);
        Vector3 cd = Vector3.Lerp(c, d, u);
        Vector3 abc = Vector3.Lerp(ab, bc, u);
        Vector3 bcd = Vector3.Lerp(bc, cd, u);
        return Vector3.Lerp(abc, bcd, u);
    }

    void StartPath()
    {
        Collect();
        t = 0f;
        playing = true;
        SetOthers(false);
    }

    void StopPath()
    {
        playing = false;
        SetOthers(true);
    }

    void SetOthers(bool on)
    {
        if (disableWhilePlaying == null) return;
        foreach (Behaviour b in disableWhilePlaying)
            if (b != null) b.enabled = on;
    }

    bool PressedC()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.C);
#endif
    }

    // Scene 창에 경로를 노란 선으로 그려서 경유점을 옮길 때 모양을 보이게 함
    void OnDrawGizmos()
    {
        if (pathRoot == null || pathRoot.childCount < 2) return;
        if (!Application.isPlaying) Collect();
        Gizmos.color = Color.yellow;
        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 prev = points[i].position;
            for (int k = 1; k <= 16; k++)
            {
                Vector3 p = PointOnPath(i, k / 16f);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
        Gizmos.color = Color.cyan;
        foreach (Transform p in points)
        {
            Gizmos.DrawSphere(p.position, 0.06f);
            Gizmos.DrawLine(p.position, p.position + p.forward * 0.4f);
        }
    }
}
