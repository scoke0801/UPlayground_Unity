# 중앙 성채 군량 검량소 제작 원본

ImageGen의 [정면·후면·좌·우 시안](../../docs/work-status/evidence/citadel/index.html#photo-supply-turnaround-png)을 네 파일로 분리했다. 양쪽 측면 시안이 유사하고 저울이 정면처럼 그려진 탓에 Tripo 결과에서 저울 접시가 겹친다. [원본 측면](../../docs/work-status/evidence/citadel/index.html#photo-supply-raw-front-png)과 [반대편](../../docs/work-status/evidence/citadel/index.html#photo-supply-raw-back-png)에서 처마 끝과 상판이 뭉개진 곳도 확인할 수 있다.

| 항목 | 값 |
|---|---|
| 제작 | Tripo HD v3.5-20261108, 55,000면 제한, 무재질, 4면도 입력 |
| 요청 키 | `uplayground-citadel-grain-weighhouse-20261225-v1` |
| 작업 | `01a2aaea-f9d6-70a3-b6ba-c867a75e5519` |
| 모델 | `01a2aaec-331c-70ef-a95a-a6fefbf5c415` |
| 내보내기 | `01a2aaec-53c2-7555-968c-91ad09e3e4da` |
| 원본 | `WeighHouseRaw.glb`, 52,002삼각형, UV 없음. Git 제외 파일이므로 별도 보존 |

Blender에서 네 기둥과 기와, 양팔저울과 검량대, 저울추·장부·곡물 자루를 직접 구성했다. Tripo 원본과 별도로 제작했으며 원본의 면을 사용하지 않았다. 후면으로 내려가는 부지에 맞춰 바닥 높이를 0으로 두고 기단을 0.95m 아래로 내렸다. 후면 난간은 Blender -Y에 있다. 사용한 알베도 원본은 ImageGen의 `export/Supply.png`이다. 목재·기와·황동·마포 네 구역을 UV로 선택한다. [전체](../../docs/work-status/evidence/citadel/index.html#photo-supply-overview-png)와 [저울](../../docs/work-status/evidence/citadel/index.html#photo-supply-scales-png)은 Blender 렌더다.

## 다시 만들기

아래 명령은 이 폴더에서 Blender 5.2.2 배경 프로세스로 실행한다. 기존 작업 파일을 열지 않는다. 비어 있는 `start.blend`가 없으면 첫 명령으로 만든다. `build.py`는 이 폴더의 FBX, 통계와 보고서용 렌더를 갱신하므로 별도 수정을 먼저 보존한다. `raw.py`는 Tripo 원본을 확인할 때만 실행한다.

```powershell
$exe = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
if (-not (Test-Path start.blend)) {
    & $exe -b --factory-startup --python-expr "import bpy,os; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('start.blend'))"
}
& $exe -b start.blend -t 4 --python-exit-code 1 -P raw.py
& $exe -b start.blend -t 4 --python-exit-code 1 -P build.py
& $exe -b start.blend -t 4 --python-exit-code 1 -P lantern.py
& $exe -b start.blend -t 4 --python-exit-code 1 -P fittings.py
& $exe -b start.blend -t 4 --python-exit-code 1 -P check.py
```

Unity에 사용할 두 파일은 `export/WeighHouse.fbx`와 `export/Supply.png`다. Unity에 복사한 FBX와 meta는 함께 보존한다. `check.py`는 FBX를 다시 열어 LOD 세 단계, 단일 재질과 면적 없는 UV 삼각형을 검사한다. 콜라이더, 상호작용과 조명은 Unity 프리팹에서 연결한다. 기단과 데크 합산 크기는 4.58 × 0.95 × 4.14m이며, 지붕까지 포함한 전체 크기는 5.40 × 5.486 × 4.396m이다.
기둥용 [팔각등](../../docs/work-status/evidence/citadel/index.html#photo-supply-lantern-png)은 별도 파일 `export/Lantern.fbx`다. 검량소와 아틀라스를 공유하며 두 번째 재질 슬롯 `Paper`만 발광한다. 부착점은 벽 철물 위쪽이며 Unity 로컬 +Z로 돌출한다. 발광 중심은 (0, −0.302, 0.25)m이다.

`export/Fittings.fbx`에 든 [판재 마루](../../docs/work-status/evidence/citadel/index.html#photo-supply-PlankDeck-png)와 [무기 걸이](../../docs/work-status/evidence/citadel/index.html#photo-supply-WeaponPeg-png)는 각각 기존 배치의 변환을 그대로 쓰도록 단위 크기로 저장했다. Unity에서 PlankDeck의 크기는 (5, 0.37, 1.85)m, WeaponPeg는 (0.12~0.16, 0.045, 0.15)m로 확인한다. 두 메시 모두 원점은 중앙이고 재질은 Supply다.

