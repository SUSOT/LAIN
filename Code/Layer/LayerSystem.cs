using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Work.LCM._01_Scripts.Core;
using Work.LCM._01_Scripts.Events;

namespace Work.LCM._01_Scripts.Layer
{
    public class LayerSystem : MonoBehaviour
    {
        [SerializeField] private int sortingOrderStep = 1;
        [SerializeField] private GameEventChannelSO layerEvent;
        [SerializeField] private GameEventChannelSO stageEvent;

        private readonly LayerOrderService _orderService = new LayerOrderService();
        private readonly LayerOcclusionService _occlusionService = new LayerOcclusionService();
        private readonly List<LayerObject> _activeObjects = new List<LayerObject>(256);

        private List<Layer> _layers = new List<Layer>();
        private List<Layer> _defaultLayerOrder = new List<Layer>();
        private Layer[] _cachedOrder = Array.Empty<Layer>();

        private bool HasLayerEvent => layerEvent != null;
        private bool HasStageEvent => stageEvent != null;

        private void Awake()
        {
            ValidateEventChannels();
            RefreshLayers();
        }

        private void OnEnable()
        {
            RegisterListeners();
            RefreshLayers();
            Apply();
        }

        private void Start()
        {
            Apply();
        }

        private void OnDisable()
        {
            UnregisterListeners();
        }

        private void RegisterListeners()
        {
            if (HasLayerEvent)
            {
                layerEvent.AddListener<ChangeObjectLayerEvent>(ChangeLayerOfObject);
                layerEvent.AddListener<MoveLayerEvent>(MoveLayer);
                layerEvent.AddListener<ActiveLayerEvent>(SetLayerActive);
                layerEvent.AddListener<RequestLayerSyncEvent>(HandleRequestLayerSync);
            }

            if (HasStageEvent)
                stageEvent.AddListener<StageResetEvent>(ResetLayers);
        }

        private void UnregisterListeners()
        {
            if (HasLayerEvent)
            {
                layerEvent.RemoveListener<ChangeObjectLayerEvent>(ChangeLayerOfObject);
                layerEvent.RemoveListener<MoveLayerEvent>(MoveLayer);
                layerEvent.RemoveListener<ActiveLayerEvent>(SetLayerActive);
                layerEvent.RemoveListener<RequestLayerSyncEvent>(HandleRequestLayerSync);
            }

            if (HasStageEvent)
                stageEvent.RemoveListener<StageResetEvent>(ResetLayers);
        }

        private void ValidateEventChannels()
        {
            if (!HasLayerEvent)
                Debug.LogError("LayerSystem: layerEvent가 비어 있습니다.", this);

            if (!HasStageEvent)
                Debug.LogError("LayerSystem: stageEvent가 비어 있습니다.", this);
        }

        private void HandleRequestLayerSync(RequestLayerSyncEvent evt)
        {
            if (evt is { ForceRefresh: true })
                RefreshLayers();

            Apply();
        }

        private void RefreshLayers()
        {
            _layers = transform
                .Cast<Transform>()
                .Select(child => child.GetComponent<Layer>())
                .Where(layer => layer != null)
                .OrderBy(layer => layer.transform.GetSiblingIndex())
                .ToList();

            CacheDefaultLayerOrderIfNeeded();
            _cachedOrder = Array.Empty<Layer>();
        }

        private void CacheDefaultLayerOrderIfNeeded()
        {
            if (_defaultLayerOrder.Count > 0)
                return;

            _defaultLayerOrder = _layers.Where(layer => layer != null).ToList();
        }

        private void Apply()
        {
            if (_layers == null || _layers.Count == 0)
                return;

            Layer[] order = GetCurrentOrder();
            if (order.Length == 0)
                return;

            int totalLayers = order.Length;
            int orderStep = Mathf.Max(1, sortingOrderStep);

            LayerObject.MaxLayerNumber = totalLayers;
            _activeObjects.Clear();

            RaiseLayerCountEvent(totalLayers);

            for (int slot = 0; slot < totalLayers; slot++)
                ApplyLayerAtSlot(order, slot, totalLayers, orderStep);

            _occlusionService.UpdateOcclusion(_activeObjects);
            RaiseLayerApplyCompleteEvent();
        }

        private void ApplyLayerAtSlot(Layer[] order, int slot, int totalLayers, int orderStep)
        {
            Layer layer = order[slot];
            if (layer == null)
                return;

            int layerNumber = slot + 1;
            int baseSortingOrder = (totalLayers - layerNumber) * orderStep;
            LayerObject[] objects = layer.ApplyLayer(layerNumber, baseSortingOrder, _activeObjects);

            SetLayerSiblingIndex(layer, slot);
            RaiseLayerInfoEvent(slot, layer, objects);
        }

        private void SetLayerSiblingIndex(Layer layer, int slot)
        {
            Transform layerTransform = layer.transform;
            if (layerTransform.GetSiblingIndex() == slot)
                return;

            Transform parent = layerTransform.parent;
            if (parent != null && !parent.gameObject.activeInHierarchy)
                return;

            layerTransform.SetSiblingIndex(slot);
        }

        private void RaiseLayerCountEvent(int totalLayers)
        {
            if (!HasLayerEvent)
                return;

            layerEvent.RaiseEvent(LayerEvent.LayerCountEvent.Initialize(totalLayers));
        }

        private void RaiseLayerInfoEvent(int slot, Layer layer, LayerObject[] objects)
        {
            if (!HasLayerEvent)
                return;

            layerEvent.RaiseEvent(
                LayerEvent.ReturnLayerAndObjectEvent.Initialize(
                    slot,
                    layer.IsActive,
                    layer.IsActiveLocked,
                    layer.IsOrderLocked,
                    objects));
        }

        private void RaiseLayerApplyCompleteEvent()
        {
            if (!HasLayerEvent)
                return;

            layerEvent.RaiseEvent(LayerEvent.LayerApplyCompleteEvent);
        }

        private bool TryGetLayerBySlotIndex(int slotIndex, out Layer layer)
        {
            layer = null;

            Layer[] order = GetCurrentOrder();
            if (order.Length == 0)
            {
                Debug.LogError("LayerSystem: 현재 순서가 비어있습니다.");
                return false;
            }

            if (slotIndex < 0 || slotIndex >= order.Length)
            {
                Debug.LogError($"LayerSystem: slotIndex 범위가 잘못되었습니다. ({slotIndex})");
                return false;
            }

            layer = order[slotIndex];
            if (layer == null)
            {
                Debug.LogError($"LayerSystem: layer가 null입니다. ({slotIndex})");
                return false;
            }

            return true;
        }

        private void SetLayerActive(ActiveLayerEvent evt)
        {
            if (!TryGetLayerBySlotIndex(evt.LayerIndex, out Layer layer))
                return;

            if (layer.IsActiveLocked)
            {
                Debug.LogWarning($"온오프 잠금 레이어는 활성 상태를 변경할 수 없습니다. ({layer.name})", this);
                return;
            }

            layer.SetActiveLayer(evt.IsActive);
            Apply();
        }

        private void MoveLayer(MoveLayerEvent evt)
        {
            Layer[] order = GetCurrentOrder();
            int count = order.Length;
            if (count == 0)
                return;

            if (evt.LayerIndex < 0 || evt.LayerIndex >= count)
            {
                Debug.LogError($"MoveLayer 실패: LayerIndex 범위가 잘못되었습니다. ({evt.LayerIndex})");
                return;
            }

            Layer movedLayer = order[evt.LayerIndex];
            if (movedLayer == null)
            {
                Debug.LogError($"MoveLayer 실패: 현재 순서에서 레이어가 null입니다. ({evt.LayerIndex})");
                return;
            }

            if (movedLayer.IsOrderLocked)
            {
                Debug.LogWarning($"순서 잠금 레이어는 순서를 변경할 수 없습니다. ({movedLayer.name})");
                return;
            }

            evt.TargetLayerIndex = Mathf.Clamp(evt.TargetLayerIndex, 0, count - 1);

            _orderService.ReorderUnlockedLayers(_layers, order, evt.LayerIndex, evt.TargetLayerIndex);
            _cachedOrder = Array.Empty<Layer>();
            Apply();
        }

        private void ChangeLayerOfObject(ChangeObjectLayerEvent evt)
        {
            if (evt.LayerObject == null)
            {
                Debug.LogError("ChangeLayerOfObject 실패: LayerObject가 null입니다.");
                return;
            }

            if (!TryGetLayerBySlotIndex(evt.TargetLayerIndex, out Layer targetLayer))
                return;

            evt.LayerObject.transform.SetParent(targetLayer.transform, evt.WorldPositionStays);
            Apply();
        }

        private Layer[] GetCurrentOrder()
        {
            if (_cachedOrder != null && _cachedOrder.Length == _layers.Count)
                return _cachedOrder;

            Layer[] result = new Layer[_layers.Count];
            _orderService.BuildFinalOrder(_layers, result);
            _cachedOrder = result;
            return _cachedOrder;
        }

        private void RestoreDefaultLayerOrder()
        {
            if (_layers == null || _layers.Count == 0)
                return;

            if (_defaultLayerOrder == null || _defaultLayerOrder.Count == 0)
                return;

            var restored = new List<Layer>(_layers.Count);
            var included = new HashSet<Layer>();

            foreach (Layer defaultLayer in _defaultLayerOrder)
            {
                if (defaultLayer == null)
                    continue;

                if (!_layers.Contains(defaultLayer))
                    continue;

                restored.Add(defaultLayer);
                included.Add(defaultLayer);
            }

            foreach (Layer layer in _layers)
            {
                if (layer == null)
                    continue;

                if (included.Contains(layer))
                    continue;

                restored.Add(layer);
            }

            _layers = restored;
        }

        private void ResetLayers(StageResetEvent evt)
        {
            RefreshLayers();

            foreach (Layer layer in _layers)
            {
                if (layer == null)
                    continue;

                layer.ResetLayer();
            }

            RestoreDefaultLayerOrder();
            _cachedOrder = Array.Empty<Layer>();
            Apply();
        }
    }
}
