---
name: uplayground-recorder
description: UPlayground Unity 에디터에서 플레이 화면을 녹화하거나 Game View의 전투·UI·연출을 MP4로 촬영할 때 Unity Recorder를 사용한다. 에디터 창 전체 녹화와 빌드 촬영은 제외한다.
---

# 에디터 플레이 화면 녹화

에디터 동영상은 `Packages/manifest.json`에 등록된 Unity Recorder의 **Movie Recorder → Game View**로 촬영한다. Inspector, Scene View, 운영체제 창은 포함되지 않는다. 빌드에는 Recorder를 사용할 수 없다. Windows 개발 빌드 촬영은 [Tools/Film](../../../Tools/Film/README.md)을 따른다.

## 촬영 준비

1. 장면, 입력 순서, 시작·종료 기준을 정한다. 별도 지정이 없으면 1920×1080, 고정 60fps, MP4 고품질로 설정한다. 고정 프레임 촬영본으로 실제 실행 성능을 판정하지 않는다.
2. [격리 Play 절차](../../../.claude/skills/uplayground-playtest/SKILL.md#격리-play)에 따라 Unity 사용권을 받고 현재 상태를 확인한다. 다른 녹화가 진행 중이면 건드리지 않는다. 기존 Game View 해상도와 음소거 상태를 기록한다.
3. 격리 Play에서 로딩과 장면 준비를 마친다. 화면 크기가 바뀌면 UI 배치와 카메라 구도를 다시 확인한다. 같은 구간에 FilmSession, 수동 프레임 덤프, 별도 AudioRenderer를 함께 실행하지 않는다.

## Unity Recorder 실행

직접 조작할 때는 **Window → General → Recorder → Recorder Window**에서 Movie를 추가하고 위 설정을 적용한다. 자동 촬영은 설치된 패키지의 `Samples~/` 아래 `MovieRecorderExample.cs`를 기준으로 Editor에서 다음 순서로 실행한다.

1. `ScriptableObject.CreateInstance`로 `RecorderControllerSettings`와 `MovieRecorderSettings`를 만든다. Movie의 `Enabled = true`, `ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 }`으로 설정한다. 요청 해상도가 있으면 그 값을 쓴다.
2. `EncoderSettings`에 `CoreEncoderSettings`를 지정하고 `Codec = CoreEncoderSettings.OutputCodec.MP4`, `EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High`, Movie의 `CaptureAlpha = false`를 적용한다. `CaptureAudio`는 소리 포함 여부에 맞춘다. `OutputFile`에는 새로 만든 `output/<작업명>/<테이크>/` 아래 확장자 없는 절대 경로를 넣는다.
3. 컨트롤러 설정에 `AddRecorderSettings(movie)`, `SetRecordModeToManual()`, `FrameRatePlayback = FrameRatePlayback.Constant`, `FrameRate = 60f`를 적용한다. 길이가 정해졌으면 수동 모드 대신 `SetRecordModeToFrameInterval(0, 프레임수 - 1)`을 쓴다.
4. `new RecorderController(settings)`로 만든 인스턴스를 종료까지 유지한다. `PrepareRecording()` 후 `StartRecording()`이 true일 때 입력을 시작한다. 실패하면 콘솔의 원인을 확인한다. 프레임 진행을 막는 동기 대기는 피한다.
5. 종료 지점이나 예외 발생 시 본인이 만든 컨트롤러의 `StopRecording()`으로 정리한다. 구간 자동 종료는 `IsRecording()`이 false가 된 것을 확인한다. 녹화가 끝난 뒤 임시 설정 객체를 정리하고 변경한 해상도·음소거를 복원한다. Play 정리와 사용권 반환은 격리 Play 절차를 따른다.

저장된 MP4의 길이·해상도·프레임률과 시작·핵심 동작·끝 화면을 확인한다. 소리를 요청받았으면 실제 재생해 무음과 싱크를 확인한다. 결과 경로와 확인하지 못한 항목을 보고한다.
