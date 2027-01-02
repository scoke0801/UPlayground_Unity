# River Basin 4km 식생 재생성

대상은 RiverBasin4km 제작 씬의 TerrainData 64개다. 씬이 실제로 참조하는 지형은 Production, Authoring에 나뉜다. WorldBuilder가 지형을 처음 만드는 단계 이후에 적용하는 후처리다. 원본 BiomePreset과 WorldEcology를 다시 굽거나 전체 월드를 재빌드하면 이 결과를 자동으로 재생성하지 않는다.

## 현재 저장본 재생성 · 2027-01-01

현재 적용본은 [월드 작업 상태](../../../docs/work-status/river-basin-world.md)에 기록했다. 기존 에코토프 자료와 섞이지 않도록 작업 폴더는 `output/basin-opt`다. 아래 명령은 저장소 루트 기준이다. 모든 C# 본문은 별도 Editor를 열지 않고 사용권을 받은 Unity MCP에서 실행한다. 재현 작업에서는 촬영·계측 결과 경로를 새 폴더로 바꿔 현재 기록도 보호한다.

1. 저장된 제작 씬의 편집 모드에서 `survey-basin.cs.txt`, `check-basin.cs.txt`의 before, `export-protection.cs.txt`를 순서대로 실행한다. **세 본문의 출력 경로 `output/basin`을 모두 `output/basin-opt`로 교체한 뒤** 호출한다. `Optimization/inventory.cs.txt`로 원본 GUID, 경로, 바이트, 레이어별 해시와 메시를 남긴다. 지형 64개와 각 .meta를 경로 그대로 별도 보관한다.
2. 아래 명령에서 각각 같은 Python 환경을 사용한다. 첫 생성은 이전 분포를 original에 기록한다. 두 번째가 실제 후보로 각 타일의 new 파일을 쓴다. 원본 생성 분포를 최적화 이전 보관본과 비교할 수 있다. 현재 승인 타일은 20, 34, 44다. 새 지도에서 승인 타일의 분포가 달라졌다면 덮어쓰지 않고 검증을 중단한다.

```powershell
uv run --with numpy --with scipy --with pillow python Tools/RiverBasinWorld/Rebuild/generate-basin.py --original
uv run --with numpy --with scipy --with pillow python Tools/RiverBasinWorld/Rebuild/generate-basin.py
uv run --with numpy --with scipy --with pillow python Tools/RiverBasinWorld/Rebuild/generate-basin.py --verify
uv run --with numpy --with scipy --with pillow python Tools/RiverBasinWorld/Rebuild/audit-basin.py
```

3. 지역 재생성은 두 번째 명령에 `--tiles 11 27 35 43`처럼 지정한다. 전역 난수장과 타일 순서, 난수 소비는 유지하며 지정 타일의 new만 교체한다. 최초 실행에는 전체를 만든다. result의 지도는 전체 후보, audit의 수치 표는 남아 있는 new 파일을 포함한 검사다. basin.json의 optimization은 승인 타일, 층별 잔존 비율, 물가 하층, 폭, 군락 처리와 파생 메시를 결정한다. 저층·중층 사이의 이동량은 두 층에서 반대 부호로 반영한다.
4. 기존 `Authoring/BasinGrass` 파생 에셋은 그대로 쓴다. 최초 제작 시에만 `Optimization/blades.py`를 같은 Python 환경에서 실행하고 `Optimization/create.cs.txt`, `Optimization/shade.cs.txt`를 차례로 실행한다. 원본 FBX의 30개 잎마다 뿌리, 굽힘점, 끝점과 위쪽 법선을 사용한다. slim과 reed는 폭 비교용 계산 자료이며 채택 메시 이름은 arc다. 파생본을 새로 만들면 GUID가 달라지므로 기존 .meta를 보존한다.
5. **저장은 `Optimization/bake.cs.txt`로 실행한다.** 원래의 bake-basin은 과거 분포용이다. start를 0부터 8씩 옮겨 count=8씩 저장한다. 한 묶음 안에서 실패하면 Undo를 되돌린다. 활성 레이어 중 noiseSeed 810100~810109만 교체하며 앞쪽의 수작업 레이어는 유지한다. 승인 타일은 쓰지 않고 대조한다. `Optimization/reimport.cs.txt`의 Skip을 0·16·32·48로 바꿔 재임포트하고 씬을 다시 연다. 같은 bake 본문에서 verify=true로 전수 대조하고 check-basin의 after로 원본을 확인한다.
6. 사진은 `Optimization/capture.cs.txt`에서 stage를 before, after로 구분해 8장씩 찍는다. `Optimization/bench.cs.txt`는 청운 격리 Play에서 대화를 마치고 사용한다. site별 90프레임 준비와 900프레임 측정이 끝난 뒤 `instances.cs.txt`와 `motion.cs.txt`를 실행한다. 이동 구간별 수평 입력은 0.65초 정착 후 스틱 전진 0.38로 0.75초, 1로 2.4초(늪은 1.65초), 정지 대기다. 도로에서는 좌우 회전을 각 0.87초 이어서 넣는다. 성능 표와 보호 대조, 갤러리 생성 코드는 Optimization 아래에 있다. 이 기록용 스크립트는 이번 전후의 별도 백업과 중간 마스크, 촬영 조건, 첫 분포의 SHA256 목록이 있어야 한다.

7. `paired.cs.txt`는 원본 분포를 읽어 격리 게임의 512 해상도 타일 복제본에만 적용한다. 같은 시야에서 전후, 후전, 전후로 바꾸며 7개 지점을 계측한다. `control.cs.txt`는 마을의 두 인접 타일 식생 표시만 대조한다. 측정마다 준비 프레임 55개를 제외한다. 숲 가장자리 역순 재검사는 sites에 edge만 남기고 order를 1,0,0,1,1,0으로 바꿨다. 첫 위치 이동 시에는 k의 초기값과 전환 조건에 -180을 적용했고 이후 전환은 -55를 유지했다. 파일명은 reverse-edge.csv로 분리했다. 측정이 끝나면 원래 참조를 복구한다. Play 중에는 한 번에 한 계측기만 실행한다.
8. `Optimization/edge-trial.cs.txt`는 35번의 서쪽 4~80m에만 추가로 주력 풀을 최대 절반까지 덜어낸 복제본을 만든다. 세 분포의 순서를 여섯 가지로 바꿔 각각 300프레임을 측정한다. `paired.cs.txt`의 turn을 true로 바꾸면 마을과 도로에서 카메라가 프레임당 6°씩 회전한다. 정지 결과와 파일을 분리한다. 프레임 측정이 끝나면 `Optimization/strip.cs.txt`로 35번 감량 후보의 세 구도를 검사한다. 이 후보는 저장하지 않는다.
   - `Optimization/memory.cs.txt`의 start를 0부터 8씩 늘려서 실행한다. 전후 생성 레이어만 각각 빈 지형에 넣고 복제한 뒤 Profiler로 측정한다. 같은 해상도와 패치 크기의 빈 지형을 복제해 그 메모리를 뺀다. 이때 원래 분포 파일과 레이어별 원자료가 필요하다. 반응형 지형은 Play 중 복제되므로 원본은 저장본 GUID로 찾는다.
   - 도로 이동 촬영은 첫 12m 동안 방향을 고정한다. 이동 경로별 처음 여섯 사진은 연속 프레임이어야 하며, 사진의 위치와 방위각이 맞지 않으면 같은 입력으로 다시 촬영한다.
9. 승인 후 이번 갤러리와 계측 원자료는 삭제했다. 갤러리 생성 도구를 다시 사용하려면 전후 촬영 자료와 측정값을 새로 수집해야 한다.

### 복구

작업 전 미커밋 지형을 포함한 로컬 원본 묶음은 `output/RiverBasin4km-Ecotope-20270101-before.zip`이다. 복구하려는 시점의 지형을 먼저 별도 보관한다. Unity 사용권과 깨끗한 편집 씬을 확인하고 압축을 별도 작업 폴더에 풀어 압축에 포함된 지형의 상대 경로와 .meta의 GUID를 현재 파일과 대조한다. 후속 변경이 없는 지형만 원래 위치에 되돌리고 재임포트한다. .meta가 일치하면 기존 .meta를 그대로 둔다. 원본을 복원한 뒤 남은 세 파생 프리팹이 참조되지 않는지 확인한다. 커밋 기준 복원은 이번 작업 전 미커밋 자료까지 잃을 수 있다.

## 최초 에코토프 적용 당시의 순서 · 기록용

저장소 루트에서 실행한다. .cs.txt 파일은 Unity MCP execute_code에 넣는 C# 본문이다. 편집 사용권과 저장된 RiverBasin4km 활성 씬이 필요하다. 원본을 별도로 확보한다.

1. survey-basin.cs.txt로 GUID, 높이, 구멍, TerrainLayer 가중치, 수목 위치, 기존 풀 점유 칸을 output/basin에 쓴다. check-basin.cs.txt를 before로 실행해 보호 자료 비교 기준을 남긴다.
2. export-protection.cs.txt로 수면 삼각형과 기반시설, 이동 경로, 상호작용, 전투 공간을 투영한다. 새로 만든 조경과 비워둘 구역은 basin.json의 preserveXZ에 [최소 X, 최소 Z, 최대 X, 최대 Z]로 추가한다. 남서쪽 원점, m 단위, 상한 제외다.
3. 전역 분포와 타일별 후보를 계산했다. docs/work-status/river-basin-ecotope-atlas에 저장된 지도는 당시의 생성 후보를 나타낸다. 현재 생성기는 해당 경로에 쓰지 않는다.
4. bake-basin.cs.txt의 start와 count로 저장할 타일만 지정한다. 번호는 남쪽부터 Z행 × 8 + X열이다. 전체는 0부터 8개씩 8번 실행한다. Undo와 실패 롤백 단위는 한 호출이다. 기존 수작업 레이어 뒤의 noiseSeed 810100~810109만 생성기 소유다. 해당 레이어에 직접 그린 풀은 재생성 때 교체되므로 수작업은 별도 원본 레이어에 둔다. 최초 적용 후 원본 레이어를 뒤에 추가하면 안전 검사가 중단시킨다.
5. 지형을 다시 로드하고 verify=true로 같은 범위를 대조한다. check-basin.cs.txt의 stage를 after로 바꿔 기존 지형과 식생 자료를 대조한다. 적용 전후 capture-basin.cs.txt의 stage, start, count를 지정해 같은 구도를 촬영한다. sample-basin.cs.txt는 격리 Play에서 시작 대화를 마친 뒤 게임 시각을 12시로 맞추고 실행한다. 120프레임을 기록한 CSV 열은 프레임 간격(ms), CPU(ms), GPU(ms), Unity 할당 바이트, 배치, 삼각형, UnityStats.renderTime 순이다.

## 설정

generate-basin.py를 실행한 뒤 같은 uv 명령에서 파일 이름을 audit-basin.py로 바꾸면 원본 수면·보호·구멍·기존 풀 점유 자료를 다시 읽어 신규 뿌리 중첩을 검사하고 seams.csv를 만든다. 런타임 평야 비교는 격리 Play에서 plain-basin.cs.txt의 before로 이동 후 정착을 확인하고 sample-basin.cs.txt의 stage를 plain-before로 실행한다. CSV가 기록된 후 plain-basin.cs.txt의 after로 표시 거리를 복원하고 plain-after를 측정한다. 두 촬영 모두 정오에 맞춘다.

지표 색과 밀도는 기존 TerrainLayer와 알파맵을 그대로 사용한다. 주력 풀 8개 레이어는 UPlayGround/Foliage/Grass를 사용한다. UPG_GrassDeformation.hlsl에서 월드 바람과 접촉 변위를 읽으며 그림자 패스에도 포함된다. 밑동은 재질의 _ColorBottom에 의존한다. 억새와 꽃은 PlantGraph와 TGV_CustomGrass이므로 동일한 환경 반응은 보장하지 않는다. 부들·사초·이끼·고사리 전용 신규 모델은 만들지 않았다. 수변은 억새와 무성한 풀, 숲 내부는 음지풀과 기존 낙엽으로 표현했다.

basin.json의 layers 행은 원본 타일, 원본 Detail 인덱스, 목표 메시 높이 하한·상한(m), 폭 배율 하한·상한이다. profiles는 지도 색에 이어 같은 순서의 ㎡당 기본 개체 기대값이다. 순서는 낮은 잔디, 초록 잔디, 겹잎, 마른 풀, 음지풀, 무성한 풀, 긴 풀, 억새, 꽃, 짧은 가을풀이다. 색상은 각 레이어가 참조하는 프리팹 재질을 따른다. 색 변형이 필요하면 원본을 보존하고 별도 재질과 프리팹을 연결한다. 지도 색은 셰이더에 전달되지 않는다.

1m 셀에서 17m와 83m 주변 평균 높이 차, 경사, 남향 일조 추정, 수관과 지표 가중치, 지역, 물까지 거리와 수위차를 평가한다. 69m·17m·4m 난수장은 전체 맵에서 한 번 만든다. 1024 해상도 타일은 1m 결과를 0.5m 하위 칸에 분산한다. 기존 풀 주변은 9m에 걸쳐 감쇠하고 기존 칸에는 추가하지 않는다. 수면 아래와 구멍·보호 칸에는 한 칸 더 여유를 둔다. 지도는 북쪽이 위다. 밀도도는 신규 개체만 나타내며 검은 부분에는 기존 식생이 남아 있을 수 있다.
