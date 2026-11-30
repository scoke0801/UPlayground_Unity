# RiverBasin4km 호숫가 능선 저장본 검사

Unity Editor에서 저장한 `RiverBasin4km.unity`를 다시 열어 검사했다. 아래 좌표는 Unity 월드 단위 m다.

## 양안과 접합부의 육상 통과

1m 간격 지형 표본에서 안정 경사 60도와 반경 0.38m 충돌 캡슐을 사용했다. 물가에서는 각각 Y24, Y15 아래의 표본을 탐색에서 제외했다. 각 사각형에서 Z 증가 쪽부터 반대 가장자리로 보행 연결을 찾았다.

```text
2417/2529/833/947/24 blocked visited 2509
2157/2247/834/931/-100 blocked visited 2632
1407/1505/1000/1081/15 blocked visited 2695
```

## 연장 사면과 기존 길

```text
Road samples 10773 changed 0 max 0
Strong 182/182 min angle 60.94234 at 720.9894 marginal
Collider mismatch: 0
Seam vertices: 7695; largest height delta mismatch in m: 0.000
Village protected samples changed: 0
Submerged shore samples changed: 0
Peak added relief m: 41.38
Prefab instances: 238
Enabled props colliders: 169
Road collider overlap samples: 0
Missing scripts: 0
```

182개 단면은 기존 절벽과 양안 접합부 사이 연장 구간을 검사했다. 각 단면에서 경사 60도 이상이 이어지는 구간의 상승량이 3.5m 이상이었다. 접합부와 양안은 위 캡슐 검사에 포함된다.

## B3 보행 내비게이션

0 우물, 1 북서쪽 길목 주민, 2 첫 전투 장소, 3 어구 창고 앞 샛길, 4·5 B3 교량 양쪽.

```text
0-1:PathComplete ((2321.44, 36.20, 964.57)→(2280.86, 37.37, 1020.58))
1-2:PathComplete ((2280.86, 37.37, 1020.58)→(2253.11, 38.07, 1041.01))
2-0:PathComplete ((2253.11, 38.07, 1041.01)→(2321.44, 36.20, 964.57))
0-3:PathComplete ((2321.44, 36.20, 964.57)→(2347.82, 36.13, 980.60))
3-0:PathComplete ((2347.82, 36.13, 980.60)→(2321.44, 36.20, 964.57))
4-5:PathComplete ((1599.59, 48.07, 1646.89)→(1645.05, 47.65, 1592.35))
5-4:PathComplete ((1645.05, 47.65, 1592.35)→(1599.59, 48.07, 1646.89))
2-4:PathComplete ((2253.11, 38.07, 1041.01)→(1599.59, 48.07, 1646.89))
```

실제 캐릭터의 점프·회피·수영 및 TPS 화면의 미술 품질은 사용자 테스트 대기다.
