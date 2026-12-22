using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using P09.Modular.Humanoid.Data;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>선택 화면의 후보 하나. 수백 개를 한꺼번에 읽지 않도록 화면에 보이거나 고를 때 불러온다.</summary>
    internal sealed class AssetChoice
    {
        private const string DataRoot = "Assets/10.Datas/";
        private readonly Func<UnityEngine.Object> _load;
        private UnityEngine.Object _asset;

        public string Title { get; }
        public string Group { get; }
        public string AssetPath { get; }

        /// <summary>이름이나 폴더를 바꿔도 구워 둔 썸네일을 계속 찾는 식별자.</summary>
        public string Id { get; }

        private AssetChoice(string title, string group, string assetPath, string id, Func<UnityEngine.Object> load)
        {
            Title = title;
            Group = group;
            AssetPath = assetPath;
            Id = id;
            _load = load;
        }

        public UnityEngine.Object Load()
        {
            if (_asset == null) _asset = _load();
            return _asset;
        }

        /// <summary>피부처럼 한 파일에 여러 항목이 든 에셋은 경로만으로 구분할 수 없어 객체를 먼저 비교한다.</summary>
        public bool Represents(UnityEngine.Object asset)
        {
            if (asset == null) return false;
            return _asset != null ? _asset == asset : AssetPath == AssetDatabase.GetAssetPath(asset);
        }

        public bool MatchesSearch(string[] words)
        {
            foreach (string word in words)
                if (Title.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0 &&
                    AssetPath.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            return true;
        }

        /// <summary>P09 카탈로그에서 분류한 부품만 후보로 만든다.</summary>
        public static List<AssetChoice> FromCatalog(string label, IEnumerable<ScriptableObject> assets)
        {
            return assets.Where(asset => asset != null)
                .Select(asset => new AssetChoice(DescribePart(label, asset), string.Empty,
                    AssetDatabase.GetAssetPath(asset), GetPartId(asset), () => asset) { _asset = asset })
                .ToList();
        }

        /// <summary>프로젝트에서 지정한 형식의 에셋을 찾는다. 폴더를 지정하면 그 아래만 찾는다.</summary>
        public static List<AssetChoice> FromProject(Type type, string folder = null)
        {
            string filter = "t:" + (type == typeof(GameObject) ? "Prefab" : type.Name);
            string[] guids = folder == null ? AssetDatabase.FindAssets(filter) : AssetDatabase.FindAssets(filter, new[] { folder });
            return guids.Distinct()
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(path => new AssetChoice(SimplifyName(Path.GetFileNameWithoutExtension(path)), DescribeFolder(path, folder),
                    path, AssetDatabase.AssetPathToGUID(path), () => AssetDatabase.LoadAssetAtPath(path, type)))
                .OrderBy(choice => choice.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>방금 만든 결과를 바로 찾도록 최근에 저장한 순서로 정렬한다.</summary>
        public static List<AssetChoice> NewestFirst(IEnumerable<AssetChoice> choices) =>
            choices.OrderByDescending(choice => File.GetLastWriteTimeUtc(choice.AssetPath)).ToList();

        public static string Describe(string label, UnityEngine.Object asset)
        {
            if (asset == null) return "없음";
            return asset is IEditPartData ? DescribePart(label, (ScriptableObject)asset) : SimplifyName(asset.name);
        }

        private static string GetPartId(ScriptableObject asset) =>
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long fileId) ? $"{guid}_{fileId}" : asset.name;

        private static string DescribePart(string label, ScriptableObject asset) =>
            ArmorIndexPresetUtility.TryGetIndex(asset, out int index) ? $"{label} {index:00}" : asset.name;

        private static string SimplifyName(string name) =>
            name.Replace("P09_BuildPreset_", string.Empty).Replace("_BuildPreset", string.Empty);

        private static string DescribeFolder(string path, string searchedFolder)
        {
            string folder = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? string.Empty;
            string root = searchedFolder != null ? searchedFolder.TrimEnd('/') + "/" : DataRoot;
            if (folder + "/" == root) return "기본 폴더";
            return folder.StartsWith(root, StringComparison.Ordinal) ? folder.Substring(root.Length) : folder;
        }
    }
}
