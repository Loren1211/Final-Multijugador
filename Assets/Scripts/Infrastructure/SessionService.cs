using System;
using System.Threading.Tasks;
using FinalProject.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace FinalProject.Infrastructure
{
    public sealed class SessionService
    {
        public static SessionService Instance { get; } = new SessionService();

        public ISession CurrentSession { get; private set; }
        public bool IsJoinable { get; private set; }
        public bool IsBusy { get; private set; }

        public bool IsHost => CurrentSession != null && CurrentSession.IsHost;
        public string JoinCode => CurrentSession != null ? CurrentSession.Code : string.Empty;
        public int PlayerCount => CurrentSession != null ? CurrentSession.Players.Count : 0;

        public event Action Changed;

        public event Action<string> StatusChanged;

        public async Task<IHostSession> CreateHostSessionAsync(string displayName)
        {
            if (CurrentSession != null)
            {
                throw new InvalidOperationException("There is already an active session.");
            }

            SetBusy(true);
            try
            {
                var options = new SessionOptions
                {
                    Name = displayName + " - Captura 2v2",
                    MaxPlayers = GameConstants.MaxPlayers,
                    IsPrivate = true,
                    IsLocked = true
                };
                options.PlayerProperties["displayName"] =
                    new PlayerProperty(displayName, VisibilityPropertyOptions.Member);

                Report("Creando sala...");
                var hostSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                Attach(hostSession);
                CurrentSession = hostSession;
                IsJoinable = false;
                Report("Sala creada. Código: " + hostSession.Code);
                return hostSession;
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task StartRelayAsync()
        {
            if (CurrentSession == null || !CurrentSession.IsHost)
            {
                throw new InvalidOperationException("Only the host can start Relay.");
            }

            SetBusy(true);
            try
            {
                Report("Iniciando Relay...");
                var hostSession = CurrentSession.AsHost();
                await hostSession.Network.StartRelayNetworkAsync(RelayNetworkOptions.Default);
                Report("Relay iniciado. Red: " + hostSession.Network.State);
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task UnlockAsync()
        {
            if (CurrentSession == null || !CurrentSession.IsHost)
            {
                throw new InvalidOperationException("Only the host can unlock the session.");
            }

            SetBusy(true);
            try
            {
                var hostSession = CurrentSession.AsHost();
                hostSession.IsLocked = false;
                await hostSession.SavePropertiesAsync();
                IsJoinable = true;
                Report("Sala abierta. Código para unirse: " + hostSession.Code);
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task LockAsync()
        {
            if (CurrentSession == null || !CurrentSession.IsHost)
            {
                throw new InvalidOperationException("Only the host can lock the session.");
            }

            SetBusy(true);
            try
            {
                var hostSession = CurrentSession.AsHost();
                hostSession.IsLocked = true;
                await hostSession.SavePropertiesAsync();
                IsJoinable = false;
                Report("Sala bloqueada para la partida.");
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task<ISession> JoinByCodeAsync(string joinCode, string displayName)
        {
            if (CurrentSession != null)
            {
                throw new InvalidOperationException("There is already an active session.");
            }

            SetBusy(true);
            try
            {
                var options = new JoinSessionOptions();
                options.PlayerProperties["displayName"] =
                    new PlayerProperty(displayName, VisibilityPropertyOptions.Member);

                Report("Uniéndose a la sala " + joinCode + "...");
                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode, options);
                Attach(session);
                CurrentSession = session;
                IsJoinable = true;
                Report("Conectado a la sala " + session.Code + ".");
                return session;
            }
            finally
            {
                SetBusy(false);
            }
        }

        public async Task LeaveAsync()
        {
            var session = CurrentSession;
            if (session == null)
            {
                return;
            }

            SetBusy(true);
            Detach(session);
            CurrentSession = null;
            IsJoinable = false;

            try
            {
                if (session.IsHost)
                {
                    Report("Eliminando sala...");
                    try
                    {
                        await session.AsHost().DeleteAsync();
                    }
                    catch (Exception deleteException)
                    {
                        Debug.LogWarning("[SessionService] DeleteAsync failed: " + deleteException.Message);
                    }
                }
                else
                {
                    Report("Saliendo de la sala...");
                    await session.LeaveAsync();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SessionService] Leave failed: " + exception.Message);
            }
            finally
            {
                SetBusy(false);
                Report("Sesión cerrada.");
                RaiseChanged();
            }
        }

        private void Attach(ISession session)
        {
            session.Changed += OnSessionChanged;
            session.PlayerJoined += OnPlayerJoined;
            session.PlayerHasLeft += OnPlayerHasLeft;
            session.Deleted += OnSessionDeleted;
        }

        private void Detach(ISession session)
        {
            session.Changed -= OnSessionChanged;
            session.PlayerJoined -= OnPlayerJoined;
            session.PlayerHasLeft -= OnPlayerHasLeft;
            session.Deleted -= OnSessionDeleted;
        }

        private void OnSessionChanged()
        {
            RaiseChanged();
        }

        private void OnPlayerJoined(string playerId)
        {
            Debug.Log("[SessionService] Player joined session: " + playerId);
            RaiseChanged();
        }

        private void OnPlayerHasLeft(string playerId)
        {
            Debug.Log("[SessionService] Player left session: " + playerId);
            RaiseChanged();
        }

        private void OnSessionDeleted()
        {
            CurrentSession = null;
            IsJoinable = false;
            Report("La sesión fue cerrada.");
            RaiseChanged();
        }

        private void SetBusy(bool busy)
        {
            IsBusy = busy;
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }

        private void Report(string message)
        {
            Debug.Log("[SessionService] " + message);
            StatusChanged?.Invoke(message);
        }
    }
}
