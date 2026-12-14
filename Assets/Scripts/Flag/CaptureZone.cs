using FinalProject.Core;
using UnityEngine;

namespace FinalProject.Flag
{
    public sealed class CaptureZone : MonoBehaviour
    {
        [SerializeField] public TeamId team = TeamId.None;
        [SerializeField] public float radius = 3f;

        public bool Contains(Vector3 worldPosition)
        {
            var delta = worldPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= radius * radius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = team == TeamId.Blue
                ? new Color(0.2f, 0.45f, 1f, 0.6f)
                : new Color(1f, 0.25f, 0.25f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
