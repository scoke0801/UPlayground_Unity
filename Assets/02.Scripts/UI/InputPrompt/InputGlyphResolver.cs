using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI.InputPrompt
{
    /// <summary>
    /// 글리프 1개 단위. 스프라이트가 있으면 그것을, 없으면 폴백 텍스트(원문 표시 문자열)를 쓴다.
    /// </summary>
    public readonly struct GlyphPart
    {
        public readonly Sprite Sprite;
        public readonly string Text;

        internal readonly string ControlPath;

        internal GlyphPart(Sprite sprite, string text, string controlPath = null)
        {
            Sprite = sprite;
            Text = text;
            ControlPath = controlPath;
        }

        public bool HasSprite => Sprite != null;

        public static GlyphPart Of(Sprite sprite, string text) => new(sprite, text);
        public static GlyphPart TextOnly(string text) => new(null, text);
    }

    /// <summary>
    /// 글리프 해석 결과. 단일 바인딩은 파트 1개, 복합 바인딩(예: Dodge = L1+R1)은 파트 N개를 담는다.
    /// </summary>
    public readonly struct InputGlyphResult
    {
        public readonly bool IsValid;                 // 액션/바인딩을 찾았는가
        public readonly IReadOnlyList<GlyphPart> Parts; // 항상 1개 이상

        private InputGlyphResult(bool isValid, IReadOnlyList<GlyphPart> parts)
        {
            IsValid = isValid;
            Parts = parts;
        }

        public int Count => Parts?.Count ?? 0;
        public GlyphPart Primary => Count > 0 ? Parts[0] : default;

        /// <summary>
        /// 콤보 렌더 템플릿이 없는 작은 버튼에서도 모든 바인딩 파트를
        /// 누락 없이 표시할 수 있도록 폴백 문자열을 만든다.
        /// </summary>
        public string GetDisplayText(string separator = " + ")
        {
            if (Count == 0)
                return string.Empty;

            var labels = new string[Count];
            for (int i = 0; i < Count; i++)
                labels[i] = Parts[i].Text ?? string.Empty;
            return string.Join(separator, labels);
        }

        public static InputGlyphResult Of(IReadOnlyList<GlyphPart> parts) => new(true, parts);
        public static InputGlyphResult Missing(string actionName) =>
            new(false, new[] { GlyphPart.TextOnly(actionName) });
    }

    /// <summary>
    /// (맵, 액션) + 활성 디바이스(+게임패드 브랜드) → 표시할 글리프를 해석한다.
    ///
    /// 컨트롤 스킴 그룹에 의존하지 않는다. 액션의 바인딩을 순회하며 디바이스 레이아웃이
    /// 활성 디바이스와 맞는 바인딩을 골라, 표준 API GetBindingDisplayString으로 controlPath를 얻는다.
    /// 복합 바인딩(OneModifier/2DVector)은 파트별 글리프 리스트로 반환한다.
    /// → 자산(.inputactions) 무수정으로 동작하며, 리바인딩 결과도 자동 반영된다.
    /// </summary>
    public static class InputGlyphResolver
    {
        /// <summary>
        /// 표시 문자열이나 스프라이트를 만들지 않고 해당 장치용 바인딩 존재 여부만 확인한다.
        /// </summary>
        public static bool HasBindingForAction(
            InputAction action,
            ActiveInputDevice device)
            => action != null && FindBindingIndexForDevice(action, device) >= 0;

        public static InputGlyphResult Resolve(string mapName, string actionName,
            ActiveInputDevice device, GamepadBrand brand, InputGlyphDataSO glyphData)
        {
            IInputService inputManager = Svc.Input;
            if (inputManager == null)
                return InputGlyphResult.Missing(actionName);

            InputAction action = inputManager.GetAction(mapName, actionName);
            return ResolveAction(action, device, brand, glyphData, actionName);
        }

        /// <summary>제네릭 브랜드 단축 오버로드.</summary>
        public static InputGlyphResult Resolve(string mapName, string actionName,
            ActiveInputDevice device, InputGlyphDataSO glyphData)
            => Resolve(mapName, actionName, device, GamepadBrand.Generic, glyphData);

        /// <summary>
        /// 아직 InputAction에 적용하지 않은 캡처 경로를 글리프로 변환한다.
        /// 키 설정 화면의 적용 전 미리보기처럼 raw control path만 있는 경우에 사용한다.
        /// </summary>
        public static InputGlyphResult ResolvePaths(
            string modifierPath,
            string controlPath,
            string displayString,
            ActiveInputDevice device,
            GamepadBrand brand,
            InputGlyphDataSO glyphData)
        {
            if (string.IsNullOrWhiteSpace(controlPath))
                return InputGlyphResult.Missing("-");

            string[] displays = string.IsNullOrWhiteSpace(displayString)
                ? Array.Empty<string>()
                : displayString.Split('+');
            var parts = new List<GlyphPart>(string.IsNullOrWhiteSpace(modifierPath) ? 1 : 2);

            if (!string.IsNullOrWhiteSpace(modifierPath))
                parts.Add(MakePathPart(modifierPath, DisplayAt(displays, 0), device, brand, glyphData));

            int controlDisplayIndex = string.IsNullOrWhiteSpace(modifierPath) ? 0 : 1;
            parts.Add(MakePathPart(
                controlPath,
                DisplayAt(displays, controlDisplayIndex),
                device,
                brand,
                glyphData));
            return InputGlyphResult.Of(parts);
        }

        /// <summary>
        /// IInputService(런타임 씬) 없이 <see cref="InputAction"/>을 직접 받아 해석한다.
        /// 에디터 미리보기 등 액션을 외부에서 확보한 경우에 쓴다. 바인딩 메타데이터만 읽으므로
        /// 액션이 Enable 상태가 아니어도 동작한다.
        /// </summary>
        /// <param name="fallbackName">액션/바인딩을 못 찾았을 때 폴백 텍스트로 쓸 이름.</param>
        public static InputGlyphResult ResolveAction(InputAction action,
            ActiveInputDevice device, GamepadBrand brand, InputGlyphDataSO glyphData,
            string fallbackName = null, InputAction sharedModifier = null)
        {
            if (action == null)
                return InputGlyphResult.Missing(fallbackName ?? "?");

            int bindingIndex = FindBindingIndexForDevice(action, device);
            if (bindingIndex < 0)
                return InputGlyphResult.Missing(fallbackName ?? action.name);

            if (sharedModifier != null && action.bindings[bindingIndex].isComposite)
            {
                int shared = FindBindingIndexForDevice(sharedModifier, device);
                if (shared >= 0 && !sharedModifier.bindings[shared].isComposite)
                    bindingIndex = CollapseSharedModifier(action, bindingIndex, sharedModifier.bindings[shared].effectivePath);
            }
            return BuildResult(action, bindingIndex, device, brand, glyphData);
        }

        // 방향이 바뀐 재매핑은 십자 배치로 추론할 수 없으므로 전체 조합을 표시한다.
        internal static string GetDirectionalModifier(InputAction action, string direction)
        {
            if (action == null) return null;
            int root = FindBindingIndexForDevice(action, ActiveInputDevice.Gamepad);
            var bindings = action.bindings;
            if (root < 0 || !bindings[root].isComposite || root + 2 >= bindings.Count)
                return null;

            string path = bindings[root + 1].effectivePath;
            return !string.IsNullOrEmpty(path)
                && CollapseSharedModifier(action, root, path) == root + 2
                && string.Equals(bindings[root + 2].effectivePath, direction, StringComparison.OrdinalIgnoreCase)
                ? path : null;
        }

        // 중앙에 표시한 전환키와 실제 경로가 같은 두 키 조합만 줄인다.
        private static int CollapseSharedModifier(InputAction action, int root, string sharedPath)
        {
            var bindings = action.bindings;
            if (root + 2 >= bindings.Count || (root + 3 < bindings.Count && bindings[root + 3].isPartOfComposite))
                return root;

            var modifier = bindings[root + 1];
            var button = bindings[root + 2];
            return modifier.isPartOfComposite && button.isPartOfComposite
                && string.Equals(modifier.name, "modifier", StringComparison.OrdinalIgnoreCase)
                && string.Equals(button.name, "binding", StringComparison.OrdinalIgnoreCase)
                && string.Equals(modifier.effectivePath, sharedPath, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(button.effectivePath)
                ? root + 2 : root;
        }

        private static InputGlyphResult BuildResult(InputAction action, int bindingIndex,
            ActiveInputDevice device, GamepadBrand brand, InputGlyphDataSO glyphData)
        {
            var bindings = action.bindings;
            var parts = new List<GlyphPart>();

            if (bindings[bindingIndex].isComposite)
            {
                // 복합 바인딩: 뒤따르는 파트 바인딩들을 순서대로(모디파이어 → 바인딩) 글리프화.
                for (int i = bindingIndex + 1; i < bindings.Count && bindings[i].isPartOfComposite; i++)
                    parts.Add(MakePart(action, i, device, brand, glyphData));
            }
            else
            {
                parts.Add(MakePart(action, bindingIndex, device, brand, glyphData));
            }

            return parts.Count > 0 ? InputGlyphResult.Of(parts) : InputGlyphResult.Missing(action.name);
        }

        private static GlyphPart MakePart(InputAction action, int bindingIndex,
            ActiveInputDevice device, GamepadBrand brand, InputGlyphDataSO glyphData)
        {
            // 표시 텍스트는 디바이스별 명칭(예: PS의 "Share")을 반영하도록 표준 API를 쓴다.
            string display = GetCachedDisplayString(action, bindingIndex, device, brand);

            // 조회 키는 GetBindingDisplayString의 out controlPath가 아니라 바인딩 effectivePath에서 뽑는다.
            // out controlPath는 연결된 실제 디바이스에 해석되어 select 같은 버튼은 생성기 키("select")와 어긋날 수 있다.
            // 글리프 데이터 생성기(InputGlyphDataGenerator)와 동일하게 effectivePath 세그먼트를 쓰면 생성·조회 키가 항상 일치한다.
            string lookupKey = ToControlPathSegment(action.bindings[bindingIndex].effectivePath);

            Sprite sprite = null;
            if (glyphData != null) glyphData.TryResolve(device, brand, lookupKey, out sprite);
            return new GlyphPart(sprite, display, action.bindings[bindingIndex].effectivePath);
        }

        // GetBindingDisplayString은 내부에서 InputControlPath.ToHumanReadableString을 거치는데,
        // 이 API는 호출마다 InputControlLayout 캐시를 잡았다 놓기 때문에(마지막 참조가 풀리면
        // 캐시가 통째로 비워진다) 레이아웃을 매번 다시 만든다. 키 설정 목록은 한 번 갱신에
        // 행 수 × 장치 수만큼 호출하므로 이 비용이 그대로 적용 지연으로 나타났다.
        //
        // 결과는 (effectivePath, 장치, 브랜드)에만 의존한다. 리바인딩은 경로만 바꾸므로
        // 캐시를 무효화할 필요가 없고, 장치 연결/해제 때만 비운다.
        private static readonly Dictionary<(string, ActiveInputDevice, GamepadBrand), string>
            DisplayStringCache = new();

        private static bool _deviceChangeHooked;

        private static string GetCachedDisplayString(InputAction action, int bindingIndex,
            ActiveInputDevice device, GamepadBrand brand)
        {
            EnsureDeviceChangeHook();

            string effectivePath = action.bindings[bindingIndex].effectivePath;
            var key = (effectivePath ?? string.Empty, device, brand);
            if (DisplayStringCache.TryGetValue(key, out string cached))
                return cached;

            string display = action.GetBindingDisplayString(bindingIndex,
                out string _ /*deviceLayout*/, out string _ /*controlPath*/);
            DisplayStringCache[key] = display;
            return display;
        }

        private static void EnsureDeviceChangeHook()
        {
            if (_deviceChangeHooked)
                return;

            _deviceChangeHooked = true;

            // 도메인 리로드를 끈 설정에서 중복 구독이 쌓이지 않도록 먼저 떼고 붙인다.
            InputSystem.onDeviceChange -= OnDeviceChanged;
            InputSystem.onDeviceChange += OnDeviceChanged;
        }

        private static void OnDeviceChanged(InputDevice device, InputDeviceChange change)
            => DisplayStringCache.Clear();

        // 도메인 리로드를 끈 에디터 설정에서도 플레이 시작마다 깨끗한 상태로 시작한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            DisplayStringCache.Clear();
            _deviceChangeHooked = false;
        }

        private static GlyphPart MakePathPart(
            string path,
            string display,
            ActiveInputDevice device,
            GamepadBrand brand,
            InputGlyphDataSO glyphData)
        {
            string lookupKey = ToControlPathSegment(path);
            string fallback = string.IsNullOrWhiteSpace(display) ? lookupKey : display.Trim();
            Sprite sprite = null;
            if (glyphData != null) glyphData.TryResolve(device, brand, lookupKey, out sprite);
            return new GlyphPart(sprite, fallback, path);
        }

        private static string DisplayAt(IReadOnlyList<string> displays, int index) =>
            displays != null && index >= 0 && index < displays.Count
                ? displays[index]
                : string.Empty;

        // "<Keyboard>/1" → "1", "<Gamepad>/dpad/up" → "dpad/up", "<Gamepad>/select" → "select"
        // InputGlyphDataGenerator.ToControlPathSegment와 동일 규칙(디바이스 prefix 제거). 키 일관성을 위해 한 규칙을 양쪽에서 쓴다.
        private static string ToControlPathSegment(string effectivePath)
        {
            if (string.IsNullOrEmpty(effectivePath))
                return string.Empty;
            int i = effectivePath.IndexOf(">/", StringComparison.Ordinal);
            return i >= 0 ? effectivePath.Substring(i + 2) : effectivePath;
        }

        // 활성 디바이스에 맞는 바인딩 인덱스(단순 또는 복합). 복합은 첫 파트의 디바이스로 판정한다.
        private static int FindBindingIndexForDevice(InputAction action, ActiveInputDevice device)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if (b.isPartOfComposite)
                    continue; // 파트는 부모(복합)를 통해 처리

                if (b.isComposite)
                {
                    if (CompositeMatchesDevice(bindings, i, device))
                        return i;
                    continue;
                }

                string path = b.effectivePath;
                if (string.IsNullOrEmpty(path))
                    continue;

                if (MatchesDevice(path, device))
                    return i;
            }
            return -1;
        }

        // 복합 바인딩의 디바이스 판정: 첫 번째 파트의 effectivePath 디바이스로 결정.
        private static bool CompositeMatchesDevice(IReadOnlyList<InputBinding> bindings,
            int compositeIndex, ActiveInputDevice device)
        {
            for (int i = compositeIndex + 1; i < bindings.Count && bindings[i].isPartOfComposite; i++)
            {
                string path = bindings[i].effectivePath;
                if (!string.IsNullOrEmpty(path))
                    return MatchesDevice(path, device);
            }
            return false;
        }

        // effectivePath 예: "<Keyboard>/1", "<Mouse>/leftButton", "<Gamepad>/buttonWest"
        private static bool MatchesDevice(string effectivePath, ActiveInputDevice device)
        {
            return (device == ActiveInputDevice.Gamepad) == IsGamepadPath(effectivePath);
        }

        internal static bool IsGamepadPath(string path) =>
            path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("<DualShockGamepad", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("<DualSenseGamepad", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("<SwitchProController", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("<XInputController", StringComparison.OrdinalIgnoreCase);
    }
}
