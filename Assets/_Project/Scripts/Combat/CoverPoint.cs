using System.Collections.Generic;
using UnityEngine;

namespace BlackoutProtocol.Combat
{
    public enum CoverHeight : byte { Low, High }

    [DisallowMultipleComponent]
    public sealed class CoverPoint : MonoBehaviour
    {
        private static readonly List<CoverPoint> Points = new List<CoverPoint>(32);
        [SerializeField] private CoverHeight height;
        [SerializeField] private Vector3 sidePeek;
        private Component occupant;
        public CoverHeight Height => height;
        public Vector3 SidePeek => transform.TransformDirection(sidePeek);
        public Vector3 Position => transform.position;
        public Vector3 PeekOrigin => Position + SidePeek + Vector3.up * 1.6f;
        public static int Count => Points.Count;
        public static CoverPoint At(int index) => Points[index];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPoints() => Points.Clear();

        private void OnEnable() => Points.Add(this);
        private void OnDisable() { Points.Remove(this); occupant = null; }

        public bool IsAvailable(Component user) => isActiveAndEnabled && (occupant == null || occupant == user);
        public bool TryReserve(Component user)
        {
            if (user == null || !IsAvailable(user)) return false;
            occupant = user;
            return true;
        }

        public void Release(Component user)
        {
            if (occupant == user) occupant = null;
        }
    }
}
