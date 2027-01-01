# 타격 한 번의 형태를 설계하는 법

## 형태

`Assets/03.Prefabs/Effects/ImpactLab`에서 가장 가까운 예를 열어 프리팹과 같은 이름의 메시를 함께 확인한다. 화면이 작아도 공격 방향과 접점이 먼저 보여야 한다.

| 동작 | 출발점 | 유지할 특징 |
|---|---|---|
| 연타·교차 | BladeNick, MoonCross | 작은 사선 한 번, 교차 폭과 길이가 다른 두 획 |
| 발도·관통 | DrawCut, LanceTip | 넓게 끊기는 가로 베기, 깊이 축을 따라 빠지는 창끝 |
| 창대·방패 | LanceHaft, ShieldBash | 짧게 부서지는 둔탁한 면, 양옆으로 벌어지는 빈 공간 |
| 도끼·대검 | AxeSunder, EarthBreak | 솟구치는 파열과 저공으로 퍼지는 먼지의 높이 차이 |
| 화살·마법 | ArrowBloom, AstralHit | 세 갈래 깃, 중심을 비운 별 파편 |

중심부의 짧은 고온색, 흐름을 드러내는 중간색, 가장자리의 어두운 잔해를 따로 본다. 시선이 고정되는 곳에 가장 큰 명암 차를 한 번만 둔다. 다단 기술은 상승과 낙하처럼 연속된 방향을 보여 주고 두 시점 사이에 적이 드러나게 한다.

## 메시와 입력 계약

`Assets/06.Shaders/ImpactWash.shader`의 `Wash`와 `Flame`은 곡선을 따라 폭이 바뀌는 띠를 쓴다. 한 획의 예시다. `t`는 0에서 1, `i`는 획 번호다.

```csharp
var center = Vector3.Lerp(a, b, t) + bend * (4 * t * (1 - t));
var tangent = b - a + bend * (4 - 8 * t);
var side = Vector3.Cross(normal, tangent).normalized;
var w = width * (.49f + .66f * Mathf.Sin(Mathf.PI * t)) * (1.08f - .42f * t);
vertices.Add(center - side * w);
vertices.Add(center + side * w);
uv.Add(new Vector2(2 * i + t, 0));
uv.Add(new Vector2(2 * i + t, 1));
```

- 예시 분할은 28구간이다. 연속한 두 정점 쌍을 삼각형 둘로 잇고 새 획마다 인덱스를 끊는다. 접선과 법선의 평행 구간을 피하고 bounds를 갱신한다. 적이 있는 중앙을 비워 둘 때는 양쪽 뿌리의 깊이·폭·굽힘을 다르게 준다.
- 메시 렌더러를 Local로 맞춘다. 활성 스트림 순서는 `Position, Color, UV, AgePercent`다. TEXCOORD0.z가 수명 비율이다. x에서 획 번호를 복원해 노이즈 위치를 달리한다. 획의 양 끝과 폭의 바깥은 투명하게 닫고, 내부의 밝은 면은 외곽보다 먼저 끊는다.
- 원본 `Assets/ExternalAssets/FX/Hovl Studio/HSFiles/Textures`의 Noise28, Noise35를 각각 `_Grain`, `_Eddy`로 참조한다. `_Mask`에는 Smoke12, 섬광에는 Crack6을 쓴다. `_Form` 0~6은 Wash, Flame, Smoke, Flash, Mote, Chip, Haze 순이다.
- 블렌딩은 `One OneMinusSrcAlpha`다. 셰이더가 RGB 최댓값으로 색을 정규화하므로 과노출은 겹친 수와 알파를 먼저 낮춘다. 공유 재질의 `_Light` 변경은 모든 사용처에 영향을 준다.

## 시간과 움직임

루트 ParticleSystem은 방출하지 않는다. 단발 자식들은 loop와 playOnAwake를 끄고 Hierarchy 스케일, 버스트, 종료 알파 0을 확인한다. 다음 수치는 기존 시안의 출발점이며 최종 곡선은 해당 프리팹에서 조정한다.

| 층 | 시작과 수명의 예 | 움직임 |
|---|---|---|
| 획 | 즉시와 19ms 뒤, 약 155~296ms | 두 번째 획은 살짝 비틀어 늦게 부서뜨린다 |
| 백열점·파열 | 0~2ms 뒤, 약 90~164ms | 작은 중심은 빠르게 꺼지고 외곽만 퍼진다 |
| 불티·돌·잔불 | 0·21·42ms 뒤, 최대 266·462·586ms | 초속과 감속을 달리하고 무거운 파편부터 떨어뜨린다 |
| 먼지 | 27ms 뒤, 약 337~610ms | 지면을 따라 나오며 빛이 빠진 뒤 흩어진다 |

## 화면에서 다시 고칠 신호

- 같은 높이의 기둥이나 부챗살이 보이면 런타임 선과 Stretch 비율부터 확인한다. 복제 개수를 줄이고 획마다 시작점과 진행축을 다르게 잡는다.
- 사각형 절단면이 보이면 UV 외곽, 포화, 땅과의 교차를 구분한다. 납작한 가로선은 TPS에서 평면을 옆으로 보고 있을 수 있다.
- 시전자 앞에 잔광이 따로 남으면 기술 위치와 모션 위치를 대조한다. 사용자 사진의 흰 선은 다른 효과와 동시에 나올 수 있다. 레이어를 하나씩 격리한 뒤 합성 상태를 다시 본다.
- 같은 색이 화면을 덮으면 동시 피격 수만큼 명중 효과가 겹치는지 확인한다. 기술 본체는 판정 위치에 한 번, 적별 반응은 각 명중에서 처리한다.
