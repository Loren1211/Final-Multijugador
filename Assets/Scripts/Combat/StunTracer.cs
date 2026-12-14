using UnityEngine;

namespace FinalProject.Combat
{
    public sealed class StunTracer : MonoBehaviour
    {
        private static Material s_FallbackMaterial;
        private LineRenderer _line;
        private float _duration;
        private float _elapsed = 0f;
        private Color _color;

        public static void Draw(Vector3 from, Vector3 to, Color color, float duration, Material material = null)
        {
            var go = new GameObject("StunTracer");
            var tracer = go.AddComponent<StunTracer>();
            tracer.Initialize(from, to, color, duration, material);
        }

        private void Initialize(Vector3 from, Vector3 to, Color color, float duration, Material material)
        {
            _duration = Mathf.Max(0.05f, duration);
            _color = color;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.SetPosition(0, from);
            _line.SetPosition(1, to);
            _line.startWidth = 0.05f;
            _line.endWidth = 0.02f;
            _line.startColor = color;
            _line.endColor = color;
            _line.numCapVertices = 2;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.sharedMaterial = material != null ? material : GetFallbackMaterial();
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            var t = 1f - Mathf.Clamp01(_elapsed / _duration);
            var faded = new Color(_color.r, _color.g, _color.b, _color.a * t);
            if (_line != null)
            {
                _line.startColor = faded;
                _line.endColor = faded;
            }

            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
            }
        }

        private static Material GetFallbackMaterial()
        {
            if (s_FallbackMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }

                s_FallbackMaterial = new Material(shader);
            }

            return s_FallbackMaterial;
        }
    }
}
