using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;

namespace Work.LCM._01_Scripts.Gimmick.Magnet
{
    public class Magnet : GimmickBase
    {
        private static readonly List<Magnet> activeMagnets = new();
        public static IReadOnlyList<Magnet> ActiveMagnets => activeMagnets;

        [SerializeField, Min(0.1f)] private float detectRadius = 3f;
        [SerializeField, Min(0.01f)] private float pullDuration = 0.12f;

        public float DetectRadius => detectRadius;
        public float PullDuration => pullDuration;
        public bool CanAttract => isActiveAndEnabled && powerSupplied;

        private void OnEnable()
        {
            if (!activeMagnets.Contains(this))
                activeMagnets.Add(this);
        }

        private void OnDisable()
        {
            activeMagnets.Remove(this);
        }
    }
}
