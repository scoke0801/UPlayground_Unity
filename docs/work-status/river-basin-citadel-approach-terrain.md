# 성채에서 원형 미궁탑으로 가는 길 주변 사면

## 현재 상태

**구현 반영.** 첨부 화면을 Unity Scene 뷰에서 재현했다. 성채와 원형 미궁탑 사이 갈림길 남쪽의 사면에 찍힌 단차를 풀고, 길을 따라 이어지던 가는 홈을 완화했다. 기존 도로 세 메시의 전체 폭과 인접 2.5m의 지형 높이는 유지했다. [조감 변경 전](evidence/river-basin-citadel-approach-terrain/overview-before.jpg) · [조감 변경 후](evidence/river-basin-citadel-approach-terrain/overview-after.jpg) · [월드·아트 위키](../wiki/world-art.md#riverbasin4km-본편-월드)

## 적용과 검증

- 1m 격자에서 두 타일을 하나의 사면으로 샘플링했다. 국소 요철을 완화하고 마스크 바깥으로 갈수록 보정 폭을 줄였다. 21,545개 표본을 수정했다. 보정 지점의 격자 곡률 합은 약 47% 감소했다. [저작 소스](../../Tools/RiverBasinWorld/Rebuild/citadel-approach-terrain-marks.cs.txt)
- [남쪽 타일](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_3_MarkedFields.asset)과 [북쪽 타일](../../Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/Terrain/Terrain_4_4_MarkedFields.asset)의 높이를 저장했다. 월드 지형을 전체 재생성해 두 파생 타일을 교체하는 경우 이 저작을 다시 적용한다.
- 도로 보호 표본 3,438개와 마스크 밖의 변경 전 높이를 대조했다. 두 타일의 공유 경계 513개 표본 높이차는 0m이며 지형 충돌체 수직 Raycast 112/112가 통과했다. [지상 높이 변경 전](evidence/river-basin-citadel-approach-terrain/ground-before.jpg) · [지상 높이 변경 후](evidence/river-basin-citadel-approach-terrain/ground-after.jpg)

**사용자 테스트 대기.** `CT-01`로 테스트용 슬롯의 RiverBasin4km에서 X 2395 / Z 2071 부근에 접근한 뒤 성채 방향과 미궁탑 갈림길 방향으로 걸어 본다. 눈높이에서 사면이 자연스럽게 이어지고 도로 가장자리에 발이 걸리지 않으면 통과다. `항목 ID / 통과·실패·미수행 / 증상과 위치`로 기록한다.
