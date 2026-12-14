using System;
using System.Linq;
using System.Threading.Tasks;
using FinalProject.Core;
using FinalProject.Infrastructure;
using FinalProject.Network;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Lobby
{
    [DisallowMultipleComponent]
    public sealed class LobbyManager : MonoBehaviour
    {
        public static LobbyManager Instance { get; private set; }

        public bool IsStarting { get; private set; }
        public string LastStatus { get; private set; } = string.Empty;

        public event Action Changed;
        public event Action<string> StatusChanged;

        public static bool IsServer =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleActiveSceneChanged(Scene previous, Scene current)
        {
            if (current.name != SceneNames.Lobby)
            {
                return;
            }

            IsStarting = false;
            LastStatus = string.Empty;
            RaiseChanged();
            Debug.Log("[LobbyManager] Lobby scene opened; start state reset.");
        }

        public int CountTeam(TeamId team)
        {
            return PlayerRegistry.GetPlayers().Count(player => player.Team.Value == team);
        }

        public int CountReady()
        {
            return PlayerRegistry.GetPlayers().Count(player => player.IsReady.Value);
        }

        public bool CanStart(out string reason)
        {
            if (!IsServer)
            {
                reason = "Solo el Host puede iniciar la partida.";
                return false;
            }

            if (IsStarting)
            {
                reason = "La partida ya está iniciando.";
                return false;
            }

            if (SceneManager.GetActiveScene().name != SceneNames.Lobby)
            {
                reason = "La partida solo se inicia desde el lobby.";
                return false;
            }

            var players = PlayerRegistry.GetPlayers();
            if (players.Length < GameConstants.MaxPlayers)
            {
                reason = "Faltan jugadores: " + players.Length + "/" + GameConstants.MaxPlayers + ".";
                return false;
            }

            var blue = CountTeam(TeamId.Blue);
            var red = CountTeam(TeamId.Red);
            if (blue != GameConstants.TeamSize || red != GameConstants.TeamSize)
            {
                reason = "Equipos incompletos: azul " + blue + "/2, rojo " + red + "/2.";
                return false;
            }

            if (players.Any(player => !player.IsReady.Value))
            {
                reason = "Faltan jugadores listos: " + CountReady() + "/" + players.Length + ".";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public async Task<bool> StartGameAsync()
        {
            if (!CanStart(out var reason))
            {
                Report(reason);
                return false;
            }

            IsStarting = true;
            RaiseChanged();

            try
            {
                Report("Bloqueando la sala e iniciando la partida...");
                await SessionService.Instance.LockAsync();

                var loaded = await NetworkSceneLoader.LoadSceneAsync(SceneNames.Arena);
                if (!loaded)
                {
                    Report("No se pudo cargar la arena. Se vuelve a abrir la sala.");
                    await SessionService.Instance.UnlockAsync();
                    IsStarting = false;
                    RaiseChanged();
                    return false;
                }

                Report("Arena cargada en las cuatro instancias.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Report("Error al iniciar: " + exception.Message);
                IsStarting = false;
                RaiseChanged();
                return false;
            }
        }

        private void Report(string message)
        {
            LastStatus = message;
            Debug.Log("[LobbyManager] " + message);
            StatusChanged?.Invoke(message);
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }
    }
}
