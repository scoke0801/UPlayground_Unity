using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// uplay 전용 가상 게임패드. Editor 포커스가 없어도 입력이 전달되도록 입력 설정을 잠시 바꾸고,
    /// 해제할 때 장치와 설정을 모두 되돌린다. 도메인 리로드를 꺼서 남은 설정은 다음 플레이에 이어진다.
    /// 그 설정은 실제 패드에도 적용되므로, 다른 게임을 하는 입력이 섞이지 않게 실제 패드는 Editor 안에서만 꺼 둔다.
    /// </summary>
    [InitializeOnLoad]
    internal static class AgentVirtualPad
    {
        private const string DeviceName = "UplayVirtualPad";
        private const string BackgroundKey = "UPlayGround.AgentMcp.PreviousBackgroundBehavior";
        private const string EditorBehaviorKey = "UPlayGround.AgentMcp.PreviousEditorInputBehavior";
        private const string BlockedKey = "UPlayGround.AgentMcp.BlockedPadIds";

        private static readonly Dictionary<InputControl, Vector2> Held = new();
        private static readonly HashSet<InputControl> Released = new();

        static AgentVirtualPad()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.focusChanged -= OnEditorFocusChanged;
            EditorApplication.focusChanged += OnEditorFocusChanged;
            // 리로드를 넘어 남은 장치와 설정은 소유자가 없으므로 정리한다.
            EditorApplication.delayCall += Release;
        }

        public static Gamepad Device { get; private set; }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state is PlayModeStateChange.ExitingPlayMode or PlayModeStateChange.EnteredEditMode)
                Release();
        }

        public static Gamepad Acquire()
        {
            if (Device != null && Device.added)
                return Device;

            InputSettings settings = InputSystem.settings;
            if (SessionState.GetInt(BackgroundKey, -1) < 0)
            {
                SessionState.SetInt(BackgroundKey, (int)settings.backgroundBehavior);
                SessionState.SetInt(EditorBehaviorKey, (int)settings.editorInputBehaviorInPlayMode);
            }

            // 설정을 바꾸기 전에 막아야 그 사이의 실제 입력이 들어오지 않는다.
            foreach (InputDevice device in InputSystem.devices.ToArray())
                Block(device);
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Device = InputSystem.AddDevice<Gamepad>(DeviceName);
            return Device;
        }

        public static void Set(InputControl control, Vector2 value)
        {
            Held[control] = value;
            Released.Remove(control);
            Queue();
        }

        public static void Unset(InputControl control)
        {
            if (!Held.Remove(control))
                return;
            Released.Add(control);
            Queue();
        }

        /// <summary>누르고 있는 모든 컨트롤을 놓는다. 장치는 유지한다.</summary>
        public static void ReleaseAllControls()
        {
            foreach (InputControl control in Held.Keys.ToArray())
                Unset(control);
        }

        /// <summary>한 장치 상태 이벤트에 유지·해제 중인 컨트롤을 모두 써서 서로 덮어쓰지 않게 한다.</summary>
        private static void Queue()
        {
            if (Device == null || !Device.added)
                return;

            using (StateEvent.From(Device, out InputEventPtr eventPtr))
            {
                foreach (InputControl control in Released)
                    Write(control, Vector2.zero, eventPtr);
                foreach (KeyValuePair<InputControl, Vector2> pair in Held)
                    Write(pair.Key, pair.Value, eventPtr);
                InputSystem.QueueEvent(eventPtr);
            }
        }

        private static void Write(InputControl control, Vector2 value, InputEventPtr eventPtr)
        {
            switch (control)
            {
                case InputControl<Vector2> vector:
                    vector.WriteValueIntoEvent(value, eventPtr);
                    break;
                case InputControl<float> axis:
                    axis.WriteValueIntoEvent(value.x, eventPtr);
                    break;
                default:
                    throw new InvalidOperationException("지원하지 않는 컨트롤 형식: " + control.path);
            }
        }

        public static void Release()
        {
            Held.Clear();
            Released.Clear();
            foreach (InputDevice device in InputSystem.devices.Where(d => d.name.StartsWith(DeviceName)).ToArray())
                InputSystem.RemoveDevice(device);
            Device = null;
            InputSystem.onDeviceChange -= OnDeviceChange;
            RestoreSettings();
            // Editor가 뒤에 있을 때 켜면 다음 포커스 전환까지 실제 입력이 들어오므로 돌아올 때 켠다.
            if (UnityEditorInternal.InternalEditorUtility.isApplicationActive)
                Unblock();
        }

        private static void RestoreSettings()
        {
            int background = SessionState.GetInt(BackgroundKey, -1);
            if (background < 0)
                return;
            InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)background;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(EditorBehaviorKey, 0);
            SessionState.EraseInt(BackgroundKey);
            SessionState.EraseInt(EditorBehaviorKey);
        }

        private static void OnEditorFocusChanged(bool focused)
        {
            if (focused && Device == null)
                Unblock();
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected or InputDeviceChange.Enabled)
                Block(device);
        }

        private static void Block(InputDevice device)
        {
            if (device is not (Gamepad or Joystick) || device.name.StartsWith(DeviceName))
                return;

            HashSet<int> blocked = BlockedIds();
            blocked.Add(device.deviceId);
            SessionState.SetString(BlockedKey, string.Join(",", blocked));
            // 누른 채로 꺼지면 눌림이 남는다.
            InputSystem.ResetDevice(device);
            InputSystem.DisableDevice(device);
        }

        private static void Unblock()
        {
            foreach (int id in BlockedIds())
            {
                InputDevice device = InputSystem.GetDeviceById(id);
                if (device != null)
                    InputSystem.EnableDevice(device);
            }

            SessionState.EraseString(BlockedKey);
        }

        private static HashSet<int> BlockedIds() =>
            SessionState.GetString(BlockedKey, string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToHashSet();
    }
}
