using UnityEngine;
using UnityEngine.InputSystem;

namespace FinalProject.Player
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _jumpAction;
        private InputAction _fireAction;
        private bool _inputEnabled;
        private bool _jumpQueued;
        private bool _fireQueued;
        private bool _hasAutomationMove;
        private Vector3 _automationMove;
        private bool _automationJump;

        public bool IsEnabled => _inputEnabled;
        public bool HasAutomationMove => _hasAutomationMove;
        public Vector3 AutomationMove => _automationMove;
        public bool AutomationJump => _automationJump;

        public Vector2 Move
        {
            get
            {
                if (!_inputEnabled || _moveAction == null)
                {
                    return Vector2.zero;
                }

                return _moveAction.ReadValue<Vector2>();
            }
        }

        public Vector2 Look
        {
            get
            {
                if (!_inputEnabled || _lookAction == null)
                {
                    return Vector2.zero;
                }

                return _lookAction.ReadValue<Vector2>();
            }
        }

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogWarning("[PlayerInputReader] No InputActionAsset assigned.");
                return;
            }

            _moveAction = actions.FindAction("Gameplay/Move", false);
            _lookAction = actions.FindAction("Gameplay/Look", false);
            _jumpAction = actions.FindAction("Gameplay/Jump", false);
            _fireAction = actions.FindAction("Gameplay/Fire", false);
        }

        private void Update()
        {
            if (!_inputEnabled)
            {
                return;
            }

            if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                _jumpQueued = true;
            }

            if (_fireAction != null && _fireAction.WasPressedThisFrame())
            {
                _fireQueued = true;
            }
        }

        private void OnDisable()
        {
            if (actions != null)
            {
                actions.Disable();
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            if (_inputEnabled == enabled)
            {
                return;
            }

            _inputEnabled = enabled;
            if (actions != null)
            {
                if (enabled)
                {
                    actions.Enable();
                }
                else
                {
                    actions.Disable();
                }
            }

            if (!enabled)
            {
                _jumpQueued = false;
                _fireQueued = false;
            }
        }

        public bool ConsumeJump()
        {
            var pressed = _jumpQueued || _automationJump;
            _jumpQueued = false;
            return pressed;
        }

        public bool ConsumeFire()
        {
            var pressed = _fireQueued;
            _fireQueued = false;
            return pressed;
        }

        public void QueueAutomationFire()
        {
            _fireQueued = true;
        }

        public void SetAutomationWorldMove(Vector3 worldMove)
        {
            _hasAutomationMove = true;
            _automationMove = worldMove;
        }

        public void SetAutomationJump(bool jump)
        {
            _automationJump = jump;
        }

        public void ClearAutomation()
        {
            _hasAutomationMove = false;
            _automationMove = Vector3.zero;
            _automationJump = false;
        }
    }
}
