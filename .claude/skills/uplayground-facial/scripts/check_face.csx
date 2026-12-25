// Unity MCP execute_code용 읽기 전용 검사. 대상의 실제 경로와 키 계약에 맞춰 아래 입력만 바꾼다.
var paths = new[] {
    "Assets/10.Datas/Actor/P09Silk/Female02_V01/P09_Female02_V01_Facial.asset",
    "Assets/10.Datas/Actor/P09Silk/Female02_V02/P09_Female02_V02_Facial.asset",
    "Assets/10.Datas/Actor/P09Silk/Female01_R03/P09_Female01_R03_Facial.asset"
};
var required = ("Eye_Blink Eye_Blink_L Eye_Blink_R Eye_Smile Eye_Damage Eye_Flat Eye_Soft Eye_Hard Eye_Big Eye_Jito Eye_Fun Eye_ShrinkPupil Eye_WhiteOut " +
    "Brows_High Brows_Low Brows_Up Brows_Down Brows_Hard Brows_Soft Brows_Strong Brows_Weak Brows_Positive Brows_Negative Brows_Flat " +
    "Mouth_Smile Mouth_Smile_Big Mouth_Smile_Teeth Mouth_Negative Mouth_Shout Mouth_Clench Mouth_Tongue Lip_aa Lip_ii Lip_uu Lip_ee Lip_oo").Split(' ');
bool checkOrder = true;
bool checkBlinkSum = true;
var report = new System.Text.StringBuilder();
if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
    return "검사 보류: 편집 모드 유휴 상태에서 실행하세요.";
foreach (var path in paths)
{
    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if (!mesh || !mesh.isReadable || mesh.vertexCount == 0)
    {
        report.AppendLine("검사 불가: " + path);
        continue;
    }
    var errors = new System.Collections.Generic.List<string>();
    int n = mesh.vertexCount;
    var delta = new Vector3[n];
    var sum = new Vector3[n];
    int blinkCount = 0;
    if (checkOrder && mesh.blendShapeCount != required.Length) errors.Add("키 개수");
    for (int k = 0; k < required.Length; k++)
    {
        string name = required[k];
        int index = mesh.GetBlendShapeIndex(name);
        if (index < 0) { errors.Add("누락 " + name); continue; }
        if (checkOrder && index != k) errors.Add("순서 " + name);
        int count = mesh.GetBlendShapeFrameCount(index);
        bool moved = false;
        bool blink = checkBlinkSum && (name == "Eye_Blink" || name == "Eye_Blink_L" || name == "Eye_Blink_R");
        if (blink && (count != 1 || !Mathf.Approximately(mesh.GetBlendShapeFrameWeight(index, 0), 100)))
        {
            errors.Add("100% 단일 프레임 확인 필요 " + name);
            blink = false;
        }
        if (blink) blinkCount++;
        for (int f = 0; f < count; f++)
        {
            System.Array.Clear(delta, 0, n);
            mesh.GetBlendShapeFrameVertices(index, f, delta, null, null);
            for (int i = 0; i < n; i++)
            {
                float squared = delta[i].sqrMagnitude;
                if (float.IsNaN(squared) || float.IsInfinity(squared))
                {
                    errors.Add("잘못된 정점 " + name + "/" + i);
                    break;
                }
                if (squared > 0) moved = true;
                if (blink) sum[i] += name == "Eye_Blink" ? -delta[i] : delta[i];
            }
        }
        if (!moved) errors.Add("위치 변형 없음 " + name);
    }
    if (checkBlinkSum)
    {
        if (blinkCount != 3) errors.Add("좌우 합 검사 불가");
        else
        {
            float maxError = sum.Max(v => v.magnitude);
            if (maxError > 1e-6f) errors.Add("깜빡임 합 오차 " + maxError);
        }
    }
    report.AppendLine(mesh.name + " 정점 " + n + " / 키 " + mesh.blendShapeCount + " / " +
        (errors.Count == 0 ? "통과" : "실패 " + string.Join(", ", errors.ToArray())));
}
return report.ToString();
