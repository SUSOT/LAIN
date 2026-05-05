using Work.KJY._01_Scripts.UI.LayerSetting;
using Work.LCM._01_Scripts.Core;
using Work.LCM._01_Scripts.Layer;

namespace Work.LCM._01_Scripts.Events
{
    public static class LayerEvent
    {
        public static readonly ChangeObjectLayerEvent ChangeObjectLayerEvent = new ChangeObjectLayerEvent();
        public static readonly MoveLayerEvent MoveLayerEvent = new MoveLayerEvent();
        public static readonly ActiveLayerEvent ActiveLayerEvent = new ActiveLayerEvent();
        public static readonly ReturnLayerAndObjectEvent ReturnLayerAndObjectEvent = new ReturnLayerAndObjectEvent();

        public static readonly RequestLayerSyncEvent RequestLayerSyncEvent = new RequestLayerSyncEvent();
        public static readonly LayerCountEvent LayerCountEvent = new LayerCountEvent();
        
        // 레이어 순서 매니저 관련 이벤트들
        public static readonly LayerRowDragBeginEvent LayerRowDragBeginEvent = new LayerRowDragBeginEvent();
        public static readonly LayerRowDragDetachedEvent LayerRowDragDetachedEvent = new LayerRowDragDetachedEvent();
        public static readonly LayerRowDragMoveEvent LayerRowDragMoveEvent = new LayerRowDragMoveEvent();
        public static readonly LayerRowDragEndEvent LayerRowDragEndEvent = new LayerRowDragEndEvent();
        public static readonly LayerRowDragFinalizeEvent LayerRowDragFinalizeEvent = new LayerRowDragFinalizeEvent();
        
        // 최종적으로 레이저 갱신후에 갱신될 기믹들이 쓰는 이벤트
        public static readonly LayerApplyCompleteEvent LayerApplyCompleteEvent = new LayerApplyCompleteEvent();
    }

    public class ChangeObjectLayerEvent : GameEvent
    {
        public LayerObject LayerObject;
        public int TargetLayerIndex;
        public bool WorldPositionStays;

        public ChangeObjectLayerEvent Initialize(LayerObject layerObject, int targetLayerIndex, bool worldPositionStays)
        {
            LayerObject = layerObject;
            TargetLayerIndex = targetLayerIndex;
            WorldPositionStays = worldPositionStays;
            return this;
        }
    }

    public class MoveLayerEvent : GameEvent
    {
        public int LayerIndex;
        public int TargetLayerIndex;

        public MoveLayerEvent Initialize(int layerIndex, int targetLayerIndex)
        {
            LayerIndex = layerIndex;
            TargetLayerIndex = targetLayerIndex;
            return this;
        }
    }

    public class ActiveLayerEvent : GameEvent
    {
        public int LayerIndex;
        public bool IsActive;

        public ActiveLayerEvent Initialize(int layerIndex, bool isActive)
        {
            LayerIndex = layerIndex;
            IsActive = isActive;
            return this;
        }
    }

    public class ReturnLayerAndObjectEvent : GameEvent
    {
        public int LayerIndex;
        public bool IsActive;
        public bool IsActiveLocked;
        public bool IsOrderLocked;
        public LayerObject[] Objects;
        
        public ReturnLayerAndObjectEvent Initialize(int layerIndex, bool isActive, bool isActiveLocked, bool isOrderLocked, LayerObject[] objects)
        {
            LayerIndex = layerIndex;
            IsActive = isActive;
            IsActiveLocked = isActiveLocked;
            IsOrderLocked = isOrderLocked;
            Objects = objects;
            return this;
        }
    }

    public class RequestLayerSyncEvent : GameEvent
    {
        public bool ForceRefresh;

        public RequestLayerSyncEvent Initialize(bool forceRefresh)
        {
            ForceRefresh = forceRefresh;
            return this;
        }
    }

    public class LayerCountEvent : GameEvent
    {
        public int TotalLayers;

        public LayerCountEvent Initialize(int totalLayers)
        {
            TotalLayers = totalLayers;
            return this;
        }
    }

    public class LayerRowDragBeginEvent : GameEvent
    {
        public LayerDragDrop DragItem;
        public UnityEngine.RectTransform Placeholder;

        public LayerRowDragBeginEvent Initialize(LayerDragDrop dragItem, UnityEngine.RectTransform placeholder)
        {
            DragItem = dragItem;
            Placeholder = placeholder;
            return this;
        }
    }

    public class LayerRowDragDetachedEvent : GameEvent
    {
        public LayerDragDrop DragItem;

        public LayerRowDragDetachedEvent Initialize(LayerDragDrop dragItem)
        {
            DragItem = dragItem;
            return this;
        }
    }

    public class LayerRowDragMoveEvent : GameEvent
    {
        public LayerDragDrop DragItem;
        public UnityEngine.EventSystems.PointerEventData PointerEventData;

        public LayerRowDragMoveEvent Initialize(LayerDragDrop dragItem, UnityEngine.EventSystems.PointerEventData pointerEventData)
        {
            DragItem = dragItem;
            PointerEventData = pointerEventData;
            return this;
        }
    }

    public class LayerRowDragEndEvent : GameEvent
    {
        public LayerDragDrop DragItem;

        public LayerRowDragEndEvent Initialize(LayerDragDrop dragItem)
        {
            DragItem = dragItem;
            return this;
        }
    }

    public class LayerRowDragFinalizeEvent : GameEvent
    {
        public LayerDragDrop DragItem;

        public LayerRowDragFinalizeEvent Initialize(LayerDragDrop dragItem)
        {
            DragItem = dragItem;
            return this;
        }
    }

    public class LayerApplyCompleteEvent : GameEvent
    {
        
    }
}
