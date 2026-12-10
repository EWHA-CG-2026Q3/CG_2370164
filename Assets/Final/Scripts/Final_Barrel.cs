using System.Collections.Generic;
using UnityEngine;

// [기말] 코드 메시: 각진 나무 술통
// 판자(면)마다 정점을 따로 만들어(정점 분할) 모서리가 각지게 보이고,
// 정점마다 UV를 직접 정해서 Base Map, Normal Map, Occlusion Map을 입힌다
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_Barrel : MonoBehaviour
{
    [Range(3, 32)] public int staves = 12;   // 판자 수 (둘레를 몇 면으로 나눌지)
    [Range(1, 16)] public int rings = 4;     // 세로로 몇 칸으로 나눌지
    public float radius = 0.3f;              // 위아래 끝의 반지름
    public float bulge = 0.06f;              // 가운데가 불룩한 정도
    public float height = 0.9f;

    bool needRebuild = true;

    void OnValidate() { needRebuild = true; }

    void Update()
    {
        if (needRebuild)
        {
            needRebuild = false;
            Build();
        }
    }

    public void Rebuild() { Build(); }

    // 높이 비율 t(0~1)에서의 반지름: 가운데(t = 0.5)가 가장 불룩
    float RadiusAt(float t)
    {
        return radius + bulge * Mathf.Sin(t * Mathf.PI);
    }

    // 판자 경계 i(0 ~ staves), 높이 비율 t에 있는 점
    Vector3 Point(int i, float t)
    {
        float a = 2f * Mathf.PI * i / staves;   // 360° / staves * i
        float r = RadiusAt(t);
        return new Vector3(Mathf.Cos(a) * r, t * height, Mathf.Sin(a) * r);
    }

    void Build()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        // 1) 옆면: 판자 i, 세로 칸 k마다 정점 4개를 새로 만든다 (이웃 면과 공유하지 않음)
        //    UV: u는 판자 한 장의 폭(0~1), v는 술통 전체 높이(0~1) → 쇠테 무늬가 높이에 맞게 들어감
        for (int i = 0; i < staves; i++)
        {
            for (int k = 0; k < rings; k++)
            {
                float t0 = (float)k / rings;
                float t1 = (float)(k + 1) / rings;
                int s = vertices.Count;

                vertices.Add(Point(i, t0));     uvs.Add(new Vector2(0f, t0));   // s + 0: 왼쪽 아래
                vertices.Add(Point(i + 1, t0)); uvs.Add(new Vector2(1f, t0));   // s + 1: 오른쪽 아래
                vertices.Add(Point(i, t1));     uvs.Add(new Vector2(0f, t1));   // s + 2: 왼쪽 위
                vertices.Add(Point(i + 1, t1)); uvs.Add(new Vector2(1f, t1));   // s + 3: 오른쪽 위

                triangles.Add(s);     triangles.Add(s + 2); triangles.Add(s + 1);
                triangles.Add(s + 2); triangles.Add(s + 3); triangles.Add(s + 1);
            }
        }

        // 2) 뚜껑과 바닥: 가운데 점 + 둘레 점, UV는 위에서 내려다본 위치로 정함
        AddCap(1f, true, vertices, uvs, triangles);
        AddCap(0f, false, vertices, uvs, triangles);

        Mesh mesh = new Mesh();
        mesh.name = "Barrel";
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();    // 정점을 나눴으므로 면마다 자기 normal → 각진 모서리
        mesh.RecalculateTangents();   // Normal Map이 제대로 보이려면 필요
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddCap(float t, bool up, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
    {
        float r = RadiusAt(t);
        int center = vertices.Count;
        vertices.Add(new Vector3(0f, t * height, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < staves; i++)
        {
            Vector3 p = Point(i, t);
            vertices.Add(p);
            uvs.Add(new Vector2(p.x / (2f * r) + 0.5f, p.z / (2f * r) + 0.5f));
        }
        for (int i = 0; i < staves; i++)
        {
            int cur = center + 1 + i;
            int next = center + 1 + (i + 1) % staves;
            if (up) { triangles.Add(center); triangles.Add(next); triangles.Add(cur); }
            else    { triangles.Add(center); triangles.Add(cur);  triangles.Add(next); }
        }
    }
}
