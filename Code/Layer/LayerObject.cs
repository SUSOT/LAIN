using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Work.LCM._01_Scripts.Layer
{
    public abstract class LayerObject : MonoBehaviour
    {
        private const string DefaultObjectTag = "DefaultObject";
        private const int DefaultObjectLayerNumber = 10000;
        private const float BackLayerBrightness = 0.6f;

        [Header("Covered Check")]
        [SerializeField] private Vector2 coveredCheckSize = Vector2.one;
        [SerializeField] private Vector2 coveredCheckOffset = Vector2.zero;
        [SerializeField, Min(0f)] private float tintTransitionDuration = 0.2f;
        [SerializeField] private Ease tintTransitionEase = Ease.OutQuad;

        protected SpriteRenderer spriteRenderer { get; private set; }
        protected List<LayerObject> CoveredObjects => _coveredObjects;

        public static int MaxLayerNumber { get; set; } = 1;

        public bool IsCovered { get; private set; }
        public LayerObject CoveringObject { get; private set; }

        public int SortingOrder
        {
            get
            {
                if (!TryCacheSpriteRenderer())
                    return 0;

                if (IsDefaultObject())
                    return GetHighestFixedDefaultSortingOrder();

                int activeRendererHighestOrder = GetHighestSortingOrderFromActiveRenderers();
                if (activeRendererHighestOrder != int.MinValue)
                    return activeRendererHighestOrder;

                int anyRendererHighestOrder = GetHighestSortingOrderFromAllRenderers();
                return anyRendererHighestOrder == int.MinValue ? 0 : anyRendererHighestOrder;
            }
        }

        public int LayerNumber
        {
            get => IsDefaultObject() ? DefaultObjectLayerNumber : _layerNumber;
            set => _layerNumber = value;
        }

        private int _layerNumber;
        private int[] _defaultSortingOrders = System.Array.Empty<int>();
        private int[] _fixedDefaultObjectSortingOrders = System.Array.Empty<int>();
        private Color[] _defaultColors = System.Array.Empty<Color>();
        private Tween[] _tintTweens = System.Array.Empty<Tween>();
        private bool _defaultSortingCaptured;
        private SpriteRenderer[] _spriteRenderers = System.Array.Empty<SpriteRenderer>();
        private bool _rendererMissingLogged;
        private readonly List<LayerObject> _coveredObjects = new List<LayerObject>();

        protected virtual void Awake()
        {
            if (!TryCacheSpriteRenderer())
                return;

            if (IsDefaultObject())
                ApplyFixedDefaultObjectSortingOrders();
        }

        public void UpdateCoveredStatus(bool covered, LayerObject coveringObject = null, bool forceNotify = false)
        {
            LayerObject resolvedCoveringObject = covered ? coveringObject : null;
            bool isChanged = IsCovered != covered || CoveringObject != resolvedCoveringObject;
            if (!isChanged && !forceNotify)
                return;

            IsCovered = covered;
            CoveringObject = resolvedCoveringObject;
            OnCoveredChanged(covered);
        }

        protected virtual void OnCoveredChanged(bool covered)
        {
        }

        internal void ClearCoveredObjects()
        {
            _coveredObjects.Clear();
        }

        internal void AddCoveredObject(LayerObject coveredObject)
        {
            if (coveredObject == null)
                return;

            if (_coveredObjects.Contains(coveredObject))
                return;

            _coveredObjects.Add(coveredObject);
        }

        public virtual void ApplySorting(int baseSortingOrder)
        {
            if (!TryCacheSpriteRenderer())
                return;

            if (IsDefaultObject())
            {
                ApplyFixedDefaultObjectSortingOrders();
                return;
            }

            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                if (renderer == null)
                    continue;

                int defaultOrder = i < _defaultSortingOrders.Length ? _defaultSortingOrders[i] : renderer.sortingOrder;
                renderer.sortingOrder = baseSortingOrder + defaultOrder;
            }

            ApplyLayerTint();
        }

        public virtual bool GetDesiredActiveState(bool layerIsActive) => layerIsActive;

        public virtual bool CanShowInHighlightPreview() => true;

        public virtual Bounds GetBounds()
        {
            return TryCacheSpriteRenderer() ? spriteRenderer.bounds : default;
        }

        public virtual Bounds GetCoveredCheckBounds()
        {
            Vector2 size = new Vector2(Mathf.Abs(coveredCheckSize.x), Mathf.Abs(coveredCheckSize.y));
            Vector3 center = transform.position + (Vector3)coveredCheckOffset;
            return new Bounds(center, new Vector3(size.x, size.y, 0.01f));
        }

#if UNITY_EDITOR
        protected virtual void OnDrawGizmosSelected()
        {
            Bounds bounds = GetCoveredCheckBounds();
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(bounds.center, new Vector3(bounds.size.x, bounds.size.y, 0f));
        }
#endif

        private bool TryCacheSpriteRenderer()
        {
            if (HasAnyValidRenderer(_spriteRenderers))
                return true;

            _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (!HasAnyValidRenderer(_spriteRenderers))
            {
                if (!_rendererMissingLogged)
                {
                    Debug.LogError($"SpriteRenderer가 없습니다. ({name})");
                    _rendererMissingLogged = true;
                }

                return false;
            }

            spriteRenderer = _spriteRenderers[0];

            if (!_defaultSortingCaptured)
                CaptureDefaultRendererState();

            return true;
        }

        private static bool HasAnyValidRenderer(SpriteRenderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0)
                return false;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    return true;
            }

            return false;
        }

        private void CaptureDefaultRendererState()
        {
            int count = _spriteRenderers.Length;

            _defaultSortingOrders = new int[count];
            _fixedDefaultObjectSortingOrders = new int[count];
            _defaultColors = new Color[count];
            _tintTweens = new Tween[count];

            for (int i = 0; i < count; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                int initialSortingOrder = renderer != null ? renderer.sortingOrder : 0;

                _defaultSortingOrders[i] = initialSortingOrder;
                _fixedDefaultObjectSortingOrders[i] = initialSortingOrder + DefaultObjectLayerNumber;
                _defaultColors[i] = renderer != null ? renderer.color : Color.white;
            }

            _defaultSortingCaptured = true;
        }

        private int GetHighestFixedDefaultSortingOrder()
        {
            int highestOrder = int.MinValue;

            for (int i = 0; i < _fixedDefaultObjectSortingOrders.Length; i++)
            {
                if (_fixedDefaultObjectSortingOrders[i] > highestOrder)
                    highestOrder = _fixedDefaultObjectSortingOrders[i];
            }

            return highestOrder == int.MinValue ? 0 : highestOrder;
        }

        private int GetHighestSortingOrderFromActiveRenderers()
        {
            int highestOrder = int.MinValue;

            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                if (renderer == null)
                    continue;

                if (!renderer.gameObject.activeInHierarchy)
                    continue;

                if (!renderer.enabled)
                    continue;

                if (renderer.sortingOrder > highestOrder)
                    highestOrder = renderer.sortingOrder;
            }

            return highestOrder;
        }

        private int GetHighestSortingOrderFromAllRenderers()
        {
            int highestOrder = int.MinValue;

            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                if (renderer == null)
                    continue;

                if (renderer.sortingOrder > highestOrder)
                    highestOrder = renderer.sortingOrder;
            }

            return highestOrder;
        }

        private bool IsDefaultObject()
        {
            return CompareTag(DefaultObjectTag);
        }

        private void ApplyFixedDefaultObjectSortingOrders()
        {
            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                if (renderer == null)
                    continue;

                int fixedOrder = i < _fixedDefaultObjectSortingOrders.Length
                    ? _fixedDefaultObjectSortingOrders[i]
                    : renderer.sortingOrder + DefaultObjectLayerNumber;

                renderer.sortingOrder = fixedOrder;
            }
        }

        private void ApplyLayerTint()
        {
            int maxLayer = Mathf.Max(1, MaxLayerNumber);
            int layer = Mathf.Clamp(LayerNumber, 1, maxLayer);

            float frontWeight = maxLayer <= 1
                ? 1f
                : 1f - (float)(layer - 1) / (maxLayer - 1);

            float brightness = Mathf.Lerp(BackLayerBrightness, 1f, frontWeight);

            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer renderer = _spriteRenderers[i];
                if (renderer == null)
                    continue;

                Color baseColor = i < _defaultColors.Length ? _defaultColors[i] : renderer.color;
                Color targetColor = new Color(
                    Mathf.Clamp01(baseColor.r * brightness),
                    Mathf.Clamp01(baseColor.g * brightness),
                    Mathf.Clamp01(baseColor.b * brightness),
                    baseColor.a);

                if (i < _tintTweens.Length && _tintTweens[i] != null && _tintTweens[i].IsActive())
                    _tintTweens[i].Kill();

                if (!Application.isPlaying || tintTransitionDuration <= 0f)
                {
                    renderer.color = targetColor;

                    if (i < _tintTweens.Length)
                        _tintTweens[i] = null;

                    continue;
                }

                Tween tween = renderer
                    .DOColor(targetColor, tintTransitionDuration)
                    .SetEase(tintTransitionEase)
                    .SetLink(gameObject, LinkBehaviour.KillOnDestroy);

                if (i < _tintTweens.Length)
                    _tintTweens[i] = tween;
            }
        }
    }
}
