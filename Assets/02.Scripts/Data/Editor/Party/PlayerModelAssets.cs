using System.Collections.Generic;
using System.Linq;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace UPlayGround.Data.Editor.Party
{
    /// <summary>제작용 동명 프리팹을 제외하고 출전 주소에 등록한 모델을 찾는다.</summary>
    public static class PlayerModelAssets
    {
        private const string Prefix = "Player/Model/";

        private static IEnumerable<AddressableAssetEntry> Entries =>
            AddressableAssetSettingsDefaultObject.Settings.FindGroup("Player Models").entries
                .Where(entry => entry.address.StartsWith(Prefix, System.StringComparison.Ordinal));

        /// <summary>출전 캐릭터의 모델 경로를 GUID로 해석한다.</summary>
        public static string PathFor(string character) =>
            Entries.Single(entry => entry.address == Prefix + character).AssetPath;

        /// <summary>프리팹의 위치가 바뀌어도 유지되는 출전 주소의 캐릭터 ID를 반환한다.</summary>
        public static IEnumerable<string> Characters => Entries.Select(entry => entry.address.Substring(Prefix.Length));

        /// <summary>검증할 모든 출전 프리팹 경로를 반환한다.</summary>
        public static IEnumerable<string> Paths => Entries.Select(entry => entry.AssetPath);
    }
}
