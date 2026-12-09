using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>
    /// 들어가면 추락으로 처리하는 상자 구역. 심연·맵 바깥에 배치한다.
    /// KCC 트리거 구성에 기대지 않도록 콜라이더 없이 좌표로 판정한다.
    /// </summary>
    public sealed class FallZone : MonoBehaviour
    {
        private static readonly List<FallZone> Zones = new();

        [SerializeField] private Vector3 _center;
        [SerializeField] private Vector3 _size = new(10f, 4f, 10f);

        private void OnEnable() => Zones.Add(this);
        private void OnDisable() => Zones.Remove(this);

        public static bool Contains(Vector3 worldPosition)
        {
            for (int i = 0; i < Zones.Count; i++)
                if (Zones[i].ContainsPoint(worldPosition)) return true;
            return false;
        }

        private bool ContainsPoint(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition) - _center;
            return Mathf.Abs(local.x) <= _size.x * 0.5f
                && Mathf.Abs(local.y) <= _size.y * 0.5f
                && Mathf.Abs(local.z) <= _size.z * 0.5f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.2f);
            Gizmos.DrawCube(_center, _size);
            Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(_center, _size);
        }
    }
}
