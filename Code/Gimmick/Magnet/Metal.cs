using DG.Tweening;
using Game.Gimmick;
using UnityEngine;

namespace Work.LCM._01_Scripts.Gimmick.Magnet
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Metal : GimmickBase
    {
        [SerializeField, Min(0.1f)] private float pullSpeed = 8f;

        private Rigidbody2D _rb;
        private Tweener _moveTween;
        private Magnet _targetMagnet;
        private Vector2 _currentTargetPosition;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            Magnet nearestMagnet = FindNearestMagnet();
            if (nearestMagnet == null)
            {
                StopPull();
                return;
            }

            _targetMagnet = nearestMagnet;
            UpdatePullTween();
        }

        private Magnet FindNearestMagnet()
        {
            Magnet best = null;
            float bestDistanceSqr = float.MaxValue;

            foreach (var magnet in Magnet.ActiveMagnets)
            {
                if (magnet == null || !magnet.CanAttract)
                    continue;

                float maxDistance = magnet.DetectRadius;
                float distanceSqr = (magnet.transform.position - transform.position).sqrMagnitude;
                if (distanceSqr > maxDistance * maxDistance)
                    continue;

                if (distanceSqr < bestDistanceSqr)
                {
                    bestDistanceSqr = distanceSqr;
                    best = magnet;
                }
            }

            return best;
        }

        private void UpdatePullTween()
        {
            if (_targetMagnet == null)
                return;

            Vector2 nextTargetPosition = _targetMagnet.transform.position;

            if (_moveTween == null)
            {
                _currentTargetPosition = nextTargetPosition;
                _moveTween = _rb.DOMove(_currentTargetPosition, pullSpeed)
                    .SetSpeedBased(true)
                    .SetEase(Ease.Linear)
                    .SetUpdate(UpdateType.Fixed)
                    .SetAutoKill(false)
                    .Pause();
            }

            if ((_currentTargetPosition - nextTargetPosition).sqrMagnitude > 0.0001f || !_moveTween.IsPlaying())
            {
                _currentTargetPosition = nextTargetPosition;
                _moveTween.ChangeEndValue(_currentTargetPosition, true);
                _moveTween.Play();
            }
        }

        private void StopPull()
        {
            _targetMagnet = null;

            if (_moveTween == null)
                return;

            _moveTween.Kill();
            _moveTween = null;
        }

        private void OnDisable()
        {
            StopPull();
        }
    }
}
