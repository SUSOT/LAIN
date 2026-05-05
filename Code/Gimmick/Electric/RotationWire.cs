using System;
using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;

namespace Work.LCM._01_Scripts.Gimmick.Electric
{
    public class RotationWire : Wire
    {
        [Serializable]
        private class RouteGroup
        {
            [SerializeField] private List<Wire> wires = new();

            public List<Wire> Wires => wires;
        }

        [SerializeField] private List<RouteGroup> routeGroups = new();
        [SerializeField] private int currentRouteIndex;

        public override void ApplyPower(HashSet<Wire> visited)
        {
            if (visited.Contains(this))
                return;

            if (!CanPassPower())
                return;

            visited.Add(this);
            SetPowered(true, visited.Count - 1);

            foreach (GimmickBase gimmick in GetTargets())
            {
                if (gimmick != null)
                    gimmick.SupplyPower(true);
            }

            foreach (Wire nextWire in GetCurrentRouteWires())
            {
                if (nextWire != null)
                    nextWire.ApplyPower(visited);
            }
        }

        public void RotateWire()
        {
            if (routeGroups.Count == 0)
                return;

            currentRouteIndex++;
            if (currentRouteIndex >= routeGroups.Count)
                currentRouteIndex = 0;

            transform.Rotate(0f, 0f, -90f);
            NotifyBattery();
        }

        public void SetRouteIndex(int index)
        {
            if (routeGroups.Count == 0)
                return;

            if (index < 0)
                index = 0;

            if (index >= routeGroups.Count)
                index = routeGroups.Count - 1;

            if (currentRouteIndex == index)
                return;

            currentRouteIndex = index;
            NotifyBattery();
        }

        private IEnumerable<Wire> GetCurrentRouteWires()
        {
            if (routeGroups == null || routeGroups.Count == 0)
                yield break;

            if (currentRouteIndex < 0 || currentRouteIndex >= routeGroups.Count)
                yield break;

            RouteGroup group = routeGroups[currentRouteIndex];
            if (group == null || group.Wires == null)
                yield break;

            foreach (Wire wire in group.Wires)
            {
                if (wire != null)
                    yield return wire;
            }
        }

        private void OnValidate()
        {
            SyncConnectedWires();
            ClampRouteIndex();
        }

        private void SyncConnectedWires()
        {
            connectedWires.Clear();

            HashSet<Wire> addedWires = new();

            foreach (RouteGroup group in routeGroups)
            {
                if (group == null || group.Wires == null)
                    continue;

                foreach (Wire wire in group.Wires)
                {
                    if (wire == null)
                        continue;

                    if (addedWires.Add(wire))
                        connectedWires.Add(wire);
                }
            }
        }

        private void ClampRouteIndex()
        {
            if (routeGroups == null || routeGroups.Count == 0)
            {
                currentRouteIndex = 0;
                return;
            }

            if (currentRouteIndex < 0)
                currentRouteIndex = 0;

            if (currentRouteIndex >= routeGroups.Count)
                currentRouteIndex = routeGroups.Count - 1;
        }
    }
}
