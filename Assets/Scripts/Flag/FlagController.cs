using FinalProject.Combat;
using FinalProject.Core;
using FinalProject.Game;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Flag
{
    public sealed class FlagController : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private FlagNetwork flagNetwork;
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private CaptureZone[] captureZones;

        [Header("Tuning")]
        [SerializeField] private float pickupRadius = GameConstants.FlagPickupRadius;
        [SerializeField] private float returnTransitionSeconds = 0.4f;
        [SerializeField] private Vector3 carriedOffset = new Vector3(0f, 0.1f, 0f);
        [SerializeField] private float droppedHeight = 0.45f;
        [SerializeField] private float droppedTilt = 65f;

        private Vector3 _centerPosition;
        private Quaternion _centerRotation;
        private Vector3 _lastCarrierPosition;
        private PlayerNetwork _carrier;
        private double _pickupLockoutEnd;
        private double _nextPickupCheck;
        private double _returnStartTime;
        private Vector3 _returnStartPosition;
        private Quaternion _returnStartRotation;

        public string LastDropReason { get; private set; } = "none";

        private void Awake()
        {
            if (flagNetwork == null)
            {
                flagNetwork = GetComponent<FlagNetwork>();
            }

            _centerPosition = transform.position;
            _centerRotation = transform.rotation;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            _centerPosition = transform.position;
            _centerRotation = transform.rotation;
            _carrier = null;
            flagNetwork.State.Value = FlagState.AtCenter;
            flagNetwork.CarrierClientId.Value = ulong.MaxValue;
            flagNetwork.CarrierTeam.Value = TeamId.None;
            flagNetwork.ReturnAtServerTime.Value = -1d;
            transform.SetPositionAndRotation(_centerPosition, _centerRotation);
            Debug.Log("[FlagController] Flag ready at centre " + _centerPosition + ".");
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || flagNetwork == null)
            {
                return;
            }

            if (matchManager != null && matchManager.Phase.Value != MatchPhase.Playing)
            {
                if (matchManager.Phase.Value == MatchPhase.Finished &&
                    flagNetwork.State.Value != FlagState.AtCenter)
                {
                    ServerResetToCentre();
                }

                return;
            }

            var now = NetworkManager.ServerTime.Time;
            switch (flagNetwork.State.Value)
            {
                case FlagState.AtCenter:
                    if (now >= _nextPickupCheck)
                    {
                        _nextPickupCheck = now + 0.1;
                        TryPickup(now);
                    }

                    break;

                case FlagState.Dropped:
                    if (now >= flagNetwork.ReturnAtServerTime.Value)
                    {
                        BeginReturn(now);
                    }
                    else if (now >= _nextPickupCheck)
                    {
                        _nextPickupCheck = now + 0.1;
                        TryPickup(now);
                    }

                    break;

                case FlagState.Carried:
                    UpdateCarried();
                    break;

                case FlagState.Returning:
                    UpdateReturning(now);
                    break;
            }
        }

        private void TryPickup(double now)
        {
            if (now < _pickupLockoutEnd)
            {
                return;
            }

            PlayerNetwork best = null;
            var bestDistance = pickupRadius * pickupRadius;
            var players = PlayerRegistry.GetPlayers();

            for (var index = 0; index < players.Length; index++)
            {
                var player = players[index];
                if (player == null || !player.IsSpawned || !player.ArenaReady.Value ||
                    player.Team.Value == TeamId.None)
                {
                    continue;
                }

                var stun = player.GetComponent<PlayerStun>();
                if (stun != null && stun.IsStunned.Value)
                {
                    continue;
                }

                var delta = player.transform.position - transform.position;
                delta.y = 0f;
                var distance = delta.sqrMagnitude;
                if (distance > bestDistance)
                {
                    continue;
                }

                best = player;
                bestDistance = distance;
            }

            if (best != null)
            {
                Pickup(best);
            }
        }

        private void Pickup(PlayerNetwork carrier)
        {
            _carrier = carrier;
            flagNetwork.State.Value = FlagState.Carried;
            flagNetwork.CarrierClientId.Value = carrier.OwnerClientId;
            flagNetwork.CarrierTeam.Value = carrier.Team.Value;
            flagNetwork.ReturnAtServerTime.Value = -1d;
            _lastCarrierPosition = carrier.transform.position;
            FollowCarrier(carrier);

            flagNetwork.PlayFlagEventRpc(FlagEvent.PickedUp, carrier.Team.Value, carrier.OwnerClientId);
            Debug.Log("[FlagController] Client " + carrier.OwnerClientId + " (" + carrier.Team.Value +
                      ") picked up the flag.");
        }

        private void UpdateCarried()
        {
            var now = NetworkManager.ServerTime.Time;
            if (_carrier == null || !_carrier.IsSpawned)
            {
                _carrier = null;
                Drop(_lastCarrierPosition, now, "carrier disconnected or despawned");
                return;
            }

            var carrier = _carrier;
            var stun = carrier.GetComponent<PlayerStun>();
            if (stun != null && stun.IsStunned.Value)
            {
                Drop(carrier.transform.position, now, "carrier stunned");
                return;
            }

            if (IsInOwnBase(carrier))
            {
                Capture(carrier);
                return;
            }

            _lastCarrierPosition = carrier.transform.position;
            FollowCarrier(carrier);
        }

        private void Capture(PlayerNetwork carrier)
        {
            var team = carrier.Team.Value;
            if (matchManager != null)
            {
                matchManager.ServerAddCapture(team);
            }
            else
            {
                Debug.LogWarning("[FlagController] Capture without MatchManager; score not updated.");
            }

            flagNetwork.PlayFlagEventRpc(FlagEvent.Captured, team, carrier.OwnerClientId);
            Debug.Log("[FlagController] Team " + team + " captured the flag.");
            ResetToCentre();
        }

        public void Drop(Vector3 carrierPosition, double now, string reason)
        {
            if (!IsServer || flagNetwork.State.Value != FlagState.Carried)
            {
                return;
            }

            var carrierId = flagNetwork.CarrierClientId.Value;
            var team = flagNetwork.CarrierTeam.Value;
            LastDropReason = reason;
            _carrier = null;

            flagNetwork.State.Value = FlagState.Dropped;
            flagNetwork.CarrierClientId.Value = ulong.MaxValue;
            flagNetwork.ReturnAtServerTime.Value = now + GameConstants.FlagReturnSeconds;
            _pickupLockoutEnd = now + GameConstants.FlagDropLockoutSeconds;

            transform.SetPositionAndRotation(
                new Vector3(carrierPosition.x, droppedHeight, carrierPosition.z),
                Quaternion.Euler(droppedTilt, transform.eulerAngles.y, 0f));

            flagNetwork.PlayFlagEventRpc(FlagEvent.Dropped, team, carrierId);
            Debug.Log("[FlagController] Flag dropped by client " + carrierId + " (" + reason +
                      "); return in " + GameConstants.FlagReturnSeconds + " s at " + transform.position + ".");
        }

        private void BeginReturn(double now)
        {
            if (flagNetwork.State.Value != FlagState.Dropped)
            {
                return;
            }

            flagNetwork.ReturnAtServerTime.Value = -1d;
            flagNetwork.CarrierClientId.Value = ulong.MaxValue;
            _carrier = null;
            _returnStartTime = now;
            _returnStartPosition = transform.position;
            _returnStartRotation = transform.rotation;
            flagNetwork.State.Value = FlagState.Returning;
            Debug.Log("[FlagController] Dropped flag is returning to the centre.");
        }

        private void UpdateReturning(double now)
        {
            var duration = Mathf.Max(0.01f, returnTransitionSeconds);
            var progress = Mathf.Clamp01((float)((now - _returnStartTime) / duration));
            transform.SetPositionAndRotation(
                Vector3.Lerp(_returnStartPosition, _centerPosition, progress),
                Quaternion.Slerp(_returnStartRotation, _centerRotation, progress));

            if (progress < 1f)
            {
                return;
            }

            flagNetwork.State.Value = FlagState.AtCenter;
            flagNetwork.CarrierClientId.Value = ulong.MaxValue;
            flagNetwork.CarrierTeam.Value = TeamId.None;
            flagNetwork.ReturnAtServerTime.Value = -1d;
            _carrier = null;
            transform.SetPositionAndRotation(_centerPosition, _centerRotation);
            flagNetwork.PlayFlagEventRpc(FlagEvent.Returned, TeamId.None, 0);
            Debug.Log("[FlagController] Flag returned to the centre.");
        }

        private void ResetToCentre()
        {
            _carrier = null;
            flagNetwork.State.Value = FlagState.AtCenter;
            flagNetwork.CarrierClientId.Value = ulong.MaxValue;
            flagNetwork.CarrierTeam.Value = TeamId.None;
            flagNetwork.ReturnAtServerTime.Value = -1d;
            transform.SetPositionAndRotation(_centerPosition, _centerRotation);
        }

        public void ServerResetToCentre()
        {
            if (!IsServer || !IsSpawned || flagNetwork == null)
            {
                return;
            }

            LastDropReason = "round reset";
            ResetToCentre();
            Debug.Log("[FlagController] Flag reset to the centre for the next round.");
        }

        private bool IsInOwnBase(PlayerNetwork carrier)
        {
            if (captureZones == null)
            {
                return false;
            }

            for (var index = 0; index < captureZones.Length; index++)
            {
                var zone = captureZones[index];
                if (zone != null && zone.team == carrier.Team.Value && zone.Contains(carrier.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        private void FollowCarrier(PlayerNetwork carrier)
        {
            var anchor = carrier.transform.Find("FlagAnchor");
            var position = anchor != null
                ? anchor.position
                : carrier.transform.position + Vector3.up * 1.9f;
            transform.SetPositionAndRotation(position + carriedOffset, carrier.transform.rotation);
        }
    }
}
