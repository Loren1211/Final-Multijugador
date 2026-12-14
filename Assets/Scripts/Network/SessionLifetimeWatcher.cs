using System;
using System.Threading.Tasks;
using FinalProject.Core;
using FinalProject.Infrastructure;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Network
{
    public sealed class SessionLifetimeWatcher : MonoBehaviour
    {
        public static string PendingMessage { get; private set; }

        private bool _handling;

        public static string ConsumePendingMessage()
        {
            var message = PendingMessage;
            PendingMessage = null;
            return message;
        }

        private void Start()
        {
            Subscribe();
        }

        private void OnDestroy()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                return;
            }

            networkManager.OnClientDisconnectCallback -= HandleClientDisconnect;
            networkManager.OnTransportFailure -= HandleTransportFailure;
        }

        private void Subscribe()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                Debug.LogWarning("[SessionLifetimeWatcher] NetworkManager not available.");
                return;
            }

            networkManager.OnClientDisconnectCallback += HandleClientDisconnect;
            networkManager.OnTransportFailure += HandleTransportFailure;
        }

        private void HandleClientDisconnect(ulong clientId)
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null || networkManager.IsServer)
            {
                return;
            }

            HandleUnexpectedDisconnect();
        }

        private void HandleTransportFailure()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null || networkManager.IsServer)
            {
                return;
            }

            HandleUnexpectedDisconnect();
        }

        private void HandleUnexpectedDisconnect()
        {
            if (NetworkFlow.IsLeaving || _handling)
            {
                return;
            }

            if (SceneManager.GetActiveScene().name == SceneNames.MainMenu)
            {
                return;
            }

            _handling = true;
            PendingMessage = "Se perdió la conexión con la sala. Volviste al menú.";
            Debug.Log("[SessionLifetimeWatcher] Unexpected disconnect. Returning to MainMenu.");
            _ = ReturnToMenuAsync();
        }

        private async Task ReturnToMenuAsync()
        {
            try
            {
                if (SessionService.Instance.CurrentSession != null)
                {
                    await SessionService.Instance.LeaveAsync();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SessionLifetimeWatcher] Session cleanup failed: " + exception.Message);
            }

            if (SceneManager.GetActiveScene().name != SceneNames.MainMenu)
            {
                SceneManager.LoadScene(SceneNames.MainMenu, LoadSceneMode.Single);
            }

            await Task.Delay(2000);
            _handling = false;
        }
    }
}
