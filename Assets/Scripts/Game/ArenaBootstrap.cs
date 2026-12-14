using System.Collections.Generic;
using System.Linq;
using FinalProject.Core;
using FinalProject.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Game
{
    public sealed class ArenaBootstrap : MonoBehaviour
    {
        private NetworkSceneManager _sceneManager;

        private void Start()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                return;
            }

            _sceneManager = NetworkManager.Singleton.SceneManager;
            if (_sceneManager == null)
            {
                PlacePlayers();
                return;
            }

            _sceneManager.OnLoadEventCompleted += HandleLoadCompleted;
        }

        private void OnDestroy()
        {
            if (_sceneManager != null)
            {
                _sceneManager.OnLoadEventCompleted -= HandleLoadCompleted;
            }
        }

        private void HandleLoadCompleted(string sceneName, LoadSceneMode mode,
            List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
        {
            if (sceneName != SceneNames.Arena)
            {
                return;
            }

            _sceneManager.OnLoadEventCompleted -= HandleLoadCompleted;
            PlacePlayers();
        }

        public static void PlacePlayers()
        {
            var players = PlayerRegistry.GetPlayers().OrderBy(player => player.OwnerClientId).ToArray();
            if (players.Length == 0)
            {
                Debug.LogWarning("[ArenaBootstrap] No players to place in Arena.");
                return;
            }

            foreach (var player in players)
            {
                player.ArenaReady.Value = false;
            }

            var spawns = FindObjectsByType<TeamSpawnPoint>(FindObjectsSortMode.None);
            if (spawns.Length == 0)
            {
                Debug.LogError("[ArenaBootstrap] No TeamSpawnPoint found in Arena.");
                return;
            }

            var blueIndex = 0;
            var redIndex = 0;
            foreach (var player in players)
            {
                var team = player.Team.Value;
                if (team == TeamId.None)
                {
                    continue;
                }

                var teamSpawns = spawns
                    .Where(spawn => spawn.team == team)
                    .OrderBy(spawn => spawn.index)
                    .ToArray();
                if (teamSpawns.Length == 0)
                {
                    Debug.LogWarning("[ArenaBootstrap] No spawn point for team " + team + ".");
                    continue;
                }

                var index = team == TeamId.Blue ? blueIndex++ : redIndex++;
                var spawn = teamSpawns[index % teamSpawns.Length];

                var controller = player.GetComponent<CharacterController>();
                var controllerWasEnabled = controller != null && controller.enabled;
                if (controllerWasEnabled)
                {
                    controller.enabled = false;
                }

                var networkTransform = player.GetComponent<NetworkTransform>();
                if (networkTransform != null)
                {
                    networkTransform.Teleport(spawn.transform.position, spawn.transform.rotation,
                        player.transform.localScale);
                }
                else
                {
                    player.transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
                }

                if (controllerWasEnabled)
                {
                    controller.enabled = true;
                }

                var motor = player.GetComponent<PlayerMotor>();
                if (motor != null)
                {
                    motor.ResetVerticalVelocity();
                }

                player.ArenaReady.Value = true;

                Debug.Log("[ArenaBootstrap] Placed client " + player.OwnerClientId + " (" + team +
                          ") at " + spawn.name + " " + spawn.transform.position + ".");
            }
        }
    }
}
