using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 액션의 현재 바인딩(리바인딩 반영)을 지정한 장치의 컨트롤로 해석한다.
    /// 버튼 대응표를 두지 않아 입력 에셋이나 키 설정이 바뀌어도 따라간다.
    /// </summary>
    public static class AgentBindingResolver
    {
        /// <summary>
        /// 누를 컨트롤 묶음을 반환한다. 조합 키는 보조 키가 앞, 주 키가 뒤다.
        /// 단일 바인딩이 조합 키보다 우선하며, 해석할 수 없으면 null이다.
        /// </summary>
        public static List<InputControl> ResolvePress(InputAction action, InputDevice device)
        {
            var bindings = action.bindings;
            List<InputControl> composite = null;
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding binding = bindings[i];
                if (binding.isPartOfComposite)
                    continue;
                if (!binding.isComposite)
                {
                    InputControl control = Find(device, binding.effectivePath);
                    if (control != null)
                        return new List<InputControl> { control };
                    continue;
                }

                composite ??= ResolveModifierComposite(bindings, i, device);
            }

            return composite;
        }

        private static List<InputControl> ResolveModifierComposite(
            UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputBinding> bindings, int head, InputDevice device)
        {
            var modifiers = new List<InputControl>();
            var mains = new List<InputControl>();
            for (int i = head + 1; i < bindings.Count && bindings[i].isPartOfComposite; i++)
            {
                bool isModifier = bindings[i].name != null
                    && bindings[i].name.StartsWith("modifier", System.StringComparison.OrdinalIgnoreCase);
                bool isMain = string.Equals(bindings[i].name, "button", System.StringComparison.OrdinalIgnoreCase)
                    || string.Equals(bindings[i].name, "binding", System.StringComparison.OrdinalIgnoreCase);
                // 방향 복합(up/down 등)은 누르기 대상이 아니다.
                if (!isModifier && !isMain)
                    return null;

                InputControl control = Find(device, bindings[i].effectivePath);
                if (control == null)
                    return null;
                (isModifier ? modifiers : mains).Add(control);
            }

            if (mains.Count == 0)
                return null;
            modifiers.AddRange(mains);
            return modifiers;
        }

        private static InputControl Find(InputDevice device, string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            return InputControlPath.TryFindControl(device, path);
        }
    }
}
