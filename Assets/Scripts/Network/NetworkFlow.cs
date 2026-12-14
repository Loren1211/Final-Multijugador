using System;
using System.Threading.Tasks;
using FinalProject.Core;
using FinalProject.Infrastructure;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Network
{
    public static class NetworkFlow
    {
        public static bool IsLeaving { get; private set; }

        public static async Task HostGameAsync(string displayName, Action<string> status)
        {
            await WaitForNetworkIdleAsync();

            status?.Invoke("Verificando autenticación...");
            await GameBootstrapper.Instance.EnsureAuthenticatedAsync();

            GameBootstrapper.Instance.PrepareConnectionPayload(displayName);

            status?.Invoke("Creando sala...");
            await SessionService.Instance.CreateHostSessionAsync(displayName);

            status?.Invoke("Iniciando Relay...");
            await SessionService.Instance.StartRelayAsync();

            status?.Invoke("Cargando lobby...");
            var loaded = await NetworkSceneLoader.LoadSceneAsync(SceneNames.Lobby);
            if (!loaded)
            {
                throw new InvalidOperationException("No se pudo cargar la escena Lobby.");
            }

            await SessionService.Instance.UnlockAsync();
        }

        public static async Task JoinGameAsync(string joinCode, string displayName, Action<string> status)
        {
            await WaitForNetworkIdleAsync();

            status?.Invoke("Verificando autenticación...");
            await GameBootstrapper.Instance.EnsureAuthenticatedAsync();

            GameBootstrapper.Instance.PrepareConnectionPayload(displayName);

            status?.Invoke("Uniéndose a la sala...");
            await SessionService.Instance.JoinByCodeAsync(joinCode.Trim(), displayName);

            status?.Invoke("Conectado. Lobby cargado.");
        }

        public static async Task LeaveGameAsync()
        {
            var wasHost = SessionService.Instance.IsHost;
            var networkManager = NetworkManager.Singleton;
            var activeScene = SceneManager.GetActiveScene().name;
            IsLeaving = true;

            try
            {
                try
                {
                    if (wasHost && networkManager != null && networkManager.IsServer &&
                        activeScene != SceneNames.MainMenu)
                    {
                        await NetworkSceneLoader.LoadSceneAsync(SceneNames.MainMenu);
                    }
                }
                finally
                {
                    await SessionService.Instance.LeaveAsync();

                    if (!wasHost && SceneManager.GetActiveScene().name != SceneNames.MainMenu)
                    {
                        SceneManager.LoadScene(SceneNames.MainMenu, LoadSceneMode.Single);
                    }
                }
            }
            finally
            {
                IsLeaving = false;
            }
        }

        private static async Task WaitForNetworkIdleAsync(float timeoutSeconds = 10f)
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                return;
            }

            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (networkManager != null && networkManager.IsListening &&
                   Time.realtimeSinceStartup < deadline)
            {
                await Task.Delay(100);
            }

            if (networkManager != null && networkManager.IsListening)
            {
                Debug.LogWarning("[NetworkFlow] NetworkManager is still listening after waiting " +
                                 timeoutSeconds + "s.");
            }
        }
    }
}
