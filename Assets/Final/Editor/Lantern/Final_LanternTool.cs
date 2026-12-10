using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

// [기말] ProBuilder 메시: 초롱
// 6각기둥(기본 도형)에서 ProBuilder 연산으로 만든다
//   창: Extrude + 면 줄이기 + Delete Faces / 모서리: Bevel / 지붕: Extrude 2번 + 줄이기
//   손잡이: Extrude 반복 + 회전 / 아래 꼭지: Extrude + Collapse(MergeVertices)
//   스무딩 그룹: 손잡이만 그룹 1(둥글게), 나머지는 각지게
public static class Final_LanternTool
{
    const float Radius = 0.2f;
    const float Height = 0.5f;

    [MenuItem("Tools/Final/6. ProBuilder 초롱 만들기")]
    static void MakeLantern()
    {
        if (EditorSceneManager.GetActiveScene().name != "Final_Bar" || EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Final 도구", "Play를 끄고 Final_Bar 씬에서 실행하세요.", "확인");
            return;
        }

        GameObject old = GameObject.Find("Final_Lantern");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // 1) 기본 도형: 6각기둥
        ProBuilderMesh pb = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 6, Radius, Height, 0, -1);
        pb.gameObject.name = "Final_Lantern";
        Undo.RegisterCreatedObjectUndo(pb.gameObject, "Lantern");

        // 위, 아래 뚜껑(삼각형 여러 개)을 면 하나로 합침
        MergeFacesFacing(pb, Vector3.up);
        MergeFacesFacing(pb, Vector3.down);

        // 2) 테두리를 남긴 창: 옆면 6개를 각각 안쪽으로 살짝 Extrude → 0.7배로 줄임 → Delete Faces
        List<Face> sides = pb.faces.Where(f => Mathf.Abs(Normal(pb, f).y) < 0.1f).ToList();
        foreach (Face f in sides)
        {
            pb.Extrude(new[] { f }, ExtrudeMethod.FaceNormal, -0.01f);
            ScaleFace(pb, f, new Vector3(0.7f, 0.75f, 0.7f));
        }
        pb.DeleteFaces(sides);

        // 3) Bevel: 몸체의 세로 모서리 6개를 살짝 깎음
        List<Edge> corners = new List<Edge>();
        HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
        IList<Vector3> pos = pb.positions;
        foreach (Face f in pb.faces)
            foreach (Edge e in f.edges)
            {
                Vector3 a = pos[e.a], b = pos[e.b];
                bool vertical = Mathf.Abs(a.x - b.x) < 1e-4f && Mathf.Abs(a.z - b.z) < 1e-4f && Mathf.Abs(a.y - b.y) > Height * 0.9f;
                if (!vertical) continue;
                Vector2Int key = new Vector2Int(Mathf.RoundToInt(a.x * 1000), Mathf.RoundToInt(a.z * 1000));
                if (seen.Add(key)) corners.Add(e);
            }
        try { Bevel.BevelEdges(pb, corners, 0.015f); }
        catch (System.Exception ex) { Debug.LogWarning("Bevel을 건너뛰었어요: " + ex.Message); }

        // 4) 뾰족한 지붕: Extrude(처마) → 넓게 → Extrude(비탈) → 아주 작게
        Face top = FaceFacing(pb, Vector3.up);
        pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.02f);
        ScaleFace(pb, top, new Vector3(1.3f, 1f, 1.3f));
        pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.2f);
        ScaleFace(pb, top, new Vector3(0.08f, 1f, 0.08f));

        // 5) 손잡이: 꼭대기 작은 면을 짧게 뽑고, 뽑기 + 회전을 반복해서 물음표 모양으로 휨
        List<Face> handle = new List<Face>();
        handle.AddRange(pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.05f));
        for (int i = 0; i < 5; i++)
        {
            handle.AddRange(pb.Extrude(new[] { top }, ExtrudeMethod.FaceNormal, 0.035f));
            RotateFace(pb, top, Quaternion.AngleAxis(32f, Vector3.forward));
        }
        handle.Add(top);

        // 6) 아래 꼭지: Extrude → 줄이기 → Extrude → 점 하나로 Collapse
        Face bottom = FaceFacing(pb, Vector3.down);
        pb.Extrude(new[] { bottom }, ExtrudeMethod.FaceNormal, 0.03f);
        ScaleFace(pb, bottom, new Vector3(0.6f, 1f, 0.6f));
        pb.Extrude(new[] { bottom }, ExtrudeMethod.FaceNormal, 0.07f);
        VertexEditing.MergeVertices(pb, bottom.distinctIndexes.ToArray(), false);

        // 7) 스무딩 그룹: 손잡이만 둥글게, 나머지는 각지게
        foreach (Face f in pb.faces) f.smoothingGroup = 0;   // 0 = 스무딩 그룹 없음 (각지게)
        foreach (Face f in handle) if (pb.faces.Contains(f)) f.smoothingGroup = 1;

        pb.ToMesh();
        pb.Refresh();
        // ProBuilder 편집 창에서 손볼 수 있도록 에디터 쪽 정보도 갱신 (메뉴의 Collapse 후 처리와 같음)
        UnityEditor.ProBuilder.EditorMeshUtility.Optimize(pb);

        // 위치, 재질, 안쪽 불빛
        pb.transform.position = new Vector3(-3.2f, 2.3f, -0.4f);
        pb.GetComponent<MeshRenderer>().sharedMaterial = LanternMaterial();

        GameObject lightGo = new GameObject("LanternLight");
        lightGo.transform.SetParent(pb.transform, false);
        lightGo.transform.localPosition = Vector3.zero;
        Light l = lightGo.AddComponent<Light>();
        l.type = UnityEngine.LightType.Point;
        l.color = new Color(1f, 0.6f, 0.3f);
        l.range = 2.5f;
        l.intensity = 2f;
        l.shadows = UnityEngine.LightShadows.None;

        Selection.activeGameObject = pb.gameObject;
        UnityEditor.ProBuilder.ProBuilderEditor.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Final 도구", "초롱을 만들었어요. 왼쪽 테이블 위에 있어요.\nCtrl+S로 저장하세요.", "확인");
    }

    static Material LanternMaterial()
    {
        string path = "Assets/Final/Materials/Mat_Final_Lantern.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", new Color(0.75f, 0.1f, 0.12f));
        m.SetFloat("_Smoothness", 0.3f);
        m.SetFloat("_Cull", 0f);   // 창으로 안쪽 벽도 보이게 (Render Face: Both)
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.6f, 0.15f, 0.05f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    static Vector3 Normal(ProBuilderMesh pb, Face f)
    {
        return UnityEngine.ProBuilder.Math.Normal(pb, f);
    }

    static Vector3 Center(ProBuilderMesh pb, Face f)
    {
        IList<Vector3> p = pb.positions;
        Vector3 c = Vector3.zero;
        IList<int> idx = f.distinctIndexes;
        foreach (int i in idx) c += p[i];
        return c / idx.Count;
    }

    static void MergeFacesFacing(ProBuilderMesh pb, Vector3 dir)
    {
        List<Face> list = pb.faces.Where(f => Vector3.Dot(Normal(pb, f), dir) > 0.95f).ToList();
        if (list.Count > 1) MergeElements.Merge(pb, list);
    }

    // dir 방향을 보는 면 중 가장 바깥에 있는 면
    static Face FaceFacing(ProBuilderMesh pb, Vector3 dir)
    {
        Face best = null;
        float bestD = float.MinValue;
        foreach (Face f in pb.faces)
        {
            if (Vector3.Dot(Normal(pb, f), dir) < 0.95f) continue;
            float d = Vector3.Dot(Center(pb, f), dir);
            if (d > bestD) { bestD = d; best = f; }
        }
        return best;
    }

    // 면을 자기 중심 기준으로 늘리거나 줄임 (겹친 정점까지 같이 움직이도록 TranslateVertices 사용)
    static void ScaleFace(ProBuilderMesh pb, Face f, Vector3 scale)
    {
        Vector3 c = Center(pb, f);
        int[] idx = f.distinctIndexes.ToArray();
        Vector3[] offsets = new Vector3[idx.Length];
        for (int k = 0; k < idx.Length; k++)
        {
            Vector3 p = pb.positions[idx[k]];
            offsets[k] = c + Vector3.Scale(p - c, scale) - p;
        }
        for (int k = 0; k < idx.Length; k++) pb.TranslateVertices(new[] { idx[k] }, offsets[k]);
    }

    // 면을 자기 중심 기준으로 회전
    static void RotateFace(ProBuilderMesh pb, Face f, Quaternion q)
    {
        Vector3 c = Center(pb, f);
        int[] idx = f.distinctIndexes.ToArray();
        Vector3[] offsets = new Vector3[idx.Length];
        for (int k = 0; k < idx.Length; k++)
        {
            Vector3 p = pb.positions[idx[k]];
            offsets[k] = c + q * (p - c) - p;
        }
        for (int k = 0; k < idx.Length; k++) pb.TranslateVertices(new[] { idx[k] }, offsets[k]);
    }
}
