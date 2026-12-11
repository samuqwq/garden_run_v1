using UnityEngine;
using UnityEngine.InputSystem;

namespace GardenRun.Player
{
    /// <summary>Reads the project's existing Player action map for the ant controller and camera.</summary>
    [DisallowMultipleComponent]
    public sealed class AntInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actionAsset;
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap _playerMap;
        private InputAction _move;
        private InputAction _look;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _interact;

        public Vector2 MoveValue => _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 LookValue => _look != null ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpPressedThisFrame => _jump != null && _jump.WasPressedThisFrame();
        public bool SprintHeld => _sprint != null && _sprint.IsPressed();
        public bool InteractPressedThisFrame => _interact != null && _interact.WasPressedThisFrame();
        public bool IsReady => _playerMap != null && _move != null && _look != null && _jump != null &&
                               _sprint != null && _interact != null;

        /// <summary>Assigns the project's action asset before entering Play Mode.</summary>
        public void SetActionAsset(InputActionAsset asset)
        {
            actionAsset = asset;
            ResolveActions();
        }

        private void Awake()
        {
            ResolveActions();
        }

        private void OnEnable()
        {
            if (_playerMap != null)
                _playerMap.Enable();
        }

        private void OnDisable()
        {
            if (_playerMap != null)
                _playerMap.Disable();
        }

        private void ResolveActions()
        {
            if (actionAsset == null)
            {
                Debug.LogError("AntInputReader requires the project's InputActionAsset.", this);
                return;
            }

            _playerMap = actionAsset.FindActionMap(actionMapName, throwIfNotFound: false);
            if (_playerMap == null)
            {
                Debug.LogError($"Input action map '{actionMapName}' was not found.", this);
                return;
            }

            _move = _playerMap.FindAction("Move", throwIfNotFound: false);
            _look = _playerMap.FindAction("Look", throwIfNotFound: false);
            _jump = _playerMap.FindAction("Jump", throwIfNotFound: false);
            _sprint = _playerMap.FindAction("Sprint", throwIfNotFound: false);
            _interact = _playerMap.FindAction("Interact", throwIfNotFound: false);

            if (!IsReady)
                Debug.LogError("The Player action map must contain Move, Look, Jump, Sprint, and Interact actions.", this);
        }
    }
}
