using System;
using System.Threading.Tasks;
using FinalProject.Infrastructure;
using Unity.Netcode;
using UnityEngine;

namespace FinalProject.Network
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        public static GameBootstrapper Instance { get; private set; }

        [SerializeField] private string profileOverride = string.Empty;
        [SerializeField] private GameObject networkRootPrefab;

        private Task _authTask;

        public string ProfileName { get; private set; } = "default";
        public string SuggestedDisplayName { get; private set; } = "Jugador";
        public bool IsAuthenticated => UgsAuthService.Instance.IsSignedIn;
        public string LastStatus { get; private set; } = "Iniciando...";

        public event Action<string> StatusChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            ProfileName = ResolveProfile();
            SuggestedDisplayName = BuildSuggestedName(ProfileName);

            EnsureNetworkRoot();
            EnsureConnectionApproval();
            EnsureSessionLifetimeWatcher();
            ConfigurePlayerCollision();
        }

        private static void ConfigurePlayerCollision()
        {
            var playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
            {
                Debug.LogWarning("[GameBootstrapper] Layer 'Player' not found; player collisions stay enabled.");
                return;
            }

            Physics.IgnoreLayerCollision(playerLayer, playerLayer, true);
        }

        private void Start()
        {
            _ = EnsureAuthenticatedAsync();
        }

        public Task EnsureAuthenticatedAsync()
        {
            if (_authTask == null || _authTask.IsFaulted || _authTask.IsCanceled)
            {
                _authTask = AuthenticateInternalAsync();
            }

            return _authTask;
        }

        private async Task AuthenticateInternalAsync()
        {
            try
            {
                Report("Iniciando Unity Services...");
                await UgsAuthService.Instance.InitializeAndSignInAsync(ProfileName);
                Report("Autenticado como " + ShortPlayerId(UgsAuthService.Instance.PlayerId));
            }
            catch (Exception exception)
            {
                Report("Error de autenticación: " + exception.Message);
                Debug.LogException(exception);
                throw;
            }
        }

        public void PrepareConnectionPayload(string displayName)
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                throw new InvalidOperationException("NetworkRoot is missing from the MainMenu scene.");
            }

            var payload = new ConnectionPayload
            {
                displayName = string.IsNullOrWhiteSpace(displayName) ? SuggestedDisplayName : displayName.Trim(),
                playerId = UgsAuthService.Instance.PlayerId
            };

            networkManager.NetworkConfig.ConnectionData = payload.ToBytes();
            Debug.Log("[GameBootstrapper] Connection payload prepared for '" + payload.displayName + "'.");
        }

        private void EnsureNetworkRoot()
        {
            if (NetworkManager.Singleton != null)
            {
                return;
            }

            var found = FindFirstObjectByType<NetworkManager>();
            if (found != null)
            {
                return;
            }

            if (networkRootPrefab == null)
            {
                Debug.LogError("[GameBootstrapper] No NetworkManager found and no NetworkRoot prefab assigned.");
                return;
            }

            var instance = Instantiate(networkRootPrefab);
            instance.name = "NetworkRoot";
            Debug.Log("[GameBootstrapper] NetworkRoot instantiated from prefab.");
        }

        private void EnsureConnectionApproval()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                return;
            }

            if (networkManager.GetComponent<ConnectionApprovalService>() == null)
            {
                networkManager.gameObject.AddComponent<ConnectionApprovalService>();
            }
        }

        private void EnsureSessionLifetimeWatcher()
        {
            if (GetComponent<SessionLifetimeWatcher>() == null)
            {
                gameObject.AddComponent<SessionLifetimeWatcher>();
            }
        }

        private void Report(string message)
        {
            LastStatus = message;
            Debug.Log("[GameBootstrapper] " + message);
            StatusChanged?.Invoke(message);
        }

        private static string ShortPlayerId(string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                return "(sin id)";
            }

            return playerId.Length <= 8 ? playerId : playerId.Substring(0, 8);
        }

        private static string BuildSuggestedName(string profile)
        {
            if (profile.StartsWith("player", StringComparison.OrdinalIgnoreCase) && profile.Length > 6)
            {
                return "Jugador " + profile.Substring(6);
            }

            return "Jugador " + profile;
        }

        private static string ResolveProfile()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                var argument = arguments[index];
                if (argument.Equals("-ugsProfile", StringComparison.OrdinalIgnoreCase) ||
                    argument.Equals("--ugsProfile", StringComparison.OrdinalIgnoreCase))
                {
                    if (index + 1 < arguments.Length)
                    {
                        return UgsAuthService.NormalizeProfile(arguments[index + 1]);
                    }
                }

                const string prefix = "-ugsProfile=";
                if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return UgsAuthService.NormalizeProfile(argument.Substring(prefix.Length));
                }
            }

            if (Application.isEditor)
            {
                return "editor";
            }

            return "player" + (System.Diagnostics.Process.GetCurrentProcess().Id % 100000);
        }
    }
}
