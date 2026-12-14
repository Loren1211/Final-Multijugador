using System;
using System.Threading.Tasks;
using FinalProject.Core;
using FinalProject.Infrastructure;
using FinalProject.Network;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.UI
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        private InputField _playerNameInput;
        private InputField _joinCodeInput;
        private Text _statusText;
        private Button _createButton;
        private Button _joinButton;
        private Button _quitButton;
        private bool _busy;

        private void Start()
        {
            var panel = transform.Find("Panel");
            _statusText = FindText(panel, "StatusText");
            _playerNameInput = FindInput(panel, "PlayerNameInput");
            _joinCodeInput = FindInput(panel, "JoinCodeInput");
            _createButton = FindButton(panel, "CreateRoomButton");
            _joinButton = FindButton(panel, "JoinRoomButton");
            _quitButton = FindButton(panel, "QuitButton");

            Wire(_createButton, OnCreateRoomClicked);
            Wire(_joinButton, OnJoinRoomClicked);
            Wire(_quitButton, OnQuitClicked);

            if (GameBootstrapper.Instance != null)
            {
                GameBootstrapper.Instance.StatusChanged += SetStatus;
                if (_playerNameInput != null && string.IsNullOrWhiteSpace(_playerNameInput.text))
                {
                    _playerNameInput.text = GameBootstrapper.Instance.SuggestedDisplayName;
                }

                SetStatus(GameBootstrapper.Instance.LastStatus);
            }
            else
            {
                SetStatus("Error: falta GameBootstrapper en la escena.");
                Debug.LogError("[MainMenuUI] GameBootstrapper not found in MainMenu.");
            }

            var pendingMessage = SessionLifetimeWatcher.ConsumePendingMessage();
            if (!string.IsNullOrEmpty(pendingMessage))
            {
                SetStatus(pendingMessage);
            }

            SessionService.Instance.Changed += RefreshInteractable;
            SessionService.Instance.StatusChanged += SetStatus;
            RefreshInteractable();
        }

        private void OnDestroy()
        {
            if (GameBootstrapper.Instance != null)
            {
                GameBootstrapper.Instance.StatusChanged -= SetStatus;
            }

            SessionService.Instance.Changed -= RefreshInteractable;
            SessionService.Instance.StatusChanged -= SetStatus;
        }

        private void OnCreateRoomClicked()
        {
            _ = CreateRoomAsync();
        }

        private void OnJoinRoomClicked()
        {
            _ = JoinRoomAsync();
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }

        private async Task CreateRoomAsync()
        {
            if (_busy || SessionService.Instance.IsBusy)
            {
                return;
            }

            var displayName = ResolveDisplayName();
            SetBusy(true);

            try
            {
                await NetworkFlow.HostGameAsync(displayName, SetStatus);
            }
            catch (Exception exception)
            {
                await RecoverFromFailureAsync(exception);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task JoinRoomAsync()
        {
            if (_busy || SessionService.Instance.IsBusy)
            {
                return;
            }

            var joinCode = _joinCodeInput != null ? _joinCodeInput.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(joinCode))
            {
                SetStatus("Escribí el código de sala.");
                return;
            }

            var displayName = ResolveDisplayName();
            SetBusy(true);

            try
            {
                await NetworkFlow.JoinGameAsync(joinCode, displayName, SetStatus);
            }
            catch (Exception exception)
            {
                await RecoverFromFailureAsync(exception);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task RecoverFromFailureAsync(Exception exception)
        {
            var message = Describe(exception);
            Debug.LogError("[MainMenuUI] " + message);
            SetStatus(message);

            if (SessionService.Instance.CurrentSession != null)
            {
                try
                {
                    await NetworkFlow.LeaveGameAsync();
                }
                catch (Exception cleanupException)
                {
                    Debug.LogWarning("[MainMenuUI] Cleanup failed: " + cleanupException.Message);
                }
            }
        }

        private string ResolveDisplayName()
        {
            if (_playerNameInput != null && !string.IsNullOrWhiteSpace(_playerNameInput.text))
            {
                return _playerNameInput.text.Trim();
            }

            return GameBootstrapper.Instance != null
                ? GameBootstrapper.Instance.SuggestedDisplayName
                : "Jugador";
        }

        private static string Describe(Exception exception)
        {
            if (exception is SessionException sessionException)
            {
                return "No se pudo completar la operación: " + sessionException.Message;
            }

            return "Error: " + exception.Message;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            RefreshInteractable();
        }

        private void RefreshInteractable()
        {
            var canInteract = !_busy && !SessionService.Instance.IsBusy;
            SetInteractable(_createButton, canInteract);
            SetInteractable(_joinButton, canInteract);
            SetInteractable(_quitButton, canInteract);
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        private void SetStatus(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (_statusText != null)
            {
                _statusText.text = message;
            }

            Debug.Log("[MainMenuUI] " + message);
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

        private static InputField FindInput(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            var target = root.Find(childName);
            return target != null ? target.GetComponent<InputField>() : null;
        }
    }
}
