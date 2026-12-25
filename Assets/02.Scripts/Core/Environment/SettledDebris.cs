using System;
using System.Collections.Generic;

namespace UPlayGround.Core.ReactiveEnvironment
{
    /// <summary>착지한 파괴물 단위의 선입선출 목록. 청크가 없는 씬에서만 격자를 사용한다.</summary>
    public sealed class SettledDebris<T> where T : class
    {
        private readonly List<(T owner, int scene, (int x, int z)? cell)> _entries = new();
        private readonly Action<T> _release;
        private (int x, int z)? _playerCell;
        private int _gridCount;

        public SettledDebris(Action<T> release) => _release = release ?? throw new ArgumentNullException(nameof(release));
        public int Count => _entries.Count;
        public bool NeedsPlayerCell => _gridCount != 0;

        public void Add(T owner, int scene, (int x, int z)? cell, int sectionLimit, int totalLimit)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (sectionLimit < 1 || totalLimit < 1) throw new ArgumentOutOfRangeException();

            for (int i = 0; i < _entries.Count; i++)
                if (ReferenceEquals(_entries[i].owner, owner)) return;

            int sectionCount = 0;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                if (entry.scene == scene && entry.cell == cell && ++sectionCount >= sectionLimit)
                    RemoveAt(i, true);
            }
            while (_entries.Count >= totalLimit) RemoveAt(0, true);
            _entries.Add((owner, scene, cell));
            if (cell.HasValue)
            {
                _gridCount++;
                _playerCell = null;
            }
        }

        /// <summary>소유자가 직접 해제할 때 목록에서만 지운다.</summary>
        public void Forget(T owner)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (ReferenceEquals(_entries[i].owner, owner))
                {
                    RemoveAt(i, false);
                    return;
                }
        }

        public void Unload(int scene)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].scene == scene) RemoveAt(i, true);
        }

        public void MoveTo((int x, int z) player)
        {
            if (!NeedsPlayerCell || _playerCell == player) return;
            _playerCell = player;
            // 경계 바로 옆에서 사라지지 않도록 대각선을 포함한 인접 칸까지 유지한다.
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].cell is { } cell &&
                    (Math.Abs(cell.x - player.x) > 1 || Math.Abs(cell.z - player.z) > 1))
                    RemoveAt(i, true);
        }

        public void Clear()
        {
            while (_entries.Count > 0) RemoveAt(_entries.Count - 1, true);
            _playerCell = null;
        }

        private void RemoveAt(int index, bool release)
        {
            var entry = _entries[index];
            _entries.RemoveAt(index);
            if (entry.cell.HasValue) _gridCount--;
            if (release) _release(entry.owner);
        }
    }
}
