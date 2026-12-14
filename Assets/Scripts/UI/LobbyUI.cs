using System;
using System.Linq;
using System.Threading.Tasks;
using FinalProject.Core;
using FinalProject.Infrastructure;
using FinalProject.Lobby;
using FinalProject.Network;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.UI
{
    public sealed class LobbyUI : MonoBehaviour
    {
        private Text _codeText;
        private Text _statusText;
        private Text[] _slots = Array.Empty<Text>();
        private Button _blueButton;
        private Button _redButton;
        private Button _autoButton;
        private Button _readyButton;
        private Button _startButton;
        private Button _leaveButton;
        private bool _leaving;

        private void Start()
        {
            var panel = transform.Find("Panel");
            _codeText = FindText(panel, "CodeText");
            _statusText = FindText(panel, "StatusText");
            _slots = new[]
            {
                FindText(panel, "Slot1"),
                FindText(panel, "Slot2"),
                FindText(panel, "Slot3"),
                FindText(panel, "Slot4")
            };
            _blueButton = FindButton(panel, "BlueButton");
            _redButton = FindButton(panel, "RedButton");
            _autoButton = FindButton(panel, "AutoButton");
            _readyButton = FindButton(panel, "ReadyButton");
            _startButton = FindButton(panel, "StartButton");
            _leaveButton = FindButton(panel, "LeaveButton");

            Wire(_blueButton, OnBlueClicked);
            Wire(_redButton, OnRedClicked);
            Wire(_autoButton, OnAutoClicked);
            Wire(_readyButton, OnReadyClicked);
            Wire(_startButton, OnStartClicked);
            Wire(_leaveButton, OnLeaveClicked);

            SessionService.Instance.Changed += Refresh;
            SessionService.Instance.StatusChanged += SetStatus;
            PlayerRegistry.Changed += Refresh;

            if (LobbyManager.Instance != null)
            {
                LobbyManager.Instance.Changed += Refresh;
                LobbyManager.Instance.StatusChanged += SetStatus;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            SessionService.Instance.Changed -= Refresh;
            SessionService.Instance.StatusChanged -= SetStatus;
            PlayerRegistry.Changed -= Refresh;

            if (LobbyManager.Instance != null)
            {
                LobbyManager.Instance.Changed -= Refresh;
                LobbyManager.Instance.StatusChanged -= SetStatus;
            }
        }

        private void OnBlueClicked()
        {
            RequestTeam(TeamId.Blue);
        }

        private void OnRedClicked()
        {
            RequestTeam(TeamId.Red);
        }

        private void OnAutoClicked()
        {
            RequestTeam(TeamId.None);
        }

        private void OnReadyClicked()
        {
            var local = PlayerRegistry.GetLocalPlayer();
            if (local == null || local.Team.Value == TeamId.None)
            {
                SetStatus("Elegí un equipo antes de marcarte listo.");
                return;
            }

            local.SetReadyServerRpc(!local.IsReady.Value);
        }

        private void OnStartClicked()
        {
            if (LobbyManager.Instance == null)
            {
                return;
            }

            _ = StartMatchAsync();
        }

        private void OnLeaveClicked()
        {
            _ = LeaveAsync();
        }

        private static void RequestTeam(TeamId team)
        {
            var local = PlayerRegistry.GetLocalPlayer();
            if (local == null)
            {
                return;
            }

            local.RequestTeamServerRpc(team);
        }

        private async Task StartMatchAsync()
        {
            if (LobbyManager.Instance == null || LobbyManager.Instance.IsStarting)
            {
                return;
            }

            SetStatus("Iniciando partida...");
            var started = await LobbyManager.Instance.StartGameAsync();
            if (!started)
            {
                SetStatus(LobbyManager.Instance.LastStatus);
            }
        }

        private async Task LeaveAsync()
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            SetInteractable(_leaveButton, false);
            SetStatus("Saliendo de la sala...");

            try
            {
                await NetworkFlow.LeaveGameAsync();
            }
            catch (Exception exception)
            {
                Debug.LogError("[LobbyUI] Leave failed: " + exception);
                SetStatus("No se pudo salir: " + exception.Message);
                _leaving = false;
                SetInteractable(_leaveButton, true);
            }
        }

        private void Refresh()
        {
            var session = SessionService.Instance;
            var sessionExists = session.CurrentSession != null;
            var lobby = LobbyManager.Instance;
            var isStarting = lobby != null && lobby.IsStarting;
            var players = PlayerRegistry.GetPlayers();
            var local = PlayerRegistry.GetLocalPlayer();
            var blueCount = players.Count(player => player.Team.Value == TeamId.Blue);
            var redCount = players.Count(player => player.Team.Value == TeamId.Red);
            var readyCount = players.Count(player => player.IsReady.Value);

            if (_codeText != null)
            {
                if (!sessionExists)
                {
                    _codeText.text = "Código de sala: ------";
                }
                else if (session.IsHost && !session.IsJoinable && !isStarting)
                {
                    _codeText.text = "Código de sala: preparando...";
                }
                else
                {
                    _codeText.text = "Código de sala: " + session.JoinCode;
                }
            }

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == null)
                {
                    continue;
                }

                if (index < players.Length)
                {
                    var player = players[index];
                    var isHost = player.OwnerClientId == NetworkManager.ServerClientId;
                    var team = TeamName(player.Team.Value);
                    var ready = player.IsReady.Value ? "  ·  LISTO" : string.Empty;
                    _slots[index].text = (index + 1) + ". " + player.DisplayName.Value +
                                         "  ·  " + team + ready +
                                         (isHost ? "  (Host)" : string.Empty);
                    _slots[index].color = TeamColor(player.Team.Value);
                }
                else
                {
                    _slots[index].text = (index + 1) + ". Esperando jugador...";
                    _slots[index].color = new Color(0.55f, 0.6f, 0.68f);
                }
            }

            if (_statusText != null)
            {
                if (!sessionExists)
                {
                    _statusText.text = "Sin sesión activa.";
                }
                else if (isStarting)
                {
                    _statusText.text = lobby.LastStatus;
                }
                else
                {
                    var summary = "Jugadores " + players.Length + "/" + GameConstants.MaxPlayers +
                                  "  ·  Azul " + blueCount + "/" + GameConstants.TeamSize +
                                  "  ·  Rojo " + redCount + "/" + GameConstants.TeamSize +
                                  "  ·  Listos " + readyCount + "/" + players.Length;
                    string hint;
                    if (session.IsHost)
                    {
                        var reason = "Lobby no disponible.";
                        if (lobby != null && lobby.CanStart(out reason))
                        {
                            hint = "Todo listo. Presioná Iniciar partida.";
                        }
                        else
                        {
                            hint = reason;
                        }
                    }
                    else
                    {
                        hint = "Elegí equipo y presioná Listo. El Host inicia la partida.";
                    }

                    _statusText.text = summary + "\n" + hint;
                }
            }

            var canPickTeam = local != null && !isStarting && !_leaving;
            SetInteractable(_blueButton, canPickTeam && local.Team.Value != TeamId.Blue &&
                                         blueCount < GameConstants.TeamSize);
            SetInteractable(_redButton, canPickTeam && local.Team.Value != TeamId.Red &&
                                        redCount < GameConstants.TeamSize);
            SetInteractable(_autoButton, canPickTeam);
            SetInteractable(_readyButton, canPickTeam && local.Team.Value != TeamId.None);
            SetInteractable(_startButton, session.IsHost && !isStarting && !_leaving &&
                                          lobby != null && lobby.CanStart(out _));
            SetInteractable(_leaveButton, sessionExists && !session.IsBusy && !isStarting && !_leaving);

            if (_readyButton != null)
            {
                SetButtonLabel(_readyButton, local != null && local.IsReady.Value ? "Cancelar listo" : "Listo");
            }
        }

        private void SetStatus(string message)
        {
            if (_statusText != null && !string.IsNullOrEmpty(message))
            {
                _statusText.text = message;
            }

            if (!string.IsNullOrEmpty(message))
            {
                Debug.Log("[LobbyUI] " + message);
            }
        }

        private static string TeamName(TeamId team)
        {
            switch (team)
            {
                case TeamId.Blue:
                    return "AZUL";
                case TeamId.Red:
                    return "ROJO";
                default:
                    return "sin equipo";
            }
        }

        private static Color TeamColor(TeamId team)
        {
            switch (team)
            {
                case TeamId.Blue:
                    return new Color(0.55f, 0.72f, 1f);
                case TeamId.Red:
                    return new Color(1f, 0.6f, 0.6f);
                default:
                    return Color.white;
            }
        }

        private static void SetButtonLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
            }
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        private void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static Button FindButton(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            var target = root.Find(childName);
            return target != null ? target.GetComponent<Button>() : null;
        }

        private static Text FindText(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            var target = root.Find(childName);
            return target != null ? target.GetComponent<Text>() : null;
        }
    }
}
