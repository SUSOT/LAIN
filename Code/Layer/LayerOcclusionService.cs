using System.Collections.Generic;
using UnityEngine;

namespace Work.LCM._01_Scripts.Layer
{
    public class LayerOcclusionService : ILayerService
    {
        private struct LayerObjectInfo
        {
            public LayerObject LayerObject;
            public Bounds CoveredCheckBounds;
            public int SortingOrder;
        }

        private readonly List<LayerObjectInfo> _layerObjectInfos = new List<LayerObjectInfo>(128);

        public int Order => 200;

        public void UpdateOcclusion(IReadOnlyList<LayerObject> activeObjects)
        {
            BuildLayerObjectInfos(activeObjects);
            SortByFrontToBack();
            ClearCoveredObjectLists();
            UpdateCoveredStates();
        }

        private void BuildLayerObjectInfos(IReadOnlyList<LayerObject> activeObjects)
        {
            _layerObjectInfos.Clear();

            if (activeObjects == null)
                return;

            for (int i = 0; i < activeObjects.Count; i++)
            {
                LayerObject layerObject = activeObjects[i];
                if (layerObject == null)
                    continue;

                if (!layerObject.gameObject.activeInHierarchy)
                    continue;

                _layerObjectInfos.Add(new LayerObjectInfo
                {
                    LayerObject = layerObject,
                    CoveredCheckBounds = layerObject.GetCoveredCheckBounds(),
                    SortingOrder = layerObject.SortingOrder
                });
            }
        }

        private void SortByFrontToBack()
        {
            _layerObjectInfos.Sort((a, b) => b.SortingOrder.CompareTo(a.SortingOrder));
        }

        private void ClearCoveredObjectLists()
        {
            for (int i = 0; i < _layerObjectInfos.Count; i++)
                _layerObjectInfos[i].LayerObject.ClearCoveredObjects();
        }

        private void UpdateCoveredStates()
        {
            for (int targetIndex = 0; targetIndex < _layerObjectInfos.Count; targetIndex++)
            {
                LayerObjectInfo targetInfo = _layerObjectInfos[targetIndex];
                bool isCovered = false;
                LayerObject coveringObject = null;

                for (int frontIndex = 0; frontIndex < targetIndex; frontIndex++)
                {
                    LayerObjectInfo frontInfo = _layerObjectInfos[frontIndex];

                    if (frontInfo.SortingOrder <= targetInfo.SortingOrder)
                        continue;

                    if (!IsOverlapped(frontInfo.CoveredCheckBounds, targetInfo.CoveredCheckBounds))
                        continue;

                    isCovered = true;
                    coveringObject = frontInfo.LayerObject;
                    break;
                }

                if (isCovered && coveringObject != null)
                    coveringObject.AddCoveredObject(targetInfo.LayerObject);

                targetInfo.LayerObject.UpdateCoveredStatus(isCovered, coveringObject, true);
            }
        }

        private static bool IsOverlapped(Bounds frontBounds, Bounds backBounds)
        {
            return frontBounds.Intersects(backBounds);
        }
    }
}
