using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Network
{
    public static class NetworkSceneLoader
    {
        public static async Task<bool> LoadSceneAsync(string sceneName, float timeoutSeconds = 20f)
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null || !networkManager.IsServer)
            {
                Debug.LogError("[NetworkSceneLoader] Only the server can load networked scenes.");
                return false;
            }

            if (networkManager.SceneManager == null)
            {
                Debug.LogError("[NetworkSceneLoader] NetworkSceneManager is not available.");
                return false;
            }

            var completion = new TaskCompletionSource<bool>();

            void OnLoadCompleted(string loadedScene, LoadSceneMode mode, List<ulong> clientsCompleted,
                List<ulong> clientsTimedOut)
            {
                if (loadedScene != sceneName)
                {
                    return;
                }

                networkManager.SceneManager.OnLoadEventCompleted -= OnLoadCompleted;
                completion.TrySetResult(true);
            }

            networkManager.SceneManager.OnLoadEventCompleted += OnLoadCompleted;

            var status = networkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                networkManager.SceneManager.OnLoadEventCompleted -= OnLoadCompleted;
                Debug.LogError("[NetworkSceneLoader] Could not start loading '" + sceneName + "': " + status);
                return false;
            }

            var timeout = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
            var finished = await Task.WhenAny(completion.Task, timeout);
            if (finished != completion.Task)
            {
                networkManager.SceneManager.OnLoadEventCompleted -= OnLoadCompleted;
                Debug.LogError("[NetworkSceneLoader] Timed out loading '" + sceneName + "'.");
                return false;
            }

            Debug.Log("[NetworkSceneLoader] Loaded '" + sceneName + "' on all clients.");
            return completion.Task.Result;
        }
    }
}
