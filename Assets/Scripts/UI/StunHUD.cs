using FinalProject.Combat;
using FinalProject.Player;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.UI
{
    public sealed class StunHUD : MonoBehaviour
    {
        [SerializeField] private Image stunOverlay;
        [SerializeField] private Text stunText;
        [SerializeField] private Text hitMarker;

        private PlayerStun _localStun;
        private float _retryTimer;
        private float _hitMarkerUntil;
        private int _lastStunTenths = -1;

        private void OnEnable()
        {
            StunWeapon.ShotResolved += HandleShotResolved;
        }

        private void OnDisable()
        {
            StunWeapon.ShotResolved -= HandleShotResolved;
        }

        private void Update()
        {
            if (_localStun == null)
            {
                _retryTimer -= Time.deltaTime;
                if (_retryTimer <= 0f)
                {
                    _retryTimer = 0.5f;
                    var local = PlayerRegistry.GetLocalPlayer();
                    _localStun = local != null ? local.GetComponent<PlayerStun>() : null;
                }
            }

            var stunned = _localStun != null && _localStun.IsStunned.Value;
            if (stunText != null)
            {
                if (stunned)
                {
                    var tenths = Mathf.FloorToInt(_localStun.RemainingSeconds * 10f);
                    if (tenths != _lastStunTenths)
                    {
                        _lastStunTenths = tenths;
                        stunText.text = "ATURDIDO " + (tenths / 10f).ToString("0.0") + " s";
                    }

                    var pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 10f);
                    stunText.color = new Color(1f, 0.25f, 0.2f, pulse);
                }
                else if (_lastStunTenths >= 0)
                {
                    _lastStunTenths = -1;
                    stunText.text = string.Empty;
                }
            }

            if (stunOverlay != null)
            {
                var targetAlpha = stunned ? 0.22f : 0f;
                var color = stunOverlay.color;
                color.a = Mathf.MoveTowards(color.a, targetAlpha, Time.deltaTime * 1.5f);
                stunOverlay.color = color;
            }

            if (hitMarker != null)
            {
                var remaining = _hitMarkerUntil - Time.time;
                if (remaining > 0f)
                {
                    var color = hitMarker.color;
                    color.a = Mathf.Clamp01(remaining / 0.2f);
                    hitMarker.color = color;
                }
            }
        }

        private void HandleShotResolved(bool hit)
        {
            if (hitMarker == null)
            {
                return;
            }

            hitMarker.text = hit ? "IMPACTO" : "FALLO";
            hitMarker.color = hit ? new Color(1f, 0.3f, 0.25f, 1f) : new Color(0.8f, 0.8f, 0.8f, 1f);
            _hitMarkerUntil = Time.time + 0.6f;
        }
    }
}
