using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>발판과 별 장치의 상태만 그리며 통과 판정에는 관여하지 않는다.</summary>
    internal sealed class DungeonAscentView
    {
        private const int CircleSegments = 40;
        private readonly DungeonMechanismFeedbackSO _feedback;
        private readonly Transform[] _pads;
        private readonly Transform _star;
        private readonly DungeonClueLine _trace;
        private readonly DungeonClueLine[] _marks;
        private readonly DungeonClueLine[] _outlines;
        private readonly Light _glow;
        private readonly float _restIntensity;
        private readonly Vector3 _restPosition;
        private readonly Quaternion _restRotation;

        public DungeonAscentView(Transform owner, Transform[] pads, Transform star,
            DungeonMechanismFeedbackSO feedback, bool outlinePads)
        {
            _feedback = feedback;
            _pads = pads;
            _star = star;
            _trace = new DungeonClueLine(owner, "ClueTrace", feedback);
            _marks = new DungeonClueLine[pads.Length];
            for (int i = 0; i < pads.Length; i++)
                _marks[i] = new DungeonClueLine(owner, "ClueMark", feedback);
            if (outlinePads)
            {
                _outlines = new DungeonClueLine[pads.Length];
                for (int i = 0; i < pads.Length; i++)
                    _outlines[i] = new DungeonClueLine(owner, "PadOutline", feedback);
            }
            if (star == null) return;
            _restPosition = star.localPosition;
            _restRotation = star.localRotation;
            if (star.TryGetComponent(out _glow))
                _restIntensity = _glow.intensity;
        }

        private Vector3 PadPoint(int index) => _pads[index].position + Vector3.up * .14f;

        public void Crossing(int passed, int[] choices, float travel)
        {
            for (int i = 0; i < passed; i++)
            {
                int index = i * 2 + choices[i];
                Vector3 start = PadPoint(index);
                if (i + 1 == choices.Length)
                {
                    _marks[i].Polygon(start, _pads[index].right, _pads[index].forward, .56f, 4,
                        _feedback.brassClue);
                    break;
                }
                Vector3 end = PadPoint((i + 1) * 2 + choices[i + 1]);
                _marks[i].Segment(start, Vector3.Lerp(start, end, i == passed - 1 ? travel : 1f),
                    _feedback.brassClue * (i == passed - 1 ? 1f : .42f));
            }
        }

        public void Echo(int activePad, int matched, int[] order)
        {
            for (int i = 0; i < _pads.Length; i++)
            {
                bool lit = i == activePad;
                for (int j = 0; j < matched; j++)
                    lit |= order[j] == i;
                var pad = _pads[i];
                _marks[i].Polygon(PadPoint(i), pad.right, pad.forward, .68f, 3 + i,
                    _feedback.brassClue * (lit ? 1f : .4f));
                var outline = _outlines[i];
                outline.Begin(5, _feedback.brassClue * (lit ? .7f : .26f));
                outline.Point(0, pad.TransformPoint(-1f, .13f, -1f));
                outline.Point(1, pad.TransformPoint(-1f, .13f, 1f));
                outline.Point(2, pad.TransformPoint(1f, .13f, 1f));
                outline.Point(3, pad.TransformPoint(1f, .13f, -1f));
                outline.Point(4, pad.TransformPoint(-1f, .13f, -1f));
            }
        }

        public void Relic(bool sight, bool onPad, float charge)
        {
            float time = Time.time;
            float breath = Mathf.Sin(time * (2f * Mathf.PI / _feedback.relicIdleSeconds));
            // 조준 대상의 중심은 고정하고 면 안에서만 고리를 움직인다.
            if (sight)
                _star.localRotation = _restRotation * Quaternion.AngleAxis(
                    breath * _feedback.sightRockAngle * (1f - charge), Vector3.forward);
            else
            {
                _star.localPosition = _restPosition + Vector3.up * (breath * _feedback.relicHoverHeight);
                _star.localRotation = _restRotation * Quaternion.AngleAxis(
                    time * _feedback.relicTurnSpeed % 360f, Vector3.up);
            }
            if (_glow != null)
                _glow.intensity = _restIntensity * ((onPad ? 1.4f : .75f) + .18f * breath + charge);

            _marks[0].Polygon(PadPoint(0), Vector3.right, Vector3.forward, sight ? .85f : 1.2f,
                CircleSegments, _feedback.starClue * (onPad ? 1f : .4f));
            if (sight && charge > 0f)
                _trace.Polygon(_star.position + _star.forward * .16f, _star.right, _star.up, .79f,
                    CircleSegments, _feedback.starClue, charge);
            else
                _trace.Hide();
        }

        public void Release(bool sight, Vector3 exit, float progress)
        {
            Vector3 from = sight ? _star.position : PadPoint(0);
            Vector3 to = sight ? exit : _star.position;
            _trace.Segment(Vector3.Lerp(from, to, Mathf.Max(0f, progress - .27f)),
                Vector3.Lerp(from, to, progress), _feedback.starClue * (1.2f - .6f * progress));
            if (_glow != null)
                _glow.intensity = _restIntensity * (1f + 3f * Mathf.Sin(progress * Mathf.PI));
        }

        public void Clear()
        {
            _trace.Hide();
            foreach (var mark in _marks) mark.Hide();
            if (_outlines != null)
                foreach (var outline in _outlines) outline.Hide();
            if (_star == null) return;
            _star.localPosition = _restPosition;
            _star.localRotation = _restRotation;
            if (_glow != null) _glow.intensity = _restIntensity;
        }
    }
}
