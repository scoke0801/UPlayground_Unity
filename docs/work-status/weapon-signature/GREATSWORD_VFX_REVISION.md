# 대검 궁극기 VFX 개선 (리리·세라)

2026-12-19. **수정 적용·화면 확인 완료, 미술 품질은 사용자 테스트 대기.**

## 요청

내려찍기 효과가 캐릭터·적을 가리고 무게감이 없으며, 휘두르는 궤적도 어색하다.

## 변경

대상 MotionSet과 프리팹은 Git 제외 경로라 diff에 나오지 않는다. 수정 전 원본은 [VFX-before-source.zip](../evidence/greatsword-cross/VFX-before-source.zip)이다.

| 문제 | 변경 |
|---|---|
| 칼을 들어올릴 때부터 검광이 켜짐 | 검광 시작 1.833/3.1/5.233 → 1.933/3.2/5.367초(검 끝 속도 기준) |
| 날 전체가 납작한 면으로 칠해짐 | 검광 범위를 날의 바깥 55%로 축소(`bladeBase`) |
| 허공에 뜬 X자 자국 | `*_Carve`·`*_Cross`의 `베인 자국`·`남은 자국` 비활성. 섬광·파편은 유지 |
| 높은 기둥이 화면을 가림 | `*_Rupture` 기둥 11개의 폭 60%, 높이 38%, 수명 75% |
| 타격 뒤 흔적이 짧음 | 바닥 자국 수명 0.9 → 1.25초, 효과 종료 6.53 → 6.66초 |

검광 변경은 `Lili_Ultimate`·`Sera_Ultimate`·`GreatSword_Signature`, 프리팹 변경은 두 속성 모두에 적용했다. 피해·판정·취소 창·카메라·모션은 바꾸지 않았다.

## 확인 상태

- 수정 전 영상(3인 편성): [리리](../evidence/greatsword-cross/VFX-before-Lili.mp4) · [세라](../evidence/greatsword-cross/VFX-before-Sera.mp4)
- 수정 후 영상: [리리](../evidence/greatsword-cross/VFX-after-Lili.mp4) · [세라](../evidence/greatsword-cross/VFX-after-Sera.mp4). 전후 비교(왼쪽이 수정 전): [리리](../evidence/greatsword-cross/VFX-compare-Lili.mp4) · [세라](../evidence/greatsword-cross/VFX-compare-Sera.mp4)
- 두 캐릭터 모두 휘두르기 3회에서 검광 메시가 그려짐을 프레임별 정점 수로 확인했다(1.97~2.34초, 3.24~3.64초, 5.40~5.87초). X자 자국 제거, 낮아진 기둥, 남는 바닥 자국도 화면에서 확인했다.
- `GreatSword_Signature`는 같은 값을 적용했고 따로 촬영하지 않았다.
- 수정 후 화면에는 '2인 합동 궁극기' 표시와 흰 충격 고리가 일부 프레임에 겹친다. 수정 전 촬영에는 없던 다른 기능이며 이번 변경 대상이 아니다.
- 남은 확인: 세 번의 휘두름 모두 검광 폭이 수정 전의 약 55%로 줄어 약해 보이는지(넓히려면 `bladeBase` 이동 비율 45% → 25%), 균열·흙먼지를 더할지. 조작: 리리·세라로 적 앞에서 궁극기 발동. 기대: 베는 순간에만 검광, 내려찍기 때 캐릭터와 적이 보임. 실패: 검광 누락, 타격이 약하게 느껴짐.

[전투 위키](../../wiki/combat.md)
