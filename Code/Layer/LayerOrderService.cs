using System.Collections.Generic;
using UnityEngine;

namespace Work.LCM._01_Scripts.Layer
{
    public class LayerOrderService : ILayerService
    {
        public int Order => 0;

        public void BuildFinalOrder(IReadOnlyList<Layer> layers, Layer[] result)
        {
            if (layers == null || result == null)
                return;

            int layerCount = layers.Count;
            ClearResult(result, layerCount);
            PlaceLockedLayers(layers, result, layerCount);
            FillUnlockedLayers(layers, result, layerCount);
        }

        public void ReorderUnlockedLayers(List<Layer> layers, Layer[] currentOrder, int fromSlot, int toSlot)
        {
            if (layers == null || currentOrder == null || currentOrder.Length == 0)
                return;

            Layer movedLayer = currentOrder[fromSlot];
            if (movedLayer == null)
                return;

            List<Layer> unlockedLayers = CollectUnlockedLayers(currentOrder);
            unlockedLayers.Remove(movedLayer);

            int insertIndex = CalculateUnlockedInsertIndex(currentOrder, toSlot);
            insertIndex = Mathf.Clamp(insertIndex, 0, unlockedLayers.Count);
            unlockedLayers.Insert(insertIndex, movedLayer);

            List<Layer> lockedLayers = CollectLockedLayers(layers);

            layers.Clear();
            layers.AddRange(lockedLayers);
            layers.AddRange(unlockedLayers);
        }

        private static void ClearResult(Layer[] result, int count)
        {
            for (int i = 0; i < count; i++)
                result[i] = null;
        }

        private static void PlaceLockedLayers(IReadOnlyList<Layer> layers, Layer[] result, int layerCount)
        {
            for (int i = 0; i < layerCount; i++)
            {
                Layer layer = layers[i];
                if (layer == null || !layer.IsOrderLocked)
                    continue;

                int preferredSlotIndex = Mathf.Clamp(layer.PinnedSlotIndex, 0, layerCount - 1);
                int insertSlotIndex = FindAvailableSlot(result, preferredSlotIndex, layerCount);
                if (insertSlotIndex >= 0)
                    result[insertSlotIndex] = layer;
            }
        }

        private static void FillUnlockedLayers(IReadOnlyList<Layer> layers, Layer[] result, int layerCount)
        {
            int sourceIndex = 0;

            for (int slotIndex = 0; slotIndex < layerCount; slotIndex++)
            {
                if (result[slotIndex] != null)
                    continue;

                while (sourceIndex < layerCount)
                {
                    Layer layer = layers[sourceIndex++];
                    if (layer == null || layer.IsOrderLocked)
                        continue;

                    result[slotIndex] = layer;
                    break;
                }
            }
        }

        private static int FindAvailableSlot(Layer[] result, int preferredSlotIndex, int layerCount)
        {
            for (int i = preferredSlotIndex; i < layerCount; i++)
            {
                if (result[i] == null)
                    return i;
            }

            for (int i = 0; i < preferredSlotIndex; i++)
            {
                if (result[i] == null)
                    return i;
            }

            return -1;
        }

        private static List<Layer> CollectUnlockedLayers(IReadOnlyList<Layer> currentOrder)
        {
            var unlockedLayers = new List<Layer>(currentOrder.Count);

            for (int i = 0; i < currentOrder.Count; i++)
            {
                Layer layer = currentOrder[i];
                if (layer == null || layer.IsOrderLocked)
                    continue;

                unlockedLayers.Add(layer);
            }

            return unlockedLayers;
        }

        private static List<Layer> CollectLockedLayers(IReadOnlyList<Layer> layers)
        {
            var lockedLayers = new List<Layer>(layers.Count);

            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                if (layer == null || !layer.IsOrderLocked)
                    continue;

                lockedLayers.Add(layer);
            }

            return lockedLayers;
        }

        private static int CalculateUnlockedInsertIndex(IReadOnlyList<Layer> currentOrder, int toSlot)
        {
            int insertIndex = 0;

            for (int i = 0; i < toSlot && i < currentOrder.Count; i++)
            {
                Layer layer = currentOrder[i];
                if (layer == null || layer.IsOrderLocked)
                    continue;

                insertIndex++;
            }

            return insertIndex;
        }
    }
}
