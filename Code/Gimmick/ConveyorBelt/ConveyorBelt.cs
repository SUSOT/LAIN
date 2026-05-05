using System.Collections.Generic;
using Game.Gimmick;
using UnityEngine;
using Work.LCM._01_Scripts.Gimmick.Lever;

namespace Work.LCM._01_Scripts.Gimmick.ConveyorBelt
{
    public class ConveyorBelt : GimmickBase, ISwitchable
    {
        [SerializeField] private bool isRightMove = true;
        [SerializeField, Min(0f)] private float beltSpeed = 3f;

        [SerializeField] private GameObject[] gears;
        [SerializeField] private float gearSpeedMultiplier;

        private readonly HashSet<Rigidbody2D> _contactObjects = new();

        private float beltVelocityX => isRightMove ? beltSpeed : -beltSpeed;
        private float _gearRotationSpeed = 10f;
        private bool _defaultRightMove;

        protected override void Awake()
        {
            base.Awake();
            _gearRotationSpeed = beltSpeed * gearSpeedMultiplier;
            _defaultRightMove = isRightMove;
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            _contactObjects.Add(other.rigidbody);
        }

        private void OnCollisionExit2D(Collision2D other)
        {
            _contactObjects.Remove(other.rigidbody);
        }

        protected override void ConditionFixedUpdate()
        {
            base.ConditionFixedUpdate();

            if (powerSupplied)
            {
                foreach (var gear in gears)
                {
                    gear.transform.Rotate(0f, 0f, 
                        _gearRotationSpeed * Time.fixedDeltaTime * (isRightMove ? -1 : 1));
                }
            }

            if (_contactObjects.Count == 0) return;

            _contactObjects.RemoveWhere(rigid => rigid == null || rigid.bodyType != RigidbodyType2D.Dynamic);

            foreach (Rigidbody2D rigid in _contactObjects)
            {
                if (!rigid) continue;
                rigid.linearVelocity = new Vector2(beltVelocityX, rigid.linearVelocity.y);
            }
        }

        private void OnDisable()
        {
            _contactObjects.Clear();
        }

        public void Switch()
        {
            isRightMove = !isRightMove;
        }

        public override void ResetObject()
        {
            base.ResetObject();
            isRightMove = _defaultRightMove;
        }
    }
}