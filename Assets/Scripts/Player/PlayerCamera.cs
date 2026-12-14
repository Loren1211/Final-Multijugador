using FinalProject.Core;
using FinalProject.Game;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Player
{
    public sealed class PlayerCamera : MonoBehaviour
    {
        [SerializeField] private PlayerNetwork playerNetwork;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private float distance = 5f;
        [SerializeField] private float height = 1.65f;
        [SerializeField] private float sensitivity = 0.12f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float collisionRadius = 0.18f;

        private Camera _camera;
        private float _yaw;
        private float _pitch = 12f;
        private bool _cursorLocked;
        private int _arenaSceneIndex = -1;

        public float Yaw => _yaw;

        public Vector3 AimDirection => Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;

        private void Awake()
        {
            if (playerNetwork == null)
            {
                playerNetwork = GetComponent<PlayerNetwork>();
            }

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }
        }

        private void OnDisable()
        {
            SetCursorLocked(false);
        }

        private void LateUpdate()
        {
            if (playerNetwork == null || !playerNetwork.IsSpawned || !playerNetwork.IsOwner)
            {
                return;
            }

            if (_arenaSceneIndex < 0)
            {
                _arenaSceneIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Arena.unity");
            }

            if (_arenaSceneIndex < 0 ||
                SceneManager.GetActiveScene().buildIndex != _arenaSceneIndex)
            {
                SetCursorLocked(false);
                _camera = null;
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    _camera = FindFirstObjectByType<Camera>();
                }

                if (_camera == null)
                {
                    return;
                }

                _yaw = playerNetwork.Team.Value == TeamId.Blue ? 90f
                    : playerNetwork.Team.Value == TeamId.Red ? -90f
                    : transform.eulerAngles.y;
            }

            var match = MatchManager.Instance;
            var roundFinished = match != null && match.Phase.Value == MatchPhase.Finished;

            SetCursorLocked(!roundFinished);

            if (!roundFinished && inputReader != null && inputReader.IsEnabled)
            {
                var look = inputReader.Look;
                _yaw += look.x * sensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, minPitch, maxPitch);
            }

            var pivot = transform.position + Vector3.up * height;
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var direction = rotation * Vector3.back;
            var target = pivot + direction * distance;

            var mask = ~(1 << gameObject.layer);
            if (Physics.SphereCast(pivot, collisionRadius, direction, out var hit, distance, mask,
                    QueryTriggerInteraction.Ignore))
            {
                target = pivot + direction * Mathf.Max(0.4f, hit.distance - 0.1f);
            }

            _camera.transform.SetPositionAndRotation(target, rotation);
        }

        public void SetYaw(float yaw)
        {
            _yaw = yaw;
        }

        public void SetAim(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private void SetCursorLocked(bool locked)
        {
            if (_cursorLocked == locked)
            {
                return;
            }

            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
