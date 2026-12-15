# 캐릭터별 스킬 트리 확장 상태

[설계 정본](../../Assets/docs/design/combat/player/CHARACTER_SKILL_TREE_EXPANSION.md) · [전투 위키](../wiki/combat.md)

**구현 반영 · 관련 EditMode 48/48 통과 · 사용자 테스트 대기.** 캐릭터 성장 트리 버전 2를 적용했다. 사용자가 직접 확인할 항목은 실제 전투에서의 기술 선택과 조작감이다.

## 반영 범위

- [트리 12개](../../Assets/10.Datas/Party/SkillTree) 각각 생존·공격·전용 기술에 8개씩, 유료 24개와 경로별 33점이다. 장착 가능한 기술은 카타나 두 인물에게 6개씩, 나머지는 5개씩이다. 기본 기술을 제외한 4개는 1·1·1·3점으로 배운다. [개별 습득 순서](../../Assets/docs/design/combat/player/CHARACTER_SKILL_TREE_EXPANSION.md#인물별-기술-경로)를 참고한다.
- [장착 기술](../../Assets/10.Datas/Ability/Player)은 카타나 외 8종에 4개씩 만들었다. 기존 모션과 타격·발사 이벤트를 재사용하고 별도 판정 데이터, 쿨다운, 비용과 한국어 설명을 제공한다. 기술 풀을 공유하는 무기도 해금 순서·강화·장착 기록은 인물별이다. 레이네는 실제 슬롯인 Player.Spear.Ultimate에 연결했다.
- [성장 서비스](../../Assets/02.Scripts/Data/Party/CharacterSkillProgressionService.cs)는 초기 편성과 직접 편성에 잠금을 적용하고 재분배 시 잠긴 장착 기술을 지운다. [파티 관리](../../Assets/02.Scripts/Manager/Party/PartyManager.SkillGrowth.cs)는 보유 여부와 전투 상태를 검사한다. [동료 직접 공격](../../Assets/02.Scripts/GameActor/Object/Player/CompanionActor.Combat.cs)에도 해당 인물의 피해와 무력화 강화를 적용한다.
- [기본 맵](../../Assets/10.Datas/Map/MapConfigDatabase.asset)의 두 궁극기 시작 지급을 제거했다. 단독 해금 10명은 저장된 유료 랭크를 지출에서 제외해 기존 구매자에게 3점이 돌아간다. 아린·라온의 음양참은 이전 구매 또는 시작 지급 여부를 유지한다. 전용 기술의 첫 랭크와 반복 강화를 분리하고 기존 상한 초과 투자는 재분배 전까지 유지한다. 미등록 ID와 상위 버전은 원본 보관 중 해당 인물의 변경을 막는다.
- [성장 화면](../../Assets/02.Scripts/UI/Scene/Growth/UI_Scene_SkillTree.cs)에 기본 궁극기, 인물별 점수와 포커스, 세 경로, 선행을 포함한 비용, 습득 직후 장착 선택과 취소, 무료 재분배 미리보기를 반영했다. [저작 가이드](../../Assets/docs/guide/CHARACTER_GROWTH_SYSTEM_GUIDE.md)를 갱신했다.

## 검증 근거

- Codex가 Unity Editor에서 [트리 검증기](../../Assets/02.Scripts/Data/Editor/Party/CharacterSkillTreeValidator.cs)를 실행해 오류 0건을 확인했다. [Ability 검증기](../../Assets/02.Scripts/Data/Editor/Ability/AbilityDataValidator.cs)로 신규 기술 32개와 실제 세트 10개를 검사했다. 오류·경고 없이 한국어 이름의 번역 키 누락 안내 32건이 남았다. 미등록 현지화 키를 만들지 않았다.
- [지역 성장 기록](region-progression-simulation.md)의 설아 TautString 실패는 공격 경로 말단이 일반 능력치만 주던 문제다. 기존 공격력 강화는 보존하고 마지막에는 다섯 번째 화살 피해를 강화한다.
- 최초 관련 검사 45건 중 2건 실패 후 라온 선행 경로 테스트와 재분배 입력 차단용 CanvasGroup 초기화를 수정했다. 최종 Unity EditMode 작업 `65cba6eb1d78478ca2751a0509bb5a0b` 48건 통과, 실패·건너뜀 0건. [성장·저장](../../Assets/Tests/EditMode/Ability/CharacterSkillProgressionServiceTests.cs), [라온 연계](../../Assets/Tests/EditMode/Ability/RaonComboTrainingTests.cs), [화면](../../Assets/Tests/EditMode/UI/SkillTreeVisualTests.cs) 검사를 실행했다. 전원 기술 4개 습득·장착·저장·99점 완성·초기화와 구형 저장 이전을 포함한다.
- 실제 UI 프리팹에 테스트용 파티를 연결한 1920×1080 캡처에서 12개 탭과 5단 경로, 궁극기 무료 표시를 확인했다. 운영 중인 RiverBasin4km 세션에서는 읽기 전용 조회로 라온·아린 모두 레벨 1, 성장 포인트 0, 트리 버전 2, 궁극기 조회 성공, 발동 준비 전을 확인했다. 사용자 세션에 입력·치트·저장은 하지 않았다.
- 일회성 변환 도구는 제거했다. 8개 세트에서 기술 풀 이외의 자동 직렬화 필드는 제외했다. Player·Addressables 빌드는 지시가 없어 미수행이다.

## 사용자 테스트 대기

1. 새 게임과 기존 저장 복사본에서 기본 궁극기와 게이지 충전 후 발동, 교체·합동 참가, 음양참 또는 환급 점수를 확인한다. 실제 디스크 저장 왕복은 미검증이다.
2. 레벨 2·7·23에서 키보드와 패드로 인물별 투자, 포커스 복귀, 장착 교체·취소, 재분배와 전투 중 조회 제한을 확인한다. 같은 무기 두 인물의 전투 선택 차이와 초반 비용을 평가한다.
3. 신규 기술의 실제 타격·발사·소모량과 동료 교체 전후의 체감 피해는 미검증이다. 기존 동료 AI는 직접 충돌을 요구해 발사체 전용 기술은 선택하지 않는다. 기존 창 기본기 Player.Default.Ability는 직접 타격 데이터가 비어 있어 별도 전투 검토가 필요하다. 이번에 추가한 창 기술 4개는 타격 이벤트가 있는 모션을 쓴다.
