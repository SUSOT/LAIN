using System.Collections.Generic;
using UnityEngine;

namespace Work.LCM._01_Scripts.Layer
{
    public class Layer : MonoBehaviour
    {
        [SerializeField] private bool isActiveLocked;
        [SerializeField] private bool isOrderLocked;
        [SerializeField] private bool isActiveFirst;
        [SerializeField] private int pinnedSlotIndex = -1;

        public bool IsActiveLocked => isActiveLocked;
        public bool IsOrderLocked => isOrderLocked;
        public bool IsActiveFirst => isActiveFirst;
        public int PinnedSlotIndex => pinnedSlotIndex;

        public bool IsActive => _isActive;

        private bool _isActive;
        private bool _defaultIsOrderLocked;
        private bool _defaultIsActiveLocked;
        private bool _defaultIsActiveFirst;
        private int _defaultPinnedSlotIndex;

        private void Awake()
        {
            SetActiveLayer(isActiveFirst);
            _defaultIsOrderLocked = isOrderLocked;
            _defaultIsActiveLocked = isActiveLocked;
            _defaultIsActiveFirst = isActiveFirst;
            _defaultPinnedSlotIndex = pinnedSlotIndex;
        }

        public void SetActiveLayer(bool active)
        {
            _isActive = active;
        }

        public LayerObject[] ApplyLayer(int layerNumber, int baseSortingOrder, List<LayerObject> activeObjects)
        {
            LayerObject[] objects = GetLayerObjects();
            SetLayerNumbers(layerNumber, objects);
            ApplyFromManager(baseSortingOrder, objects);
            CollectActiveObjects(objects, activeObjects);
            return objects;
        }

        public void ApplyFromManager(int baseSortingOrder, LayerObject[] objects)
        {
            if (objects == null || objects.Length == 0)
                return;

            foreach (LayerObject layerObject in objects)
            {
                if (layerObject == null)
                    continue;

                ApplyObjectState(baseSortingOrder, layerObject);
            }
        }

        public void SetLayerNumbers(int layerNumber, LayerObject[] objects)
        {
            if (objects == null || objects.Length == 0)
                return;

            foreach (LayerObject layerObject in objects)
            {
                if (layerObject == null)
                    continue;

                layerObject.LayerNumber = layerNumber;
            }
        }

        public LayerObject[] GetLayerObjects()
        {
            return transform.GetComponentsInChildren<LayerObject>(true);
        }

        public void ResetLayer()
        {
            isActiveLocked = _defaultIsActiveLocked;
            isOrderLocked = _defaultIsOrderLocked;
            isActiveFirst = _defaultIsActiveFirst;
            pinnedSlotIndex = _defaultPinnedSlotIndex;
            SetActiveLayer(_defaultIsActiveFirst);
        }

        private void ApplyObjectState(int baseSortingOrder, LayerObject layerObject)
        {
            bool desiredActiveState = layerObject.GetDesiredActiveState(_isActive);
            if (layerObject.gameObject.activeSelf != desiredActiveState)
                layerObject.gameObject.SetActive(desiredActiveState);

            layerObject.ApplySorting(baseSortingOrder);
        }

        private void CollectActiveObjects(LayerObject[] objects, List<LayerObject> activeObjects)
        {
            if (!_isActive || activeObjects == null || objects == null)
                return;

            foreach (LayerObject layerObject in objects)
            {
                if (layerObject == null)
                    continue;

                if (!layerObject.gameObject.activeInHierarchy)
                    continue;

                activeObjects.Add(layerObject);
            }
        }
    }
}
