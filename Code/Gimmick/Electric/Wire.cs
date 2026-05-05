using System.Collections.Generic;
using DG.Tweening;
using Game.Gimmick;
using UnityEngine;

namespace Work.LCM._01_Scripts.Gimmick.Electric
{
    public class Wire : GimmickBase
    {
        [Header("Power Visual")]
        [SerializeField] private Color poweredColor = Color.red;
        [SerializeField] private Color unpoweredColor = Color.black;
        [SerializeField, Min(0f)] private float colorChangeTime = 0.5f;
        [SerializeField, Min(0f)] private float powerOnStepDelay = 0.06f;

        [SerializeField] private Battery ownerBattery;
        [SerializeField] protected List<Wire> connectedWires = new();
        [SerializeField] private List<GimmickBase> targets = new();

        public bool IsPowered { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            ApplyPowerColor(false, 0f, true);
        }

        protected virtual bool CanPassPower()
        {
            return isActiveAndEnabled;
        }

        private void OnEnable()
        {
            NotifyBattery();
        }

        private void OnDisable()
        {
            ForceSetPowered(false, 0f, true);
            NotifyBattery();
        }

        protected override void OnDestroy()
        {
            if (spriteRenderer != null)
                spriteRenderer.DOKill();

            base.OnDestroy();
        }

        public void SetPowered(bool value, int sequenceIndex = 0)
        {
            if (IsPowered == value)
                return;

            float delay = value ? Mathf.Max(0, sequenceIndex) * powerOnStepDelay : 0f;
            ForceSetPowered(value, delay, false);
        }

        public virtual void ApplyPower(HashSet<Wire> visited)
        {
            if (visited.Contains(this))
                return;

            if (!CanPassPower())
                return;

            visited.Add(this);
            SetPowered(true, visited.Count - 1);

            foreach (GimmickBase gimmick in targets)
            {
                if (gimmick != null)
                    gimmick.SupplyPower(true);
            }

            foreach (Wire connectedWire in connectedWires)
            {
                if (connectedWire != null)
                    connectedWire.ApplyPower(visited);
            }
        }

        public IEnumerable<Wire> GetNextWires()
        {
            foreach (Wire connectedWire in connectedWires)
            {
                if (connectedWire != null)
                    yield return connectedWire;
            }
        }

        public IEnumerable<GimmickBase> GetTargets()
        {
            foreach (GimmickBase target in targets)
            {
                if (target != null)
                    yield return target;
            }
        }

        protected void NotifyBattery()
        {
            if (ownerBattery != null)
                ownerBattery.MarkDirty();
        }

        private void ForceSetPowered(bool value, float delay, bool immediate)
        {
            IsPowered = value;
            ApplyPowerColor(value, delay, immediate);
        }

        private void ApplyPowerColor(bool powered, float delay, bool immediate)
        {
            if (spriteRenderer == null)
                return;

            Color color = powered ? poweredColor : unpoweredColor;

            spriteRenderer.DOKill();

            if (immediate || colorChangeTime <= 0f || !spriteRenderer.gameObject.activeInHierarchy)
            {
                spriteRenderer.color = color;
                return;
            }

            spriteRenderer
                .DOColor(color, colorChangeTime)
                .SetEase(Ease.Linear)
                .SetDelay(Mathf.Max(0f, delay));
        }
    }
}
