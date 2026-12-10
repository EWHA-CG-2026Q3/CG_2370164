using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 기말 장면 세팅을 메뉴 한 번으로 해 주는 에디터 도구 (메뉴: Tools > Final)
// Final_Bar 씬이 열려 있을 때만 동작한다
public static class Final_SetupTool
{
    const string MatDir = "Assets/Final/Materials";

    // ───────────── 1. 와인잔, 셰이커, 컵받침 ─────────────
    [MenuItem("Tools/Final/1. 와인잔, 셰이커, 컵받침 만들기")]
    static void MakeProps()
    {
        if (!CheckScene()) return;

        Shader glass = Shader.Find("CG/Final_Glass");
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (glass == null) { Debug.LogError("CG/Final_Glass 셰이더를 찾을 수 없어요. Console 에러를 확인하세요."); return; }

        // 재질
        Material fullMat = GetOrCreateMat("Mat_Final_WineGlass", glass);
        SetWineGlass(fullMat, 0.12f);
        Material emptyMat = GetOrCreateMat("Mat_Final_WineGlassEmpty", glass);
        SetWineGlass(emptyMat, 0.08f);

        Material metal = GetOrCreateMat("Mat_Final_ShakerMetal", lit);
        metal.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.82f));
        metal.SetFloat("_Metallic", 0.9f);
        metal.SetFloat("_Smoothness", 0.85f);
        metal.SetFloat("_Cull", 0f);   // 위가 뚫려 있어서 안쪽도 보이게
        EditorUtility.SetDirty(metal);

        Material cork = GetOrCreateMat("Mat_Final_Coaster", lit);
        cork.SetColor("_BaseColor", new Color(0.35f, 0.22f, 0.12f));
        cork.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(cork);
        AssetDatabase.SaveAssets();

        // 오브젝트
        Transform root = FindOrCreate("FinalProps", null).transform;
        root.position = Vector3.zero;

        const float counterTop = 1.1f;
        const float coasterH = 0.006f;
        MakeCoaster(root, "Coaster_1", new Vector3(0.6f, counterTop, 1.4f), coasterH, cork);
        MakeCoaster(root, "Coaster_2", new Vector3(0.9f, counterTop, 1.55f), coasterH, cork);
        MakeGlass(root, "WineGlass_Full", new Vector3(0.6f, counterTop + coasterH, 1.4f), fullMat);
        MakeGlass(root, "WineGlass_Empty", new Vector3(0.9f, counterTop + coasterH, 1.55f), emptyMat);
        MakeShaker(root, "Shaker", new Vector3(-0.5f, counterTop, 1.45f), metal);

        MarkDirty();
        Debug.Log("와인잔 2개, 컵받침 2개, 셰이커를 만들었어요. Ctrl+S로 저장하세요.");
    }

    static void SetWineGlass(Material m, float fill)
    {
        m.SetColor("_BaseColor", new Color(0.87f, 0.9f, 0.93f));
        m.SetFloat("_Alpha", 0.15f);
        m.SetColor("_LiquidColor", new Color(0.43f, 0.06f, 0.12f));
        m.SetFloat("_LiquidAlpha", 0.9f);
        m.SetFloat("_FillHeight", fill);
        m.SetFloat("_FillBottom", 0.08f);
        m.SetFloat("_Cull", 0f);
        m.SetFloat("_Shininess", 160f);
        m.SetFloat("_Ambient", 0.2f);
        EditorUtility.SetDirty(m);
    }

    static void MakeGlass(Transform parent, string name, Vector3 pos, Material mat)
    {
        GameObject go = FindOrCreate(name, parent);
        Undo.RecordObject(go.transform, "Glass");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 1.5f;

        Final_WineGlass wg = GetOrAdd<Final_WineGlass>(go);
        wg.Rebuild();
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        // 클릭 판정용 충돌체 (잔 크기에 맞춘 캡슐)
        CapsuleCollider col = GetOrAdd<CapsuleCollider>(go);
        col.center = new Vector3(0f, 0.085f, 0f);
        col.radius = 0.05f;
        col.height = 0.17f;

        Final_ClickFill cf = GetOrAdd<Final_ClickFill>(go);
        cf.fullHeight = 0.135f;
        cf.emptyHeight = 0.08f;
    }

    static void MakeShaker(Transform parent, string name, Vector3 pos, Material mat)
    {
        GameObject go = FindOrCreate(name, parent);
        Undo.RecordObject(go.transform, "Shaker");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 1.5f;

        // 와인잔과 같은 회전 곡면 코드에 제어점만 바꿔서 셰이커 모양을 만듦
        Final_WineGlass wg = GetOrAdd<Final_WineGlass>(go);
        Undo.RecordObject(wg, "Shaker shape");
        wg.baseRadius = 0.032f;
        wg.baseHeight = 0.003f;
        wg.stemRadius = 0.032f;
        wg.stemHeight = 0.12f;
        wg.bowlP1 = new Vector2(0.036f, 0.15f);
        wg.bowlP2 = new Vector2(0.03f, 0.17f);
        wg.bowlP3 = new Vector2(0.012f, 0.2f);
        wg.Rebuild();
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;

        GetOrAdd<Final_Shake>(go);
    }

    static void MakeCoaster(Transform parent, string name, Vector3 pos, float height, Material mat)
    {
        Transform t = parent.Find(name);
        GameObject go;
        if (t != null) go = t.gameObject;
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Undo.RegisterCreatedObjectUndo(go, "Coaster");
            go.transform.SetParent(parent, false);
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        go.transform.position = pos + Vector3.up * height * 0.5f;
        go.transform.localScale = new Vector3(0.1f, height * 0.5f, 0.1f);   // 기본 Cylinder 높이 2
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ───────────── 2. 갤러리 워크 코멘트 반영 ─────────────
    [MenuItem("Tools/Final/2. 코멘트 반영 (펜던트, 바닥, 카운터, 스툴, 병 모양) - 한 번만")]
    static void ApplyFeedback()
    {
        if (!CheckScene()) return;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");

        // (1) 펜던트 조명: 높이를 조금씩 다르게, 더 밝고 넓게
        GameObject lamp = GameObject.Find("Lamp");
        if (lamp != null)
        {
            float[] heights = { 2.75f, 2.5f, 2.65f };
            int i = 0;
            foreach (Transform child in lamp.transform)
            {
                Undo.RecordObject(child, "Pendant");
                Vector3 p = child.position;
                p.y = heights[i % heights.Length];
                child.position = p;
                foreach (Light l in child.GetComponentsInChildren<Light>())
                {
                    Undo.RecordObject(l, "Pendant light");
                    l.intensity *= 1.6f;
                    l.range = Mathf.Max(l.range, 4f);
                }
                i++;
            }
        }
        else Debug.LogWarning("Lamp 오브젝트를 못 찾아서 펜던트는 건너뛰었어요.");

        // (2) 바닥: 눈에 덜 띄는 어두운 나무
        GameObject floor = GameObject.Find("Floor");
        if (floor != null)
        {
            Material m = GetOrCreateMat("Mat_Final_FloorWood", lit);
            Texture2D wood = FindTexture("Table_Wood");
            Texture2D woodN = FindTexture("Table_Wood_n", true);
            if (wood != null) m.SetTexture("_BaseMap", wood);
            if (woodN != null) { m.SetTexture("_BumpMap", woodN); m.EnableKeyword("_NORMALMAP"); }
            m.SetTextureScale("_BaseMap", new Vector2(4f, 3f));
            m.SetColor("_BaseColor", new Color(0.5f, 0.42f, 0.38f));
            m.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(m);
            SetMat(floor, m);
        }

        // (3) 카운터: 매끈하게 (바닥과 대비)
        GameObject counter = GameObject.Find("Counter");
        if (counter != null)
        {
            Material src = counter.GetComponent<Renderer>().sharedMaterial;
            Material m = GetOrCreateCopy("Mat_Final_Counter", src, lit);
            m.SetColor("_BaseColor", new Color(0.32f, 0.18f, 0.1f));
            m.SetFloat("_Smoothness", 0.8f);
            EditorUtility.SetDirty(m);
            SetMat(counter, m);
        }

        // (4) 스툴: 어두워서 안 보인다는 코멘트 → 좌석을 밝은 빨강 가죽으로
        GameObject stools = GameObject.Find("Stools");
        if (stools != null)
        {
            Renderer first = stools.GetComponentInChildren<Renderer>();
            Material m = GetOrCreateCopy("Mat_Final_Leather", first != null ? first.sharedMaterial : null, lit);
            m.SetColor("_BaseColor", new Color(0.8f, 0.16f, 0.16f));
            m.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(m);
            foreach (Renderer r in stools.GetComponentsInChildren<Renderer>())
                SetMat(r.gameObject, m);
        }

        // (5) 병 모양 다양하게: 옆모습 목록을 병마다 다르게
        Vector2[][] shapes =
        {
            null,   // 원래 모양 유지
            new[] { new Vector2(0.04f, 0f), new Vector2(0.04f, 0.24f), new Vector2(0.035f, 0.28f), new Vector2(0.016f, 0.33f),
                    new Vector2(0.015f, 0.42f), new Vector2(0.018f, 0.43f), new Vector2(0.018f, 0.45f) },            // 와인병
            new[] { new Vector2(0.055f, 0f), new Vector2(0.058f, 0.2f), new Vector2(0.05f, 0.23f), new Vector2(0.022f, 0.25f),
                    new Vector2(0.02f, 0.31f), new Vector2(0.024f, 0.32f), new Vector2(0.024f, 0.34f) },             // 위스키병
            new[] { new Vector2(0.05f, 0f), new Vector2(0.065f, 0.08f), new Vector2(0.06f, 0.16f), new Vector2(0.035f, 0.21f),
                    new Vector2(0.015f, 0.25f), new Vector2(0.015f, 0.33f), new Vector2(0.019f, 0.34f) },            // 리큐어병
        };
        Bottle[] bottles = Object.FindObjectsByType<Bottle>(FindObjectsSortMode.None);
        System.Array.Sort(bottles, (a, b) => string.CompareOrdinal(a.name, b.name));
        for (int i = 0; i < bottles.Length; i++)
        {
            Vector2[] shape = shapes[i % shapes.Length];
            if (shape == null) continue;
            Undo.RecordObject(bottles[i], "Bottle shape");
            bottles[i].profile = (Vector2[])shape.Clone();
            EditorUtility.SetDirty(bottles[i]);
            bottles[i].SendMessage("Build", SendMessageOptions.DontRequireReceiver);
        }

        AssetDatabase.SaveAssets();
        MarkDirty();
        Debug.Log("코멘트 반영 완료: 펜던트 높이·밝기, 바닥, 카운터, 스툴, 병 모양. Ctrl+S로 저장하세요.");
    }

    // ───────────── 3. 테이블 2개 (의자, 와인잔, 테이블 조명) ─────────────
    [MenuItem("Tools/Final/3. 테이블 2개 만들기")]
    static void MakeTables()
    {
        if (!CheckScene()) return;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");

        Material wood = GetOrCreateMat("Mat_Final_TableWood", lit);
        wood.SetColor("_BaseColor", new Color(0.28f, 0.16f, 0.09f));
        wood.SetFloat("_Smoothness", 0.6f);
        EditorUtility.SetDirty(wood);

        Material leather = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_Final_Leather.mat");
        if (leather == null)
        {
            leather = GetOrCreateMat("Mat_Final_Leather", lit);
            leather.SetColor("_BaseColor", new Color(0.8f, 0.16f, 0.16f));
            leather.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(leather);
        }
        Material wine = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_Final_WineGlass.mat");
        AssetDatabase.SaveAssets();

        Transform root = FindOrCreate("Tables", null).transform;
        root.position = Vector3.zero;

        MakeTableSet(root, "TableSet_L", new Vector3(-3.2f, 0f, -0.4f), wood, leather, wine);
        MakeTableSet(root, "TableSet_R", new Vector3(3.2f, 0f, -0.4f), wood, leather, wine);

        MarkDirty();
        Debug.Log("테이블 2개(의자 4개, 와인잔, 테이블 조명)를 만들었어요. Ctrl+S로 저장하세요.");
    }

    static void MakeTableSet(Transform root, string name, Vector3 center, Material wood, Material leather, Material wine)
    {
        Transform set = FindOrCreate(name, root).transform;
        Undo.RecordObject(set, "Table set");
        set.position = center;

        // 테이블: 바 스툴과 같은 n각기둥 코드(BarStool)에 크기만 바꿔서 원형 테이블로
        GameObject table = FindOrCreate("Table", set);
        table.transform.localPosition = Vector3.zero;
        BarStool t = GetOrAdd<BarStool>(table);
        Undo.RecordObject(t, "Table shape");
        t.segments = 32;
        t.baseRadius = 0.35f; t.baseHeight = 0.03f;
        t.poleRadius = 0.06f; t.poleHeight = 0.75f;
        t.seatRadius = 0.65f; t.seatHeight = 0.05f;    // 좌석 → 테이블 상판
        table.GetComponent<MeshRenderer>().sharedMaterial = wood;
        table.SendMessage("Build", SendMessageOptions.DontRequireReceiver);

        // 의자 2개: 같은 코드로 낮은 의자
        for (int i = 0; i < 2; i++)
        {
            GameObject chair = FindOrCreate("Chair_" + i, set);
            chair.transform.localPosition = new Vector3(i == 0 ? -1.0f : 1.0f, 0f, 0f);
            BarStool c = GetOrAdd<BarStool>(chair);
            Undo.RecordObject(c, "Chair shape");
            c.segments = 24;
            c.baseRadius = 0.16f; c.baseHeight = 0.02f;
            c.poleRadius = 0.025f; c.poleHeight = 0.4f;
            c.seatRadius = 0.19f; c.seatHeight = 0.05f;
            chair.GetComponent<MeshRenderer>().sharedMaterial = leather;
            chair.SendMessage("Build", SendMessageOptions.DontRequireReceiver);
        }

        // 테이블 위 와인잔
        if (wine != null)
        {
            GameObject glass = FindOrCreate("WineGlass", set);
            glass.transform.localPosition = new Vector3(0.2f, 0.83f, -0.1f);
            glass.transform.localScale = Vector3.one * 1.5f;
            Final_WineGlass wg = GetOrAdd<Final_WineGlass>(glass);
            wg.Rebuild();
            glass.GetComponent<MeshRenderer>().sharedMaterial = wine;
            CapsuleCollider col = GetOrAdd<CapsuleCollider>(glass);
            col.center = new Vector3(0f, 0.085f, 0f);
            col.radius = 0.05f;
            col.height = 0.17f;
            GetOrAdd<Final_ClickFill>(glass);
        }

        // 테이블 위 작은 조명 (펜던트에서 멀어서 어둡기 때문)
        GameObject lightGo = FindOrCreate("TableLight", set);
        lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        Light l = GetOrAdd<Light>(lightGo);
        Undo.RecordObject(l, "Table light");
        l.type = UnityEngine.LightType.Point;
        l.color = new Color(1f, 0.69f, 0.38f);
        l.range = 3f;
        l.intensity = 1.5f;
        l.shadows = UnityEngine.LightShadows.None;
    }

    // ───────────── 4. 기말 요구 한 번에 ─────────────
    // 코드 메시(술통), ⑤ 조명 2(툰), ⑥ 카메라 경로, 심화(데칼, 포스트프로세싱, 반사)
    [MenuItem("Tools/Final/4. 기말 요구 (술통, 툰, 카메라 경로, 데칼, 포스트, 반사)")]
    static void MakeFinalRequirements()
    {
        if (!CheckScene()) return;
        AssetDatabase.Refresh();
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        string log = "";

        // (1) 코드 메시: 각진 술통
        Texture2D bBase = ImportTex("Assets/Final/Textures/Final_Barrel_Base.png", false, false, false);
        Texture2D bNrm = ImportTex("Assets/Final/Textures/Final_Barrel_Normal.png", true, false, false);
        Texture2D bAo = ImportTex("Assets/Final/Textures/Final_Barrel_AO.png", false, true, false);
        Material barrelMat = GetOrCreateMat("Mat_Final_Barrel", lit);
        barrelMat.SetColor("_BaseColor", Color.white);
        if (bBase != null) barrelMat.SetTexture("_BaseMap", bBase);
        if (bNrm != null) { barrelMat.SetTexture("_BumpMap", bNrm); barrelMat.SetFloat("_BumpScale", 1f); barrelMat.EnableKeyword("_NORMALMAP"); }
        if (bAo != null) { barrelMat.SetTexture("_OcclusionMap", bAo); barrelMat.SetFloat("_OcclusionStrength", 1f); barrelMat.EnableKeyword("_OCCLUSIONMAP"); }
        barrelMat.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(barrelMat);

        Transform barrels = FindOrCreate("Barrels", null).transform;
        MakeBarrel(barrels, "Barrel_1", new Vector3(-4.3f, 0.05f, 2.9f), 0f, barrelMat);
        MakeBarrel(barrels, "Barrel_2", new Vector3(-3.6f, 0.05f, 3.3f), 25f, barrelMat);
        log += "술통 2개\n";

        // (2) ⑤ 조명 2: 툰 셰이더를 테이블, 의자, 바 스툴에
        Shader toon = Shader.Find("CG/Final_Toon");
        if (toon != null)
        {
            Material toonWood = GetOrCreateMat("Mat_Final_ToonWood", toon);
            toonWood.SetColor("_BaseColor", new Color(0.5f, 0.3f, 0.17f));
            toonWood.SetColor("_ShadowColor", new Color(0.3f, 0.2f, 0.45f));
            toonWood.SetFloat("_Steps", 3f);
            EditorUtility.SetDirty(toonWood);
            Material toonLeather = GetOrCreateMat("Mat_Final_ToonLeather", toon);
            toonLeather.SetColor("_BaseColor", new Color(0.85f, 0.18f, 0.18f));
            toonLeather.SetColor("_ShadowColor", new Color(0.35f, 0.12f, 0.4f));
            toonLeather.SetFloat("_Steps", 3f);
            EditorUtility.SetDirty(toonLeather);

            GameObject tables = GameObject.Find("Tables");
            if (tables != null)
                foreach (Transform t in tables.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "Table") SetMat(t.gameObject, toonWood);
                    else if (t.name.StartsWith("Chair_")) SetMat(t.gameObject, toonLeather);
                }
            GameObject stools = GameObject.Find("Stools");
            if (stools != null)
                foreach (Renderer r in stools.GetComponentsInChildren<Renderer>()) SetMat(r.gameObject, toonLeather);
            log += "툰 셰이더: 테이블, 의자, 바 스툴\n";
        }
        else log += "[주의] CG/Final_Toon 셰이더를 못 찾음 (Console 에러 확인)\n";

        // (3) ⑥ 카메라 경로: 요구 항목을 차례로 보여 주는 경유점
        Camera cam = Camera.main;
        if (cam != null)
        {
            Transform pathRoot = FindOrCreate("CameraPath", null).transform;
            pathRoot.position = Vector3.zero;
            Vector3[,] wp =
            {
                { new Vector3(0f, 1.8f, -3.6f),   new Vector3(0f, 1.5f, 2f) },      // 전체
                { new Vector3(-1.6f, 1.0f, -0.9f), new Vector3(-1.5f, 0.55f, 0.6f) }, // 바 스툴 (반복문 메시)
                { new Vector3(0.2f, 1.45f, 0.45f), new Vector3(0.6f, 1.15f, 1.5f) },  // 와인잔 (곡면), 데칼
                { new Vector3(0.3f, 2.15f, 1.9f),  new Vector3(0.3f, 2.1f, 3.8f) },   // 선반 술병 (조명 1)
                { new Vector3(-2.3f, 2.9f, 1.6f),  new Vector3(-3.3f, 3.1f, 3.9f) },  // 네온 간판 (GL)
                { new Vector3(-0.2f, 2.3f, 0.9f),  new Vector3(0f, 3.3f, 2.5f) },     // 실링팬 (변환)
                { new Vector3(-2.6f, 1.3f, 1.0f),  new Vector3(-4.0f, 0.5f, 3.0f) },  // 술통 (코드 메시)
                { new Vector3(-1.8f, 1.7f, -1.8f), new Vector3(-3.2f, 1.2f, -0.4f) }, // 왼쪽 테이블 (툰), 초롱
                { new Vector3(1.8f, 1.6f, -1.9f),  new Vector3(3.2f, 0.9f, -0.4f) },  // 오른쪽 테이블
                { new Vector3(0f, 1.8f, -3.6f),   new Vector3(0f, 1.5f, 2f) },       // 마무리
            };
            for (int i = 0; i < wp.GetLength(0); i++)
            {
                Transform p = FindOrCreate("Point_" + i.ToString("00"), pathRoot).transform;
                Undo.RecordObject(p, "Path point");
                p.SetSiblingIndex(i);
                p.position = wp[i, 0];
                p.rotation = Quaternion.LookRotation(wp[i, 1] - wp[i, 0]);
            }
            Final_CameraPath path = GetOrAdd<Final_CameraPath>(cam.gameObject);
            Undo.RecordObject(path, "Camera path");
            path.pathRoot = pathRoot;
            path.secondsPerPoint = 6f;
            var others = new System.Collections.Generic.List<Behaviour>();
            foreach (string n in new[] { "FreeCamera", "CameraDrift" })
            {
                Behaviour b = cam.GetComponent(n) as Behaviour;
                if (b != null) others.Add(b);
            }
            path.disableWhilePlaying = others.ToArray();
            log += "카메라 경로 (경유점 10개, Play 중 C 키)\n";
        }
        else log += "[주의] MainCamera 태그가 붙은 카메라가 없음\n";

        // (4) 심화: 데칼 (와인 얼룩)
        Texture2D stain = ImportTex("Assets/Final/Textures/Final_WineStain.png", false, false, true);
        Shader decalShader = Shader.Find("Shader Graphs/Decal");
        if (decalShader != null)
        {
            Material decalMat = GetOrCreateMat("Mat_Final_WineStain", decalShader);
            if (stain != null)
            {
                if (decalMat.HasProperty("Base_Map")) decalMat.SetTexture("Base_Map", stain);   // URP 기본 데칼 셰이더의 텍스처 칸 이름
                if (decalMat.HasProperty("_BaseMap")) decalMat.SetTexture("_BaseMap", stain);
            }
            EditorUtility.SetDirty(decalMat);
            Transform decals = FindOrCreate("Decals", null).transform;
            MakeDecal(decals, "Decal_WineStain_Counter", new Vector3(0.3f, 1.1f, 1.6f), 0.22f, 0f, decalMat);
            MakeDecal(decals, "Decal_WineStain_Floor", new Vector3(0.9f, 0.05f, 0.1f), 0.55f, 40f, decalMat);
            log += "데칼 2개 (카운터, 바닥)\n";
        }
        if (!HasDecalFeature())
            log += "[할 일] URP Renderer에 Decal 기능이 없음: Project 창에서 PC_Renderer 선택 > Add Renderer Feature > Decal\n";

        // (5) 심화: 포스트프로세싱 (Assets/Final/Final_Profile)
        string profPath = "Assets/Final/Final_Profile.asset";
        VolumeProfile prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, profPath);
        }
        Bloom bloom = GetOrAddVC<Bloom>(prof);
        bloom.threshold.Override(0.9f); bloom.intensity.Override(1.5f); bloom.scatter.Override(0.7f);
        Tonemapping tm = GetOrAddVC<Tonemapping>(prof);
        tm.mode.Override(TonemappingMode.ACES);
        ColorAdjustments ca = GetOrAddVC<ColorAdjustments>(prof);
        ca.postExposure.Override(0.4f); ca.contrast.Override(15f);
        ca.colorFilter.Override(new Color(1f, 0.92f, 0.84f)); ca.saturation.Override(10f);
        Vignette vg = GetOrAddVC<Vignette>(prof);
        vg.color.Override(new Color(0.12f, 0.02f, 0.1f)); vg.intensity.Override(0.38f); vg.smoothness.Override(0.45f);
        EditorUtility.SetDirty(prof);

        Volume main = null;
        Volume[] vols = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
        foreach (Volume v in vols) if (v.isGlobal && v.name == "Global Volume") main = v;
        if (main == null) foreach (Volume v in vols) if (v.isGlobal) { main = v; break; }
        if (main == null)
        {
            GameObject vgo = FindOrCreate("Global Volume", null);
            main = GetOrAdd<Volume>(vgo);
            main.isGlobal = true;
        }
        Undo.RecordObject(main, "Volume");
        main.sharedProfile = prof;
        foreach (Volume v in vols)
            if (v != main && v.isGlobal) { Undo.RecordObject(v.gameObject, "Volume off"); v.gameObject.SetActive(false); }
        log += "포스트프로세싱: Final_Profile (Bloom + 톤매핑, 색 보정, 비네트)\n";

        // (6) 심화: 반사 (Reflection Probe) + 카운터를 더 매끈하게
        GameObject probeGo = FindOrCreate("Final_ReflectionProbe", null);
        Undo.RecordObject(probeGo.transform, "Probe");
        probeGo.transform.position = new Vector3(0f, 1.6f, 1.0f);
        ReflectionProbe rp = GetOrAdd<ReflectionProbe>(probeGo);
        Undo.RecordObject(rp, "Probe settings");
        rp.mode = ReflectionProbeMode.Realtime;
        rp.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
        rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        rp.boxProjection = true;
        rp.size = new Vector3(10f, 5f, 8f);                                  // 방 크기에 맞춤
        rp.center = new Vector3(0f, 2.5f, 0f) - probeGo.transform.position;  // 방 가운데
        rp.resolution = 256;
        Material counterMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_Final_Counter.mat");
        if (counterMat != null) { counterMat.SetFloat("_Smoothness", 0.85f); EditorUtility.SetDirty(counterMat); }
        log += "반사: Reflection Probe (카운터, 셰이커에 비침)\n";

        AssetDatabase.SaveAssets();
        MarkDirty();
        Debug.Log("기말 요구 세팅 완료\n" + log);
        EditorUtility.DisplayDialog("Final 도구", "완료. Ctrl+S로 저장하세요.\n\n" + log, "확인");
    }

    static void MakeBarrel(Transform parent, string name, Vector3 pos, float yRot, Material mat)
    {
        GameObject go = FindOrCreate(name, parent);
        Undo.RecordObject(go.transform, "Barrel");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        Final_Barrel b = GetOrAdd<Final_Barrel>(go);
        b.Rebuild();
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void MakeDecal(Transform parent, string name, Vector3 pos, float size, float yRot, Material mat)
    {
        GameObject go = FindOrCreate(name, parent);
        Undo.RecordObject(go.transform, "Decal");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, yRot, 0f);   // 아래를 향해 투사
        DecalProjector dp = GetOrAdd<DecalProjector>(go);
        Undo.RecordObject(dp, "Decal settings");
        dp.material = mat;
        dp.size = new Vector3(size, size, 0.2f);
        dp.pivot = Vector3.zero;
        dp.fadeFactor = 0.9f;
    }

    static bool HasDecalFeature()
    {
        foreach (string g in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(g));
            if (rd == null) continue;
            foreach (ScriptableRendererFeature f in rd.rendererFeatures)
                if (f is DecalRendererFeature) return true;
        }
        return false;
    }

    static T GetOrAddVC<T>(VolumeProfile p) where T : VolumeComponent
    {
        T c;
        if (p.TryGet<T>(out c)) return c;
        c = p.Add<T>(false);
        c.name = typeof(T).Name;
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    static Texture2D ImportTex(string path, bool normal, bool linear, bool alpha)
    {
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " 를 못 찾았어요."); return null; }
        bool changed = false;
        if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
        if (linear && ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
        if (alpha && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (changed) ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ───────────── 5. 술집 밝게 (술통 조명 + 노출) ─────────────
    [MenuItem("Tools/Final/5. 술집 밝게 (술통 조명, 전체 노출)")]
    static void BrightenBar()
    {
        if (!CheckScene()) return;

        // 술통 위쪽에 따뜻한 조명 (벽에 걸린 램프 느낌)
        Transform barrels = FindOrCreate("Barrels", null).transform;
        GameObject lightGo = FindOrCreate("BarrelLight", barrels);
        Undo.RecordObject(lightGo.transform, "Barrel light");
        lightGo.transform.position = new Vector3(-3.6f, 1.9f, 2.2f);
        Light l = GetOrAdd<Light>(lightGo);
        Undo.RecordObject(l, "Barrel light settings");
        l.type = UnityEngine.LightType.Point;
        l.color = new Color(1f, 0.72f, 0.45f);
        l.range = 3.5f;
        l.intensity = 3f;
        l.shadows = UnityEngine.LightShadows.Soft;

        // 술통 재질을 조금 밝게
        Material barrelMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_Final_Barrel.mat");
        if (barrelMat != null)
        {
            barrelMat.SetColor("_BaseColor", new Color(1.25f, 1.15f, 1.05f));
            barrelMat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(barrelMat);
        }

        // 전체 노출 올리기 (ACES 톤매핑으로 어두워진 만큼)
        VolumeProfile prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Final/Final_Profile.asset");
        ColorAdjustments ca;
        if (prof != null && prof.TryGet<ColorAdjustments>(out ca))
        {
            ca.postExposure.Override(0.9f);
            EditorUtility.SetDirty(prof);
        }

        AssetDatabase.SaveAssets();
        MarkDirty();
        EditorUtility.DisplayDialog("Final 도구", "술통 조명을 달고 전체 노출을 올렸어요.\n\n더 밝게: BarrelLight의 Intensity\n전체 밝기: Final_Profile > Color Adjustments > Post Exposure\n\nCtrl+S로 저장하세요.", "확인");
    }

    // ───────────── 7. 초롱을 천장에 매달기 (줄) ─────────────
    [MenuItem("Tools/Final/7. 초롱 천장에 매달기 (줄 달기)")]
    static void HangLantern()
    {
        if (!CheckScene()) return;
        GameObject lantern = GameObject.Find("Final_Lantern");
        if (lantern == null) { EditorUtility.DisplayDialog("Final 도구", "Final_Lantern을 찾을 수 없어요. 6번 메뉴로 먼저 만드세요.", "확인"); return; }

        // 천장 아랫면 높이 (Ceiling 오브젝트가 있으면 그 아랫면, 없으면 4.95)
        float ceilingY = 4.95f;
        GameObject ceiling = GameObject.Find("Ceiling");
        if (ceiling != null)
        {
            Renderer cr = ceiling.GetComponent<Renderer>();
            if (cr != null) ceilingY = cr.bounds.min.y;
        }

        // 초롱 손잡이 꼭대기 (메시에서 가장 높은 정점)
        MeshFilter mf = lantern.GetComponent<MeshFilter>();
        Vector3 topPoint = lantern.transform.position;
        if (mf != null && mf.sharedMesh != null)
        {
            float best = float.MinValue;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 w = lantern.transform.TransformPoint(v);
                if (w.y > best) { best = w.y; topPoint = w; }
            }
        }

        float length = Mathf.Max(0.05f, ceilingY - topPoint.y);
        Transform cordT = lantern.transform.Find("Cord");
        GameObject cord;
        if (cordT != null) cord = cordT.gameObject;
        else
        {
            cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cord.name = "Cord";
            Undo.RegisterCreatedObjectUndo(cord, "Cord");
            Collider c = cord.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            cord.transform.SetParent(lantern.transform, true);
        }
        Undo.RecordObject(cord.transform, "Cord");
        // 기본 Cylinder는 높이 2 → y 크기는 길이의 절반, 위치는 손잡이 꼭대기와 천장의 가운데
        cord.transform.rotation = Quaternion.identity;
        cord.transform.position = new Vector3(topPoint.x, topPoint.y + length * 0.5f, topPoint.z);
        Vector3 parentScale = lantern.transform.lossyScale;
        cord.transform.localScale = new Vector3(0.012f / parentScale.x, length * 0.5f / parentScale.y, 0.012f / parentScale.z);

        Material metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mid/Materials/Mat_Mid_Metal.mat");
        if (metal == null) metal = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Mat_Final_ShakerMetal.mat");
        if (metal != null) cord.GetComponent<MeshRenderer>().sharedMaterial = metal;

        MarkDirty();
        EditorUtility.DisplayDialog("Final 도구", "초롱 손잡이 꼭대기에서 천장까지 줄을 달았어요.\n초롱을 옮기면 이 메뉴를 다시 누르세요.\nCtrl+S로 저장하세요.", "확인");
    }

    // ───────────── 8. 이름표 12개 붙이기 (S30의 FinalLabel 스크립트) ─────────────
    [MenuItem("Tools/Final/8. 이름표 12개 붙이기")]
    static void AddLabels()
    {
        if (!CheckScene()) return;

        // FinalLabel 스크립트를 이름으로 찾음 (S30 폴더가 없어도 이 도구가 깨지지 않게)
        System.Type labelType = null;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            labelType = asm.GetType("FinalLabel");
            if (labelType != null) break;
        }
        if (labelType == null)
        {
            EditorUtility.DisplayDialog("Final 도구", "FinalLabel 스크립트를 찾을 수 없어요.\nGitHub Desktop에서 Pull해서 S30 폴더를 받은 뒤 다시 누르세요.", "확인");
            return;
        }

        // ⑤ 조명 1: 선반 가운데에 가장 가까운 유리 셰이더 술병
        GameObject bottle = null;
        float best = float.MaxValue;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;
            if (m == null || m.shader == null || m.shader.name != "CG/Final_Glass") continue;
            if (r.name.StartsWith("WineGlass")) continue;
            float d = (r.transform.position - new Vector3(0f, 2f, 3.8f)).sqrMagnitude;
            if (d < best) { best = d; bottle = r.gameObject; }
        }

        string log = "";
        int count = 0;
        count += PutLabel(FirstChild("Stools"), labelType, "[중간] ① 반복문 메시: 바 스툴", new Vector3(0f, 1.1f, 0f), ref log);
        count += PutLabel(GameObject.Find("CeilingFan"), labelType, "[중간] ④ 변환: 실링팬 (2단계 부모-자식)", new Vector3(0f, -0.5f, 0f), ref log);
        count += PutLabel(GameObject.Find("NeonBoard"), labelType, "[중간] 추가 요소: 네온 간판 (③ GL)", new Vector3(0f, -0.6f, 0f), ref log);
        count += PutLabel(FindPath("Barrels/Barrel_1"), labelType, "[기말] 코드 메시: 각진 술통", new Vector3(0f, 1.2f, 0f), ref log);
        count += PutLabel(GameObject.Find("Final_Lantern"), labelType, "[기말] ProBuilder 메시: 초롱", new Vector3(0f, -0.55f, 0f), ref log);
        count += PutLabel(bottle, labelType, "[기말] ⑤ 조명 1: 유리 셰이더 (술병)", new Vector3(0f, 0.7f, 0f), ref log);
        count += PutLabel(FindPath("Tables/TableSet_R/Table"), labelType, "[기말] ⑤ 조명 2: 툰 셰이더 (테이블, 의자, 스툴)", new Vector3(0f, 1.2f, 0f), ref log);
        count += PutLabel(FindPath("CameraPath/Point_03"), labelType, "[기말] ⑥ 카메라 경로: 경유점 10개 곡선 (C 키)", new Vector3(0f, 0.3f, 0f), ref log);
        count += PutLabel(FindPath("FinalProps/WineGlass_Full"), labelType, "[기말] ⑥ 곡면 메시: 와인잔 (베지어 회전 곡면)", new Vector3(0f, 0.45f, 0f), ref log);
        count += PutLabel(FindPath("Decals/Decal_WineStain_Floor"), labelType, "[기말] 심화: 데칼: 와인 얼룩", new Vector3(0f, 0.3f, 0f), ref log);
        count += PutLabel(GameObject.Find("Global Volume"), labelType, "[기말] 심화: 포스트프로세싱: 색 보정, 비네트", new Vector3(0f, 0.4f, -1f), ref log);
        count += PutLabel(GameObject.Find("Final_ReflectionProbe"), labelType, "[기말] 심화: 반사: Reflection Probe (카운터)", new Vector3(0f, -0.2f, 0f), ref log);

        MarkDirty();
        Debug.Log("이름표 " + count + "/12\n" + log);
        EditorUtility.DisplayDialog("Final 도구", "이름표 " + count + "/12개를 붙였어요.\n\n" + log + "\n위치는 각 오브젝트의 FinalLabel > Offset으로 조절하세요.\nCtrl+S로 저장하세요.", "확인");
    }

    static GameObject FirstChild(string parentName)
    {
        GameObject p = GameObject.Find(parentName);
        if (p == null || p.transform.childCount == 0) return null;
        return p.transform.GetChild(0).gameObject;
    }

    static GameObject FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;
        Transform t = root.transform;
        for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);
        return t != null ? t.gameObject : null;
    }

    static int PutLabel(GameObject go, System.Type type, string text, Vector3 offset, ref string log)
    {
        if (go == null) { log += "[못 찾음] " + text + "\n"; return 0; }
        Component c = go.GetComponent(type);
        if (c == null) c = Undo.AddComponent(go, type);
        SerializedObject so = new SerializedObject(c);
        SerializedProperty pLabel = so.FindProperty("label");
        SerializedProperty pOffset = so.FindProperty("offset");
        if (pLabel != null) pLabel.stringValue = text;
        if (pOffset != null) pOffset.vector3Value = offset;
        so.ApplyModifiedProperties();
        log += "[붙임] " + go.name + "\n";
        return 1;
    }

    // ───────────── 도우미 ─────────────
    static bool CheckScene()
    {
        string sceneName = EditorSceneManager.GetActiveScene().name;
        if (sceneName != "Final_Bar")
        {
            EditorUtility.DisplayDialog("Final 도구", "Final_Bar 씬을 열고 실행하세요. (지금 씬: " + sceneName + ")", "확인");
            return false;
        }
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Final 도구", "Play를 끄고 실행하세요.", "확인");
            return false;
        }
        return true;
    }

    static Material GetOrCreateMat(string name, Shader shader)
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader) m.shader = shader;
        return m;
    }

    static Material GetOrCreateCopy(string name, Material src, Shader fallback)
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = src != null ? new Material(src) : new Material(fallback);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static Texture2D FindTexture(string exactName, bool asNormalMap = false)
    {
        foreach (string guid in AssetDatabase.FindAssets(exactName + " t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) != exactName) continue;
            if (asNormalMap)
            {
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        Debug.LogWarning(exactName + " 텍스처를 못 찾았어요.");
        return null;
    }

    static GameObject FindOrCreate(string name, Transform parent)
    {
        Transform found = parent != null ? parent.Find(name) : null;
        if (found == null && parent == null)
        {
            GameObject g = GameObject.Find(name);
            if (g != null) found = g.transform;
        }
        if (found != null) return found.gameObject;

        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c == null) c = Undo.AddComponent<T>(go);
        return c;
    }

    static void SetMat(GameObject go, Material m)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null) return;
        Undo.RecordObject(r, "Material");
        r.sharedMaterial = m;
    }

    static void MarkDirty()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
