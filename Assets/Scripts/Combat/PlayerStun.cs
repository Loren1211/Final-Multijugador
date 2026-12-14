using FinalProject.Core;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Combat
{
    public sealed class PlayerStun : NetworkBehaviour
    {
        public NetworkVariable<bool> IsStunned = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<double> StunEndServerTime = new NetworkVariable<double>(
            -1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public float RemainingSeconds
        {
            get
            {
                if (!IsStunned.Value)
                {
                    return 0f;
                }

                var networkManager = NetworkManager.Singleton;
                if (networkManager == null)
                {
                    return 0f;
                }

                return Mathf.Max(0f, (float)(StunEndServerTime.Value - networkManager.ServerTime.Time));
            }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || !IsStunned.Value)
            {
                return;
            }

            if (NetworkManager.ServerTime.Time >= StunEndServerTime.Value)
            {
                IsStunned.Value = false;
                StunEndServerTime.Value = -1d;
                Debug.Log("[PlayerStun] Stun ended for client " + OwnerClientId + ".");
            }
        }

        public void ServerApplyStun()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            IsStunned.Value = true;
            StunEndServerTime.Value = NetworkManager.ServerTime.Time + GameConstants.StunDurationSeconds;
            Debug.Log("[PlayerStun] Client " + OwnerClientId + " stunned for " +
                      GameConstants.StunDurationSeconds.ToString("F1") + " s.");
        }
    }
}
