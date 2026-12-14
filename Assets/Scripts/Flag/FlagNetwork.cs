using System;
using FinalProject.Core;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Flag
{
    public sealed class FlagNetwork : NetworkBehaviour
    {
        public static FlagNetwork Instance { get; private set; }

        public static event Action<FlagEvent, TeamId, ulong> EventReceived;

        public NetworkVariable<FlagState> State = new NetworkVariable<FlagState>(
            FlagState.AtCenter, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<ulong> CarrierClientId = new NetworkVariable<ulong>(
            ulong.MaxValue, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<TeamId> CarrierTeam = new NetworkVariable<TeamId>(
            TeamId.None, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<double> ReturnAtServerTime = new NetworkVariable<double>(
            -1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public bool IsCarriedBy(ulong clientId)
        {
            return State.Value == FlagState.Carried && CarrierClientId.Value == clientId;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Debug.Log("[FlagNetwork] Flag spawned.");
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        public void PlayFlagEventRpc(FlagEvent flagEvent, TeamId team, ulong carrierClientId)
        {
            Debug.Log("[FlagNetwork] Event " + flagEvent + " team=" + team + " carrier=" + carrierClientId + ".");
            EventReceived?.Invoke(flagEvent, team, carrierClientId);
        }
    }
}
