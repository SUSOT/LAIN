using Game.Gimmick;
using UnityEngine;

namespace Work.LCM._01_Scripts.Gimmick.Lever
{
    public class Lever : InteractableGimmick
    {
        [SerializeField] private GimmickBase gimmick;
        [SerializeField] private GameObject handleObject;

        private bool _isReadyToTrigger;
        private ISwitchable _switchable;

        protected override void Awake()
        {
            base.Awake();
            _switchable = gimmick as ISwitchable;
            handleObject.SetActive(false);
        }

        protected override bool UseAction()
        {
            handleObject.SetActive(true);
            _isReadyToTrigger = true;
            return true;
        }

        public override void ResetObject()
        {
            base.ResetObject();
            _isReadyToTrigger = false;
            handleObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer == LayerMask.NameToLayer("Player") && _isReadyToTrigger)
            {
                TriggerSwitch();
            }
        }

        private void TriggerSwitch()
        {
            _switchable.Switch();
        }
    }
}
