using FinalProject.Core;
using UnityEngine;

namespace FinalProject.Flag
{
    public sealed class FlagVisual : MonoBehaviour
    {
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Material neutralMaterial;
        [SerializeField] private Material blueMaterial;
        [SerializeField] private Material redMaterial;

        private FlagNetwork _flag;
        private Material _current;

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
            {
                renderers = GetComponentsInChildren<Renderer>();
            }

            _flag = GetComponent<FlagNetwork>();
        }

        private void Update()
        {
            if (_flag == null || renderers == null)
            {
                return;
            }

            var target = neutralMaterial;
            if (_flag.State.Value == FlagState.Carried)
            {
                target = _flag.CarrierTeam.Value == TeamId.Blue ? blueMaterial : redMaterial;
            }

            if (target == null || target == _current)
            {
                return;
            }

            _current = target;
            for (var index = 0; index < renderers.Length; index++)
            {
                if (renderers[index] != null)
                {
                    renderers[index].sharedMaterial = target;
                }
            }
        }
    }
}
