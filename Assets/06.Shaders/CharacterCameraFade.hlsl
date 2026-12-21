// 전신 합성을 쓰지 않는 경로도 화면 중심에 원형 경계를 만들지 않는다.
float CameraCoverage(float2 pixel)
{
    return saturate(_ActorCameraVisibility);
}

void ClipCameraFade(float2 pixel)
{
    UNITY_BRANCH if (_ActorCameraVisibility < 1)
    {
        float coverage = CameraCoverage(pixel);
        int2 cell = int2(fmod(floor(pixel), max(_DitherTex_TexelSize.zw, 1)));
        float threshold = (LOAD_TEXTURE2D(_DitherTex, cell).r * 255.0 + 0.5) / 256.0;
        clip(coverage - threshold);
    }
}
