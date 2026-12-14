using UnityEngine;

namespace FinalProject.Player
{
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;
        [SerializeField] private float gravity = 22f;
        [SerializeField] private float jumpHeight = 1.1f;
        [SerializeField] private float turnSpeed = 14f;

        private float _verticalVelocity = -2f;

        public CharacterController Controller
        {
            get
            {
                if (controller == null)
                {
                    controller = GetComponent<CharacterController>();
                }

                return controller;
            }
        }

        public void Step(Vector3 worldMove, bool jump, float deltaTime, float speed)
        {
            var character = Controller;
            if (character == null || !character.enabled || deltaTime <= 0f)
            {
                return;
            }

            worldMove.y = 0f;
            if (worldMove.sqrMagnitude > 1f)
            {
                worldMove = worldMove.normalized;
            }

            if (character.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            if (jump && character.isGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            }

            _verticalVelocity -= gravity * deltaTime;

            var motion = worldMove * speed;
            motion.y = _verticalVelocity;
            character.Move(motion * deltaTime);

            if (worldMove.sqrMagnitude > 0.0001f)
            {
                var targetRotation = Quaternion.LookRotation(worldMove, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                    1f - Mathf.Exp(-turnSpeed * deltaTime));
            }
        }

        public static Vector3 PredictHorizontal(Vector3 position, Vector3 worldMove, float speed, float deltaTime)
        {
            worldMove.y = 0f;
            if (worldMove.sqrMagnitude > 1f)
            {
                worldMove = worldMove.normalized;
            }

            var next = position + worldMove * (speed * deltaTime);
            next.y = position.y;
            return next;
        }

        public void ResetVerticalVelocity()
        {
            _verticalVelocity = -2f;
        }
    }
}
