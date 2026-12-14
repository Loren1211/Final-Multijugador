using System.Collections.Generic;
using System.Text;
using FinalProject.Core;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Network
{
    [DisallowMultipleComponent]
    public sealed class ConnectionApprovalService : MonoBehaviour
    {
        public static ConnectionApprovalService Instance { get; private set; }

        private readonly Dictionary<ulong, string> _displayNames = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> _playerIds = new Dictionary<ulong, string>();
        private readonly HashSet<string> _usedNames = new HashSet<string>();
        private NetworkManager _networkManager;

        public IReadOnlyDictionary<ulong, string> DisplayNames => _displayNames;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _networkManager = GetComponent<NetworkManager>();
            if (_networkManager == null)
            {
                _networkManager = NetworkManager.Singleton;
            }

            if (_networkManager != null)
            {
                _networkManager.ConnectionApprovalCallback = HandleConnectionApproval;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleConnectionApproval(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            var isLocalHost = request.ClientNetworkId == NetworkManager.ServerClientId;

            if (!isLocalHost &&
                _networkManager != null &&
                _networkManager.ConnectedClientsIds.Count >= GameConstants.MaxPlayers)
            {
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "La sala está llena (4/4).";
                Debug.LogWarning("[ConnectionApproval] Rejected client " + request.ClientNetworkId + ": room full.");
                return;
            }

            var payload = ConnectionPayload.FromBytes(request.Payload);
            if (payload != null && payload.protocolVersion != ConnectionPayload.CurrentVersion)
            {
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "Versión del cliente incompatible.";
                Debug.LogWarning("[ConnectionApproval] Rejected client " + request.ClientNetworkId +
                                 ": protocol " + payload.protocolVersion);
                return;
            }

            var displayName = payload != null ? SanitizeName(payload.displayName) : string.Empty;
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = "Jugador " + request.ClientNetworkId;
            }

            displayName = MakeUnique(displayName);
            _displayNames[request.ClientNetworkId] = displayName;
            _playerIds[request.ClientNetworkId] = payload != null ? payload.playerId : string.Empty;
            _usedNames.Add(displayName);

            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = new Vector3(0f, -100f, 0f);

            Debug.Log("[ConnectionApproval] Approved client " + request.ClientNetworkId + " as '" + displayName + "'.");
        }

        public string GetDisplayName(ulong clientId)
        {
            return _displayNames.TryGetValue(clientId, out var displayName)
                ? displayName
                : "Jugador " + clientId;
        }

        public string GetPlayerId(ulong clientId)
        {
            return _playerIds.TryGetValue(clientId, out var playerId) ? playerId : string.Empty;
        }

        private string MakeUnique(string displayName)
        {
            if (!_usedNames.Contains(displayName))
            {
                return displayName;
            }

            for (var suffix = 2; suffix < 100; suffix++)
            {
                var candidate = displayName + " (" + suffix + ")";
                if (!_usedNames.Contains(candidate))
                {
                    return candidate;
                }
            }

            return displayName + " " + _usedNames.Count;
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(20);
            foreach (var character in raw.Trim())
            {
                if (char.IsControl(character))
                {
                    continue;
                }

                builder.Append(character);
                if (builder.Length == 20)
                {
                    break;
                }
            }

            return builder.ToString().Trim();
        }
    }
}
