using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;
using Work.LCM._01_Scripts.Core;
using Work.LCM._01_Scripts.Events;

namespace Work.LCM._01_Scripts.Gimmick.Electric
{
    public class Battery : GimmickBase
    {
        [SerializeField] private GameEventChannelSO layerEvent;
        [SerializeField] private List<Wire> startWires = new();

        private bool _canOutputPower = true;

        private void OnEnable()
        {
            if (layerEvent != null)
                layerEvent.AddListener<LayerApplyCompleteEvent>(OnLayerApplyComplete);
        }

        private void OnDisable()
        {
            if (layerEvent != null)
                layerEvent.RemoveListener<LayerApplyCompleteEvent>(OnLayerApplyComplete);

            ClearPowerFlow();
        }

        private void OnLayerApplyComplete(LayerApplyCompleteEvent _) => RefreshPowerFlow();
        

        public override void SupplyPower(bool value)
        {
            base.SupplyPower(value);
            _canOutputPower = value;
            RefreshPowerFlow();
        }

        public void MarkDirty() => RefreshPowerFlow();
        

        private void RefreshPowerFlow()
        {
            if (!isActiveAndEnabled)
                return;

            UpdatePowerFlow();
        }

        private bool CanOutputPower() => isActiveAndEnabled && _canOutputPower && powerSupplied;

        private void UpdatePowerFlow()
        {
            HashSet<Wire> allWires = new();
            HashSet<GimmickBase> allTargets = new();
            CollectPowerTargets(allWires, allTargets);
            ResetPowerTargets(allWires, allTargets);

            if (!CanOutputPower())
                return;

            HashSet<Wire> visited = new();

            foreach (Wire startWire in startWires)
            {
                if (startWire != null)
                    startWire.ApplyPower(visited);
            }
        }

        private void ClearPowerFlow()
        {
            HashSet<Wire> allWires = new();
            HashSet<GimmickBase> allTargets = new();
            CollectPowerTargets(allWires, allTargets);
            ResetPowerTargets(allWires, allTargets);
        }

        private void CollectPowerTargets(HashSet<Wire> wires, HashSet<GimmickBase> targets)
        {
            foreach (Wire startWire in startWires)
            {
                CollectPowerTargets(startWire, wires, targets);
            }
        }

        private static void ResetPowerTargets(HashSet<Wire> wires, HashSet<GimmickBase> targets)
        {
            foreach (Wire wire in wires)
            {
                if (wire != null)
                    wire.SetPowered(false);
            }

            foreach (GimmickBase target in targets)
            {
                if (target != null)
                    target.SupplyPower(false);
            }
        }

        private void CollectPowerTargets(Wire wire, HashSet<Wire> wires, HashSet<GimmickBase> targets)
        {
            if (wire == null)
                return;

            if (!wires.Add(wire))
                return;

            foreach (Wire nextWire in wire.GetNextWires())
            {
                CollectPowerTargets(nextWire, wires, targets);
            }

            foreach (GimmickBase target in wire.GetTargets())
            {
                if (target != null)
                    targets.Add(target);
            }
        }
    }
}
