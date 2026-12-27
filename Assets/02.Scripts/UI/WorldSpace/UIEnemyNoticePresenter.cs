using System;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 플레이어가 몸을 낮춘 동안 가까운 적의 시야를 바닥에 비추고 머리 위 표시를 채운다.
    /// 월드 HUD 틱에서 갱신한다.
    /// </summary>
    public sealed class UIEnemyNoticePresenter : IDisposable
    {
        private const int SlotCount = 5;
        private const float PickInterval = 0.2f;
        private const float FadeSpeed = 5f;
        // 들킨 순간을 알아볼 수 있도록 가득 찬 표시를 잠깐 남긴다.
        private const float FoundSeconds = 0.45f;
        private const float MarkHeight = 34f;
        private static readonly Color Track = new Color32(17, 21, 32, 200);
        private static readonly Color Calm = new(0.86f, 0.94f, 1f);
        private static readonly Color Alert = new(1f, 0.72f, 0.22f);

        private sealed class Slot
        {
            public EnemyDetection Target;
            public Transform Head;
            public EnemySightView Sight;
            public Image Mark;
            public Image Fill;
            public float Opacity;
            public float Shown;
            public float Found;
        }

        private readonly Slot[] _slots = new Slot[SlotCount];
        private readonly Transform _root;
        private readonly RectTransform _canvas;
        private Camera _camera;
        private IInputService _input;
        private float _nextPick;
        private int _active;

        public UIEnemyNoticePresenter(Transform root, RectTransform canvas, Camera camera)
        {
            _root = root;
            _canvas = canvas;
            _camera = camera;
            for (int i = 0; i < SlotCount; i++) _slots[i] = new Slot();
        }

        /// <summary>표시할 적을 고르고 떠 있는 표시를 갱신한다.</summary>
        public void ManagedLateTick()
        {
            if ((EnemyDetection.Noticing.Count == 0 || EnemyDetection.NoticeProfile == null) && _active == 0) return;
            bool visible = EnemyDetection.NoticeProfile != null && CanPresent() && EnemyDetection.IsPlayerCrouching();
            if (!visible && _active == 0) return;

            if (visible && Time.time >= _nextPick)
            {
                _nextPick = Time.time + PickInterval;
                if (_camera == null && Services.TryGet<ICameraViewService>(out var cameras)) _camera = cameras.GetMainCamera();
                PickTargets(ActorSvc.Objects.Player.transform.position);
            }
            foreach (var slot in _slots)
                if (slot.Target is not null) UpdateSlot(slot, visible);
        }

        /// <summary>표시를 모두 끈다.</summary>
        public void HideAll()
        {
            foreach (var slot in _slots) Release(slot);
        }

        public void Dispose()
        {
            foreach (var slot in _slots)
            {
                Release(slot);
                if (slot.Sight != null) UnityEngine.Object.Destroy(slot.Sight.gameObject);
                if (slot.Mark != null) UnityEngine.Object.Destroy(slot.Mark.gameObject);
            }
        }

        private bool CanPresent()
        {
            if (_input == null) Services.TryGet(out _input);
            return _input != null && _input.CurrentLayer == InputLayer.Level_0
                && Svc.Dialogue?.IsDialogueActive != true && _root.gameObject.activeInHierarchy;
        }

        private void PickTargets(Vector3 player)
        {
            var enemies = EnemyDetection.Noticing;
            float limit = EnemyDetection.NoticeProfile.displayDistance;
            foreach (var slot in _slots)
            {
                if (slot.Target is not null) continue;
                EnemyDetection best = null;
                float nearest = float.MaxValue;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (enemy == null || !enemy.IsNoticing || enemy.IsHiding || IsShown(enemy)) continue;
                    float distance = (enemy.transform.position - player).sqrMagnitude;
                    if (distance >= nearest || distance > limit * limit) continue;
                    nearest = distance;
                    best = enemy;
                }
                if (best == null) return;
                Assign(slot, best);
            }
        }

        private bool IsShown(EnemyDetection enemy)
        {
            foreach (var slot in _slots)
                if (ReferenceEquals(slot.Target, enemy)) return true;
            return false;
        }

        private void Assign(Slot slot, EnemyDetection enemy)
        {
            slot.Target = enemy;
            slot.Opacity = slot.Found = 0f;
            slot.Shown = enemy.Notice.Amount;
            slot.Head = enemy.TryGetComponent<GameActor>(out var actor) ? actor.GetSocket(ActorSocketType.UI_HpBar) : null;
            _active++;

            var profile = EnemyDetection.NoticeProfile;
            if (profile.sightMaterial != null)
            {
                if (slot.Sight == null) slot.Sight = EnemySightView.Create(null);
                slot.Sight.Show(enemy, profile.sightMaterial);
            }
            if (profile.markSprite == null) return;
            if (slot.Mark == null)
            {
                slot.Mark = UIBreakInteraction.MakeImage(_root, "NoticeMark", MarkHeight, MarkHeight);
                slot.Fill = UIBreakInteraction.MakeImage(slot.Mark.transform, "Fill", MarkHeight - 8f, MarkHeight - 8f);
                slot.Fill.type = Image.Type.Filled;
                slot.Fill.fillMethod = Image.FillMethod.Vertical;
                slot.Fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            }
            slot.Mark.sprite = slot.Fill.sprite = profile.markSprite;
        }

        private void UpdateSlot(Slot slot, bool visible)
        {
            var enemy = slot.Target;
            if (enemy == null || !enemy.isActiveAndEnabled || EnemyDetection.NoticeProfile == null)
            {
                Release(slot);
                return;
            }

            float dt = Time.deltaTime;
            bool found = enemy.HasTarget;
            if (found) slot.Found += dt;
            float limit = EnemyDetection.NoticeProfile.displayDistance * 1.15f;
            bool keep = visible && (found ? slot.Found < FoundSeconds : enemy.IsNoticing)
                && (enemy.transform.position - ActorSvc.Objects.Player.transform.position).sqrMagnitude <= limit * limit;
            slot.Opacity = Mathf.MoveTowards(slot.Opacity, keep ? 1f : 0f, FadeSpeed * dt);
            if (!keep && slot.Opacity <= 0f)
            {
                Release(slot);
                return;
            }

            // 탐지는 0.2초마다 갱신되므로 표시만 부드럽게 따라가게 한다.
            slot.Shown = found ? 1f : Mathf.Lerp(slot.Shown, enemy.Notice.Amount, 1f - Mathf.Exp(-9f * dt));
            if (slot.Sight != null && slot.Sight.gameObject.activeSelf)
                slot.Sight.Follow(enemy, slot.Shown, slot.Opacity);
            UpdateMark(slot);
        }

        private void UpdateMark(Slot slot)
        {
            if (slot.Mark == null || EnemyDetection.NoticeProfile.markSprite == null) return;
            bool show = _camera != null && slot.Shown > 0.02f;
            Vector3 screen = default;
            if (show)
            {
                Vector3 world = slot.Head != null ? slot.Head.position : slot.Target.transform.position + Vector3.up * 2f;
                screen = _camera.WorldToScreenPoint(world + Vector3.up * 0.25f);
                show = screen.z > 0f;
            }
            if (slot.Mark.gameObject.activeSelf != show) slot.Mark.gameObject.SetActive(show);
            if (!show) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screen, null, out var point);
            slot.Mark.rectTransform.anchoredPosition = point;
            slot.Mark.rectTransform.localScale = Vector3.one * (slot.Found > 0f ? 1.25f : 1f);
            var track = Track;
            track.a *= slot.Opacity;
            slot.Mark.color = track;
            var color = Color.Lerp(Calm, Alert, slot.Shown);
            color.a = slot.Opacity;
            slot.Fill.color = color;
            slot.Fill.fillAmount = slot.Shown;
        }

        private void Release(Slot slot)
        {
            if (slot.Target is null) return;
            slot.Target = null;
            slot.Head = null;
            _active--;
            if (slot.Sight != null) slot.Sight.Hide();
            if (slot.Mark != null) slot.Mark.gameObject.SetActive(false);
        }
    }
}
