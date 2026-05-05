using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;
using Work.LCM._01_Scripts.Gimmick.Lever;

namespace Work.LCM._01_Scripts.Gimmick.Electric
{
    public class SwitchWire : Wire, ISwitchable
    {
        [SerializeField] private Wire firstWire;
        [SerializeField] private Wire secondWire;
        [SerializeField] private bool useFirstRoute = true;

        protected override void Awake()
        {
            base.Awake();
            SyncConnectedWires();
        }

        public void Switch()
        {
            useFirstRoute = !useFirstRoute;
            NotifyBattery();
        }

        public override void ApplyPower(HashSet<Wire> visited)
        {
            if (visited.Contains(this) || !CanPassPower())
                return;

            visited.Add(this);
            SetPowered(true, visited.Count - 1);

            foreach (GimmickBase gimmick in GetTargets())
            {
                if (gimmick != null)
                    gimmick.SupplyPower(true);
            }

            Wire selectedRouteWire = useFirstRoute ? firstWire : secondWire;
            if (selectedRouteWire != null)
                selectedRouteWire.ApplyPower(visited);
        }

        private void OnValidate()
        {
            SyncConnectedWires();
        }

        private void SyncConnectedWires()
        {
            connectedWires.Clear();

            if (firstWire != null)
                connectedWires.Add(firstWire);

            if (secondWire != null && secondWire != firstWire)
                connectedWires.Add(secondWire);
        }
    }
}
