using System;
using System.Linq;
using FinalProject.Core;
using FinalProject.Lobby;
using FinalProject.Network;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Player
{
    public sealed class PlayerNetwork : NetworkBehaviour
    {
        [SerializeField] private Renderer visualRenderer;
        [SerializeField] private Material blueMaterial;
        [SerializeField] private Material redMaterial;

        public NetworkVariable<FixedString64Bytes> DisplayName = new NetworkVariable<FixedString64Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<TeamId> Team = new NetworkVariable<TeamId>(
            TeamId.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> IsReady = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> LastProcessedTick = new NetworkVariable<int>(
            -1, NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> ArenaReady = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            DisplayName.OnValueChanged += HandleDisplayNameChanged;
            Team.OnValueChanged += HandleTeamChanged;
            IsReady.OnValueChanged += HandleReadyChanged;

            if (IsServer)
            {
                var approval = ConnectionApprovalService.Instance;
                var name = approval != null ? approval.GetDisplayName(OwnerClientId) : "Jugador " + OwnerClientId;
                DisplayName.Value = name;
                Debug.Log("[PlayerNetwork] Spawned player " + OwnerClientId + " as '" + name + "'.");
            }

            ApplyTeamVisual(Team.Value);
            PlayerRegistry.NotifyChanged();
        }

        public override void OnNetworkDespawn()
        {
            DisplayName.OnValueChanged -= HandleDisplayNameChanged;
            Team.OnValueChanged -= HandleTeamChanged;
            IsReady.OnValueChanged -= HandleReadyChanged;
            PlayerRegistry.NotifyChanged();
        }

        [ServerRpc]
        public void RequestTeamServerRpc(TeamId requestedTeam)
        {
            if (!IsServer || LobbyManager.Instance == null || LobbyManager.Instance.IsStarting)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Lobby)
            {
                return;
            }

            var targetTeam = requestedTeam;
            if (targetTeam == TeamId.None)
            {
                var blue = LobbyManager.Instance.CountTeam(TeamId.Blue);
                var red = LobbyManager.Instance.CountTeam(TeamId.Red);
                if (blue <= red && blue < GameConstants.TeamSize)
                {
                    targetTeam = TeamId.Blue;
                }
                else if (red < GameConstants.TeamSize)
                {
                    targetTeam = TeamId.Red;
                }
                else if (blue < GameConstants.TeamSize)
                {
                    targetTeam = TeamId.Blue;
                }
                else
                {
                    Debug.LogWarning("[PlayerNetwork] Auto-balance rejected: both teams are full.");
                    return;
                }
            }

            if (LobbyManager.Instance.CountTeam(targetTeam) >= GameConstants.TeamSize &&
                Team.Value != targetTeam)
            {
                Debug.LogWarning("[PlayerNetwork] Team " + targetTeam + " is full. Request rejected.");
                return;
            }

            if (Team.Value == targetTeam)
            {
                return;
            }

            Team.Value = targetTeam;
            IsReady.Value = false;
            Debug.Log("[PlayerNetwork] Client " + OwnerClientId + " joined team " + targetTeam + ".");
        }

        [ServerRpc]
        public void SetReadyServerRpc(bool ready)
        {
            if (!IsServer)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Lobby)
            {
                Debug.LogWarning("[PlayerNetwork] Ready request from client " + OwnerClientId +
                                 " rejected outside the lobby.");
                return;
            }

            if (LobbyManager.Instance == null || LobbyManager.Instance.IsStarting)
            {
                return;
            }

            if (Team.Value == TeamId.None)
            {
                return;
            }

            IsReady.Value = ready;
        }

        public void ServerSetTeam(TeamId team)
        {
            if (!IsServer)
            {
                return;
            }

            Team.Value = team;
            IsReady.Value = false;
        }

        private void HandleDisplayNameChanged(FixedString64Bytes previous, FixedString64Bytes current)
        {
            PlayerRegistry.NotifyChanged();
        }

        private void HandleTeamChanged(TeamId previous, TeamId current)
        {
            ApplyTeamVisual(current);
            PlayerRegistry.NotifyChanged();
        }

        private void HandleReadyChanged(bool previous, bool current)
        {
            PlayerRegistry.NotifyChanged();
        }

        private void ApplyTeamVisual(TeamId team)
        {
            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<Renderer>();
            }

            if (visualRenderer == null)
            {
                return;
            }

            if (team == TeamId.Blue && blueMaterial != null)
            {
                visualRenderer.sharedMaterial = blueMaterial;
            }
            else if (team == TeamId.Red && redMaterial != null)
            {
                visualRenderer.sharedMaterial = redMaterial;
            }
        }
    }

    public static class PlayerRegistry
    {
        public static event Action Changed;

        private static PlayerNetwork[] s_CachedPlayers = Array.Empty<PlayerNetwork>();
        private static bool s_CacheDirty = true;

        public static PlayerNetwork[] GetPlayers()
        {
            if (s_CacheDirty)
            {
                RebuildCache();
            }

            return s_CachedPlayers;
        }

        public static PlayerNetwork GetLocalPlayer()
        {
            var players = GetPlayers();
            for (var index = 0; index < players.Length; index++)
            {
                if (players[index] != null && players[index].IsOwner)
                {
                    return players[index];
                }
            }

            return null;
        }

        public static void NotifyChanged()
        {
            s_CacheDirty = true;
            Changed?.Invoke();
        }

        private static void RebuildCache()
        {
            s_CachedPlayers = UnityEngine.Object
                .FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None)
                .OrderBy(player => player.OwnerClientId)
                .ToArray();
            s_CacheDirty = false;
        }
    }
}
