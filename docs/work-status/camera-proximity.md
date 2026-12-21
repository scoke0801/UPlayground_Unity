# 캐릭터 근접 페이드와 건물 충돌

## 반영 내용

- CharacterToon과 Silk는 같은 화면 좌표에서 중심부터 시야를 연다. CharacterToon의 색·깊이·법선 패스는 같은 임계값을 쓰고 그림자는 유지한다. 이미 알파 블렌딩을 쓰는 Organza는 불투명도를 연속적으로 낮춘다. lilToon은 기존 컷아웃과 새 노이즈만 쓴다.
- [순위표 생성기](../../Tools/Rendering/GenerateCameraNoise.cjs)는 반복 경계를 고려한 64×64 R8 데이터를 만든다. [Ulichney의 void-and-cluster 논문](https://cv.ulichney.com/papers/1993-void-cluster.pdf)과 [NVIDIA의 블루노이즈 분석](https://developer.nvidia.com/blog/rendering-in-real-time-with-spatiotemporal-blue-noise-textures-part-2/)을 참고했다. 프레임마다 패턴을 교체하지 않는다.
- [Unity의 3인칭 충돌 필터와 반경](https://docs.unity3d.com/ja/Packages/com.unity.cinemachine%402.6/api/Cinemachine.Cinemachine3rdPersonFollow.html)을 참고했다. 지붕 제공 Auto 건물은 기존 암 충돌 검사에 포함한다. 실외에서는 복귀 경로의 첫 지붕 앞까지 거리를 줄인다. [분류와 예외](../../Assets/docs/guide/CAMERA_OCCLUSION_FADE_GUIDE.md)를 따른다.

## 검증

- CameraOcclusion.Tests와 Cinematic.Tests의 dotnet 컴파일 오류 0개, 경고 각각 14개와 26개. 4,096바이트 순위표의 256개 값이 각각 16회 등장한다. 변경 코드의 git diff --check 통과.
- Unity EditMode 32개 통과, 실패·건너뜀 0개. CameraOccluderNameRulesTests, CameraOcclusionFaderTests, ActorCameraProximityDitherTests를 실행했다. 건물 벽 충돌과 프록시 미생성, 반대편이 열린 지붕 경로, 최소 거리 안쪽 수축을 포함한다.
- 실제 CameraSettings와 활성 페이드 기능으로 프리팹의 물리 콜라이더를 분류했다. TV_House_Cottage 4개, LakeHouse_Boathouse 3개, House_Tile_A·HarborHouse·CastleTownHouse 각 1개 모두 카메라 차단으로 판정했다. 씬의 실제 배치·충돌 레이어는 별도 확인 대상이다.
- Unity Editor에서 CharacterToon·Silk·SilkShadow·Organza 기본 패스 13개 컴파일 성공. CharacterToon의 사망 디졸브 함수 ClipDeathDissolve에 초기화 관련 경고 1건이 있다. Organza의 _MainTex 오류는 별도 MCP 검사 코드의 Material.mainTexture 조회에서 발생했고 아래 렌더 검사 중 추가로 발생하지 않았다.
- 256×256 시험용 평면에 실제 블루노이즈를 연결해 GPU 알파를 읽었다. 가시도 0·25·50·75·100%에서 불투명 3종의 전체 평균은 0·23.6·73.7·96.2·100%, 중앙 64×64 평균은 0·0·3.1·62.9·100%로 일치했다. Organza는 원단 마스크 안에서 전체 평균이 0·7.7·24.0·31.3·32.5%였다. 실제 캐릭터·게임 카메라 촬영과 Play Mode는 미수행이다.
- **사용자 테스트 대기**. 새 Play 세션에서 TPS로 건물에 등을 대고 카메라를 좌우로 돌린다. 벽 3m 이내와 처마 아래에서 실내가 보이지 않고, 떨어지면 부드럽게 복귀해야 한다. 문 안쪽에서도 외벽을 통과하지 않아야 한다. 좁은 골목과 나무 아래에서 불필요하게 당겨지는지 확인한다.
- 같은 동작을 락온과 일반 시점에서 반복한다. 얼굴·머리·겉옷의 겹침, 조준점 시야, 정지 시 점의 뭉침, 이동 중 깜빡임과 복귀 시 잔상을 확인한다. 실패 시 건물 위치와 카메라 방향, 캐릭터, 화면을 기록한다.
