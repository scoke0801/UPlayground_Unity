using UPlayGround.Data.EnumType;
using UPlayGround.Data.UI;

namespace UPlayGround.UI
{
    public enum NewGameStartResult
    {
        Started,
        NoCharacter,
        NoStartMap
    }

    /// <summary>
    /// 새 게임의 시작 순서. 타이틀 메뉴와 Agent 플레이 도구가 함께 써서
    /// 초기화·시작 지급이 두 진입 사이에서 어긋나지 않게 한다.
    /// </summary>
    public static class NewGameStartFlow
    {
        /// <summary>
        /// 진행 상태 초기화 → 시작 맵의 행글라이더 지급 → 시작 캐릭터·시작 스킬 예약 → UI 닫기 → 기본 시작 맵 로드.
        /// 시작할 수 없으면 아무 상태도 바꾸지 않는다.
        /// </summary>
        public static NewGameStartResult TryStart(CharacterActorType character, MapConfigDatabaseSO mapConfig)
        {
            if (character == CharacterActorType.None)
                return NewGameStartResult.NoCharacter;

            string startScene = mapConfig != null ? mapConfig.DefaultStartMapId : null;
            if (string.IsNullOrEmpty(startScene))
                return NewGameStartResult.NoStartMap;

            UISvc.Save.ResetForNewGame();
            UISvc.Inventory.PrepareNewGameStartingGlider(mapConfig.GetNewGameStartingGlider(startScene));
            UISvc.Party.PrepareNewGameStartingCharacter(
                character, mapConfig.GetNewGameStartingSkillNodeIds(startScene));
            UISvc.UI.HideAllUI();
            UISvc.Scene.LoadScene(startScene);
            return NewGameStartResult.Started;
        }
    }
}
