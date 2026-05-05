using UnityEngine;

namespace Work.LCM._01_Scripts.Stage
{
    [RequireComponent(typeof(Collider2D))]
    public class StageCollider : MonoBehaviour
    {
        [SerializeField] private Collider2D selfCollider;
        [SerializeField] private Collider2D childCollider;

        private StageManager _stageManager;
        private int _stageIndex = -1;
        private int _playerLayer;
        private bool _childCollidersEnabled;
        private bool _moveAreaOccupied;

        private void Awake()
        {
            if (selfCollider == null)
                selfCollider = GetComponent<Collider2D>();

            if (selfCollider != null)
                selfCollider.isTrigger = true;

            _playerLayer = LayerMask.NameToLayer("Player");
        }

        public void Initialize(StageManager manager, int stageIndex)
        {
            _stageManager = manager;
            _stageIndex = stageIndex;
            ResetGateTriggers();
        }

        public void ResetGateTriggers()
        {
            SetChildCollidersEnabled(false);
            _moveAreaOccupied = false;
        }

        private void FixedUpdate()
        {
            if (!_childCollidersEnabled)
                TryActivateChildCollidersByOverlap();

            if (!_childCollidersEnabled || _stageManager == null || childCollider == null || !childCollider.enabled)
                return;

            bool touchingMoveArea = IsPlayerOverlapping(childCollider);
            if (!touchingMoveArea)
            {
                _moveAreaOccupied = false;
                return;
            }

            if (_moveAreaOccupied)
                return;

            _moveAreaOccupied = true;
            _stageManager.RequestMoveFromGate(_stageIndex);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryActivateChildColliders(other);
        }

        private void TryActivateChildColliders(Collider2D other)
        {
            if (!IsPlayerCollider(other))
                return;

            SetChildCollidersEnabled(true);
        }

        private void TryActivateChildCollidersByOverlap()
        {
            if (selfCollider == null)
                return;

            if (!IsPlayerOverlapping(selfCollider))
                return;

            SetChildCollidersEnabled(true);
        }

        private void SetChildCollidersEnabled(bool enable)
        {
            _childCollidersEnabled = enable;

            if (childCollider != null)
                childCollider.enabled = enable;

            if (!enable)
                _moveAreaOccupied = false;
        }

        private bool IsPlayerOverlapping(Collider2D col)
        {
            if (col == null || _playerLayer < 0)
                return false;

            Bounds bounds = col.bounds;
            Collider2D overlap = Physics2D.OverlapBox(bounds.center, bounds.size, 0f, 1 << _playerLayer);
            return overlap != null;
        }

        private bool IsPlayerCollider(Collider2D col)
        {
            if (col == null || _playerLayer < 0)
                return false;

            return col.gameObject.layer == _playerLayer;
        }
    }
}
