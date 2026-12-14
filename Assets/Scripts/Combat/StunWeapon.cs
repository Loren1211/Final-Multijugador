using System;
using FinalProject.Core;
using FinalProject.Game;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Combat
{
    public sealed class StunWeapon : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerNetwork playerNetwork;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerStun playerStun;
        [SerializeField] private PlayerCamera playerCamera;
        [SerializeField] private Material tracerMaterial;

        private double _nextShotServerTime;

        public static event Action<bool> ShotResolved;

        public int AcceptedShots { get; private set; }
        public int ConfirmedHits { get; private set; }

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

            if (playerStun == null)
            {
                playerStun = GetComponent<PlayerStun>();
            }

            if (playerCamera == null)
            {
                playerCamera = GetComponent<PlayerCamera>();
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner || inputReader == null)
            {
                return;
            }

            if (inputReader.ConsumeFire())
            {
                TryFire();
            }
        }

        public void TryFire()
        {
            if (!IsSpawned || !IsOwner)
            {
                return;
            }

            if (MatchManager.Instance == null || MatchManager.Instance.Phase.Value != MatchPhase.Playing)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Arena)
            {
                return;
            }

            if (playerStun != null && playerStun.IsStunned.Value)
            {
                return;
            }

            var chest = transform.position + Vector3.up * GameConstants.StunChestHeight;
            var direction = playerCamera != null ? playerCamera.AimDirection : transform.forward;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            direction.Normalize();

            StunTracer.Draw(chest, chest + direction * GameConstants.StunRange,
                new Color(1f, 0.85f, 0.2f, 0.85f), 0.08f, tracerMaterial);

            FireStunRpc(chest, direction);
        }

        public void SendTestShot(Vector3 origin, Vector3 direction)
        {
            if (!IsSpawned || !IsOwner)
            {
                return;
            }

            FireStunRpc(origin, direction);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireStunRpc(Vector3 origin, Vector3 direction)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Arena)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId + " rejected: not in Arena.");
                return;
            }

            if (MatchManager.Instance == null || MatchManager.Instance.Phase.Value != MatchPhase.Playing)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId +
                                 " rejected: round is not playing.");
                return;
            }

            if (playerStun == null || playerStun.IsStunned.Value)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId + " rejected: shooter is stunned.");
                return;
            }

            var serverTime = NetworkManager.ServerTime.Time;
            if (serverTime < _nextShotServerTime)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId + " rejected: cooldown (" +
                                 (_nextShotServerTime - serverTime).ToString("F2") + " s).");
                return;
            }

            if (direction.sqrMagnitude < 0.81f || direction.sqrMagnitude > 1.21f)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId +
                                 " rejected: direction is not unit length.");
                return;
            }

            var aim = direction.normalized;
            var chest = transform.position + Vector3.up * GameConstants.StunChestHeight;
            var originError = Vector3.Distance(origin, chest);
            if (originError > GameConstants.StunOriginTolerance)
            {
                Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId + " rejected: origin " +
                                 originError.ToString("F2") + " m away from the player.");
                return;
            }

            _nextShotServerTime = serverTime + GameConstants.StunCooldownSeconds;
            AcceptedShots++;

            var from = chest;
            var end = from + aim * GameConstants.StunRange;
            var hitEnemy = false;
            ulong targetClientId = 0;

            var hits = Physics.SphereCastAll(from, GameConstants.StunHitRadius, aim, GameConstants.StunRange,
                ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null)
                {
                    continue;
                }

                var hitPlayer = hit.collider.GetComponentInParent<PlayerNetwork>();
                if (hitPlayer == null)
                {
                    end = hit.point;
                    Debug.Log("[StunWeapon] Shot from client " + OwnerClientId + " blocked by " +
                              hit.collider.name + ".");
                    break;
                }

                if (hitPlayer == playerNetwork)
                {
                    continue;
                }

                end = hit.point;
                if (hitPlayer.Team.Value == playerNetwork.Team.Value)
                {
                    Debug.LogWarning("[StunWeapon] Shot from client " + OwnerClientId +
                                     " rejected: client " + hitPlayer.OwnerClientId + " is a teammate.");
                    break;
                }

                hitEnemy = true;
                targetClientId = hitPlayer.OwnerClientId;
                var targetStun = hitPlayer.GetComponent<PlayerStun>();
                if (targetStun != null)
                {
                    targetStun.ServerApplyStun();
                }

                ConfirmedHits++;
                Debug.Log("[StunWeapon] Client " + OwnerClientId + " stunned client " + targetClientId + ".");
                break;
            }

            StunEffectRpc(from, end, hitEnemy, OwnerClientId, targetClientId);

            if (!hitEnemy)
            {
                Debug.Log("[StunWeapon] Shot from client " + OwnerClientId + " missed (no target within " +
                          GameConstants.StunRange + " m).");
            }
        }

        [Rpc(SendTo.Everyone)]
        private void StunEffectRpc(Vector3 from, Vector3 to, bool hit, ulong shooterClientId, ulong targetClientId)
        {
            var color = hit ? new Color(1f, 0.2f, 0.2f, 0.9f) : new Color(1f, 0.85f, 0.2f, 0.6f);
            StunTracer.Draw(from, to, color, 0.18f, tracerMaterial);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == shooterClientId)
            {
                ShotResolved?.Invoke(hit);
            }

            if (hit)
            {
                Debug.Log("[StunWeapon] Confirmed: client " + shooterClientId + " hit client " +
                          targetClientId + ".");
            }
        }
    }
}
