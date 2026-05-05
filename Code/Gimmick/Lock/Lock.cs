using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;
using Work.LCM._01_Scripts.Core;
using Work.LCM._01_Scripts.Events;

namespace Work.LCM._01_Scripts.Gimmick.Lock
{
    public class Lock : InteractableGimmick
    {
        [Header("Lock Parts")]
        [SerializeField] private Rigidbody2D[] lockParts = new Rigidbody2D[2];
        [SerializeField] private float upPower;
        [SerializeField] private float verticalPower;
        [SerializeField] private float torquePower = 2f;

        [Header("Events")]
        [SerializeField] private GameEventChannelSO layerEvent;

        private readonly Vector3[] _partsLocalPositions = new Vector3[2];
        private readonly Quaternion[] _partsLocalRotations = new Quaternion[2];
        private readonly HashSet<GimmickBase> _blockedGimmicks = new HashSet<GimmickBase>();

        private BoxCollider2D _boxCollider;
        private bool _isLocked = true;

        protected override void Awake()
        {
            base.Awake();
            CacheLockPartTransforms();
            _boxCollider = GetComponent<BoxCollider2D>();
        }

        protected override bool UseAction()
        {
            if (!_isLocked)
                return false;

            UnlockLockState();
            PlayUnlockParts();
            ReleaseBlockedGimmickPower();
            RequestLayerRefresh();
            return true;
        }

        public override void ResetObject()
        {
            base.ResetObject();
            ResetLockState();
            ResetLockParts();
            _blockedGimmicks.Clear();
            BlockCoveredGimmickPower();
            RequestLayerRefresh();
        }

        public void RegisterBlockedGimmick(GimmickBase gimmick)
        {
            if (gimmick == null)
                return;

            _blockedGimmicks.Add(gimmick);
        }

        private void UnlockLockState()
        {
            _isLocked = false;

            if (_boxCollider != null)
                _boxCollider.enabled = false;

            if (spriteRenderer != null)
                spriteRenderer.enabled = false;
        }

        private void ResetLockState()
        {
            _isLocked = true;

            if (spriteRenderer != null)
                spriteRenderer.enabled = true;

            if (_boxCollider != null)
                _boxCollider.enabled = true;
        }

        private void CacheLockPartTransforms()
        {
            for (int i = 0; i < lockParts.Length; i++)
            {
                Rigidbody2D rb = lockParts[i];
                if (rb == null)
                    continue;

                _partsLocalPositions[i] = rb.transform.localPosition;
                _partsLocalRotations[i] = rb.transform.localRotation;
            }
        }

        private void PlayUnlockParts()
        {
            for (int i = 0; i < lockParts.Length; i++)
            {
                Rigidbody2D rb = lockParts[i];
                if (rb == null)
                    continue;

                rb.gameObject.SetActive(true);
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;

                Vector2 force = new((i == 0 ? 1f : -1f) * verticalPower, upPower);
                rb.AddForce(force, ForceMode2D.Impulse);

                float torque = (i == 0 ? 1f : -1f) * torquePower;
                rb.AddTorque(torque, ForceMode2D.Impulse);
            }
        }

        private void ResetLockParts()
        {
            for (int i = 0; i < lockParts.Length; i++)
            {
                Rigidbody2D rb = lockParts[i];
                if (rb == null)
                    continue;

                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.transform.localPosition = _partsLocalPositions[i];
                rb.transform.localRotation = _partsLocalRotations[i];
                rb.gameObject.SetActive(false);
            }
        }

        private void RequestLayerRefresh()
        {
            if (layerEvent == null)
                return;

            layerEvent.RaiseEvent(LayerEvent.RequestLayerSyncEvent.Initialize(true));
        }

        private void ReleaseBlockedGimmickPower()
        {
            CollectOverlappedGimmicks(includeFrontGimmick: true);

            foreach (GimmickBase gimmick in _blockedGimmicks)
            {
                if (gimmick != null)
                    gimmick.SupplyPower(true);
            }

            _blockedGimmicks.Clear();
        }

        private void BlockCoveredGimmickPower()
        {
            CollectOverlappedGimmicks(includeFrontGimmick: false);

            foreach (GimmickBase gimmick in _blockedGimmicks)
            {
                if (gimmick == null)
                    continue;

                gimmick.SupplyPower(false);
            }
        }

        private void CollectOverlappedGimmicks(bool includeFrontGimmick)
        {
            Bounds bounds = GetCoveredCheckBounds();
            Collider2D[] overlaps = Physics2D.OverlapBoxAll(
                bounds.center,
                new Vector2(bounds.size.x, bounds.size.y),
                0f);

            int lockSortingOrder = SortingOrder;

            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D overlap = overlaps[i];
                if (overlap == null)
                    continue;

                GimmickBase overlapGimmick = overlap.GetComponentInParent<GimmickBase>();
                if (overlapGimmick == null || overlapGimmick == this)
                    continue;

                if (!includeFrontGimmick && overlapGimmick.SortingOrder >= lockSortingOrder)
                    continue;

                _blockedGimmicks.Add(overlapGimmick);
            }
        }
    }
}
