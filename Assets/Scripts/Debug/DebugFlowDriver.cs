using System;
using System.Linq;
using System.Threading.Tasks;
using FinalProject.Combat;
using FinalProject.Core;
using FinalProject.Flag;
using FinalProject.Game;
using FinalProject.Infrastructure;
using FinalProject.Lobby;
using FinalProject.Network;
using FinalProject.Player;
using FinalProject.UI;
using Unity.Multiplayer.Tools.NetworkSimulator.Runtime;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.DebugTools
{
    public sealed class DebugFlowDriver : MonoBehaviour
    {
        private static bool s_Executed;

        private async void Start()
        {
            if (s_Executed)
            {
                return;
            }

            s_Executed = true;

            var arguments = Environment.GetCommandLineArgs();

            await Task.Delay(500);
            ApplyNetworkSimulation(arguments);

            var mode = GetArgument(arguments, "-autoMode");
            if (string.IsNullOrWhiteSpace(mode))
            {
                return;
            }

            var displayName = GetArgument(arguments, "-autoName");
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = "Auto " + mode;
            }

            var joinCode = GetArgument(arguments, "-autoCode");
            var leaveAfterRaw = GetArgument(arguments, "-autoLeaveAfter");
            var quitAfterLeave = HasArgument(arguments, "-autoQuit");

            try
            {
                if (mode.Equals("host", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log("[DebugFlowDriver] Auto host as '" + displayName + "'.");
                    await NetworkFlow.HostGameAsync(displayName, message => Debug.Log("[DebugFlowDriver] " + message));
                    Debug.Log("[DebugFlowDriver] Host flow completed.");
                }
                else if (mode.Equals("join", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(joinCode))
                    {
                        Debug.LogError("[DebugFlowDriver] -autoCode is required for join mode.");
                        return;
                    }

                    Debug.Log("[DebugFlowDriver] Auto join '" + joinCode + "' as '" + displayName + "'.");
                    await NetworkFlow.JoinGameAsync(joinCode, displayName,
                        message => Debug.Log("[DebugFlowDriver] " + message));
                    Debug.Log("[DebugFlowDriver] Join flow completed.");
                }
                else
                {
                    Debug.LogWarning("[DebugFlowDriver] Unknown -autoMode '" + mode + "'.");
                    return;
                }

                await RunLobbyAutomationAsync(arguments, mode);
                await RunMovementAutomationAsync(arguments);
                await RunAuthorityAutomationAsync(arguments);
                await RunProfileAutomationAsync(arguments);
                await RunStunAutomationAsync(arguments);
                await RunFlagAutomationAsync(arguments);
                await RunMatchAutomationAsync(arguments);

                if (float.TryParse(leaveAfterRaw, out var leaveAfterSeconds) && leaveAfterSeconds > 0f)
                {
                    await Task.Delay(TimeSpan.FromSeconds(leaveAfterSeconds));
                    Debug.Log("[DebugFlowDriver] Auto leave.");
                    await NetworkFlow.LeaveGameAsync();
                    Debug.Log("[DebugFlowDriver] Leave flow completed.");

                    if (quitAfterLeave)
                    {
                        await Task.Delay(1500);
                        Application.Quit();
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[DebugFlowDriver] Flow failed: " + exception);
            }
        }

        private static async Task RunLobbyAutomationAsync(string[] arguments, string mode)
        {
            var teamRaw = GetArgument(arguments, "-autoTeam");
            var autoReady = HasArgument(arguments, "-autoReady");
            var autoStart = HasArgument(arguments, "-autoStart");
            var switchTeamRaw = GetArgument(arguments, "-autoSwitchTeam");

            if (!string.IsNullOrWhiteSpace(teamRaw))
            {
                var local = await WaitForLocalPlayerAsync();
                if (local == null)
                {
                    Debug.LogError("[DebugFlowDriver] Local player never spawned.");
                    return;
                }

                var team = ParseTeam(teamRaw);
                local.RequestTeamServerRpc(team);
                Debug.Log("[DebugFlowDriver] Requested team " + team + ".");
                await Task.Delay(1000);
                Debug.Log("[DebugFlowDriver] Team after request: " + local.Team.Value + ".");
            }

            if (autoReady)
            {
                var local = await WaitForLocalPlayerAsync();
                if (local != null)
                {
                    local.SetReadyServerRpc(true);
                    await Task.Delay(1000);
                    Debug.Log("[DebugFlowDriver] Ready after request: " + local.IsReady.Value + ".");
                }
            }

            if (!string.IsNullOrWhiteSpace(switchTeamRaw))
            {
                var local = await WaitForLocalPlayerAsync();
                if (local != null)
                {
                    var target = ParseTeam(switchTeamRaw);
                    await Task.Delay(2000);
                    local.RequestTeamServerRpc(target);
                    Debug.Log("[DebugFlowDriver] Switch to " + target + " requested.");
                    await Task.Delay(1000);
                    Debug.Log("[DebugFlowDriver] Team after switch request: " + local.Team.Value + ".");
                }
            }

            if (!autoStart)
            {
                return;
            }

            var lobby = LobbyManager.Instance;
            if (lobby == null)
            {
                Debug.LogError("[DebugFlowDriver] LobbyManager not found.");
                return;
            }

            if (mode.Equals("host", StringComparison.OrdinalIgnoreCase))
            {
                var deadline = Time.realtimeSinceStartup + 45f;
                while (Time.realtimeSinceStartup < deadline && !lobby.CanStart(out _))
                {
                    await Task.Delay(500);
                }

                var started = await lobby.StartGameAsync();
                Debug.Log("[DebugFlowDriver] Host start result: " + started + ".");
            }
            else
            {
                await Task.Delay(3000);
                var started = await lobby.StartGameAsync();
                Debug.Log("[DebugFlowDriver] Client start attempt result (expected false): " + started + ".");
            }
        }

        private static async Task RunMovementAutomationAsync(string[] arguments)
        {
            var moveRaw = GetArgument(arguments, "-autoMove");
            if (string.IsNullOrWhiteSpace(moveRaw))
            {
                return;
            }

            if (!float.TryParse(moveRaw, out var seconds) || seconds <= 0f)
            {
                seconds = 2f;
            }

            var deadline = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    PlayerRegistry.GetLocalPlayer() != null)
                {
                    break;
                }

                await Task.Delay(250);
            }

            var local = PlayerRegistry.GetLocalPlayer();
            if (local == null)
            {
                Debug.LogError("[DebugFlowDriver] Movement automation: no local player in the arena.");
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[DebugFlowDriver] Movement automation: round never reached Playing.");
                return;
            }

            await Task.Delay(1500);

            var team = local.Team.Value;
            var direction = team == TeamId.Red ? Vector3.left : Vector3.right;
            var reader = local.GetComponent<PlayerInputReader>();
            var playerCamera = local.GetComponent<PlayerCamera>();
            if (playerCamera != null)
            {
                playerCamera.SetYaw(team == TeamId.Red ? -90f : 90f);
            }

            if (reader == null)
            {
                Debug.LogError("[DebugFlowDriver] Movement automation: PlayerInputReader missing.");
                return;
            }

            reader.SetAutomationWorldMove(direction);
            Debug.Log("[DebugFlowDriver] Movement automation start (" + seconds.ToString("F1") +
                      " s, " + team + "): " + FormatPositions());

            var end = Time.realtimeSinceStartup + seconds;
            var nextLog = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < end)
            {
                if (Time.realtimeSinceStartup >= nextLog)
                {
                    nextLog += 1f;
                    Debug.Log("[DebugFlowDriver] Positions: " + FormatPositions());
                }

                await Task.Delay(100);
            }

            reader.ClearAutomation();
            await Task.Delay(1000);
            var reconciliation = local.GetComponent<PlayerReconciliation>();
            var correctionSummary = reconciliation != null
                ? " corrections=" + reconciliation.Corrections + " snaps=" + reconciliation.Snaps
                : string.Empty;
            Debug.Log("[DebugFlowDriver] Movement automation complete" + correctionSummary + ": " +
                      FormatPositions());
        }

        private static async Task RunAuthorityAutomationAsync(string[] arguments)
        {
            if (!HasArgument(arguments, "-autoAuthoritySuite"))
            {
                return;
            }

            var deadline = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    PlayerRegistry.GetLocalPlayer() != null)
                {
                    break;
                }

                await Task.Delay(250);
            }

            var local = PlayerRegistry.GetLocalPlayer();
            var networkManager = NetworkManager.Singleton;
            if (local == null || networkManager == null)
            {
                Debug.LogError("[AuthorityTest] No local player or NetworkManager in the arena.");
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[AuthorityTest] Round never reached Playing.");
                return;
            }

            await Task.Delay(1000);

            if (networkManager.IsServer)
            {
                LogAuthoritySnapshot("A01/A02 server-before");
                await Task.Delay(3000);
                LogAuthoritySnapshot("A01/A02 server-after");
                return;
            }

            var teamBefore = local.Team.Value;
            var readyBefore = local.IsReady.Value;
            var otherTeam = teamBefore == TeamId.Blue ? TeamId.Red : TeamId.Blue;

            local.Team.Value = otherTeam;
            local.IsReady.Value = !readyBefore;
            var teamAfter = local.Team.Value;
            var readyAfter = local.IsReady.Value;
            var denied = teamAfter == teamBefore && readyAfter == readyBefore;
            Debug.Log("[AuthorityTest] A01 client local write attempt: team " + teamBefore + "->" +
                      teamAfter + " ready " + readyBefore + "->" + readyAfter +
                      " denied=" + denied + ".");

            local.SetReadyServerRpc(!readyAfter);
            Debug.Log("[AuthorityTest] A02 SetReadyServerRpc sent from Arena; waiting for the server.");
            await Task.Delay(1500);
            var readyFinal = local.IsReady.Value;
            Debug.Log("[AuthorityTest] A02 after 1.5 s: ready=" + readyFinal +
                      " unchanged=" + (readyFinal == readyBefore) + ".");
        }

        private static void LogAuthoritySnapshot(string label)
        {
            var players = PlayerRegistry.GetPlayers();
            var summary = string.Join(" | ", players.Select(player =>
                "#" + player.OwnerClientId + " team=" + player.Team.Value +
                " ready=" + player.IsReady.Value));
            Debug.Log("[AuthorityTest] " + label + ": " + summary + ".");
        }

        private static async Task RunProfileAutomationAsync(string[] arguments)
        {
            if (!HasArgument(arguments, "-autoProfileSuite"))
            {
                return;
            }

            var deadline = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    PlayerRegistry.GetLocalPlayer() != null)
                {
                    break;
                }

                await Task.Delay(250);
            }

            var local = PlayerRegistry.GetLocalPlayer();
            var networkManager = NetworkManager.Singleton;
            if (local == null || networkManager == null)
            {
                Debug.LogError("[E7Profile] No local player or NetworkManager in the arena.");
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[E7Profile] Round never reached Playing.");
                return;
            }

            var seconds = 30f;
            if (float.TryParse(GetArgument(arguments, "-autoProfileSeconds"), out var parsedSeconds) &&
                parsedSeconds > 0f)
            {
                seconds = parsedSeconds;
            }

            var label = (networkManager.IsServer ? "host" : "client-" + networkManager.LocalClientId);
            var probe = RuntimeMetricsProbe.Begin(networkManager.gameObject, seconds, label);
            if (probe == null)
            {
                Debug.LogError("[E7Profile] Could not create the metrics probe.");
                return;
            }

            var reader = local.GetComponent<PlayerInputReader>();
            var playerCamera = local.GetComponent<PlayerCamera>();
            var team = local.Team.Value;
            var direction = team == TeamId.Red ? Vector3.left : Vector3.right;
            if (playerCamera != null)
            {
                playerCamera.SetYaw(team == TeamId.Red ? -90f : 90f);
            }

            if (reader != null)
            {
                reader.SetAutomationWorldMove(direction);
            }

            Debug.Log("[E7Profile] Traffic window started for " + seconds.ToString("F1") +
                      " s on " + label + ".");
            var end = Time.realtimeSinceStartup + seconds;
            var flipAt = Time.realtimeSinceStartup + 4f;
            var forward = true;
            while (Time.realtimeSinceStartup < end)
            {
                if (reader != null && Time.realtimeSinceStartup >= flipAt)
                {
                    forward = !forward;
                    reader.SetAutomationWorldMove(forward ? direction : -direction);
                    flipAt += 4f;
                }

                await Task.Delay(100);
            }

            if (reader != null)
            {
                reader.ClearAutomation();
            }

            Debug.Log("[E7Profile] Traffic window finished on " + label + ".");
        }

        private static async Task RunStunAutomationAsync(string[] arguments)
        {
            if (!HasArgument(arguments, "-autoStunSuite"))
            {
                return;
            }

            var deadline = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    PlayerRegistry.GetLocalPlayer() != null)
                {
                    break;
                }

                await Task.Delay(250);
            }

            var local = PlayerRegistry.GetLocalPlayer();
            if (local == null)
            {
                Debug.LogError("[StunTest] No local player in the arena.");
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[StunTest] Round never reached Playing.");
                return;
            }

            await Task.Delay(2000);

            var weapon = local.GetComponent<StunWeapon>();
            var stun = local.GetComponent<PlayerStun>();
            var camera = local.GetComponent<PlayerCamera>();
            var reader = local.GetComponent<PlayerInputReader>();
            if (weapon == null || stun == null || camera == null || reader == null)
            {
                Debug.LogError("[StunTest] Stun components missing on the local player.");
                return;
            }

            var team = local.Team.Value;
            var toEnemy = team == TeamId.Red ? Vector3.left : Vector3.right;

            AimAt(camera, toEnemy);
            await Task.Delay(300);
            Debug.Log("[StunTest] Start (" + team + "). " + FormatPositions());
            LogStunStates("initial");

            weapon.TryFire();
            Debug.Log("[StunTest] Far shot fired from the spawn distance.");
            await Task.Delay(900);
            LogStunStates("after far shot");

            reader.SetAutomationWorldMove(toEnemy);
            Debug.Log("[StunTest] Approaching the centre.");
            await Task.Delay(2000);
            reader.ClearAutomation();
            await Task.Delay(500);
            AimAt(camera, toEnemy);
            await Task.Delay(300);
            Debug.Log("[StunTest] Close positions. " + FormatPositions());

            weapon.TryFire();
            await Task.Delay(400);
            LogStunStates("after enemy shot");

            if (stun.IsStunned.Value)
            {
                var before = local.transform.position;
                reader.SetAutomationWorldMove(toEnemy);
                await Task.Delay(600);
                reader.ClearAutomation();
                var moved = Vector3.Distance(before, local.transform.position);
                Debug.Log("[StunTest] Stunned movement attempt moved " + moved.ToString("F2") +
                          " m (expected 0,00).");
            }
            else
            {
                await Task.Delay(600);
            }

            await Task.Delay(2600);
            LogStunStates("after stun expiry");

            weapon.TryFire();
            await Task.Delay(150);
            weapon.TryFire();
            await Task.Delay(600);
            LogStunStates("after double shot");

            await Task.Delay(2600);

            var teammate = PlayerRegistry.GetPlayers()
                .Where(player => player.Team.Value == team && player.OwnerClientId != local.OwnerClientId)
                .OrderBy(player => Vector3.Distance(player.transform.position, local.transform.position))
                .FirstOrDefault();
            if (teammate != null)
            {
                AimAt(camera, teammate.transform.position - local.transform.position);
                await Task.Delay(300);
                weapon.TryFire();
                Debug.Log("[StunTest] Friendly shot aimed at client " + teammate.OwnerClientId + ".");
                await Task.Delay(700);
                LogStunStates("after friendly shot");
            }

            await Task.Delay(2300);
            weapon.SendTestShot(local.transform.position + Vector3.up * GameConstants.StunChestHeight +
                                Vector3.right * 50f, toEnemy);
            Debug.Log("[StunTest] Forged-origin shot sent.");
            await Task.Delay(800);
            LogStunStates("after forged shot");

            Debug.Log("[StunTest] Suite complete. " + FormatPositions());
        }

        private static async Task RunFlagAutomationAsync(string[] arguments)
        {
            var isWatch = HasArgument(arguments, "-autoFlagWatch");
            var isSuite = HasArgument(arguments, "-autoFlagSuite");
            if (!isWatch && !isSuite)
            {
                return;
            }

            var deadline = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var players = PlayerRegistry.GetPlayers();
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    players.Length >= 2 && players.All(player => player.ArenaReady.Value))
                {
                    break;
                }

                await Task.Delay(250);
            }

            if (!isSuite || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                await RunFlagWatchAsync();
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[FlagTest] Round never reached Playing.");
                return;
            }

            await Task.Delay(1500);

            var flag = FlagNetwork.Instance ?? UnityEngine.Object.FindFirstObjectByType<FlagNetwork>();
            var match = MatchManager.Instance ?? UnityEngine.Object.FindFirstObjectByType<MatchManager>();
            if (flag == null || match == null)
            {
                Debug.LogError("[FlagTest] Flag or MatchManager missing in Arena.");
                return;
            }

            var all = PlayerRegistry.GetPlayers();
            var blue = all.Where(player => player.Team.Value == TeamId.Blue)
                .OrderBy(player => player.OwnerClientId).ToArray();
            var red = all.Where(player => player.Team.Value == TeamId.Red)
                .OrderBy(player => player.OwnerClientId).ToArray();
            if (blue.Length == 0 || red.Length == 0)
            {
                Debug.LogError("[FlagTest] Need at least one player per team.");
                return;
            }

            var carrier = blue[0];
            var teammate = blue.Length > 1 ? blue[1] : null;
            var centre = new Vector3(0f, 0.1f, 0f);

            LogFlag("initial", flag, match);

            TeleportPlayer(carrier, centre);
            if (!await WaitForFlagStateAsync(flag, FlagState.Carried, 3f))
            {
                LogFlag("T17 FAILED", flag, match);
                return;
            }

            LogFlag("T17 pickup", flag, match);

            var reader = carrier.GetComponent<PlayerInputReader>();
            if (carrier.IsOwner && reader != null)
            {
                var start = carrier.transform.position;
                reader.SetAutomationWorldMove(Vector3.right);
                await Task.Delay(1000);
                reader.ClearAutomation();
                await Task.Delay(300);

                var delta = carrier.transform.position - start;
                delta.y = 0f;
                var offset = flag.transform.position - carrier.transform.position;
                offset.y = 0f;
                Debug.Log("[FlagTest] Carrier moved " + delta.magnitude.ToString("F2") +
                          " m in 1 s (expected ~5.4); flag-carrier horizontal offset " +
                          offset.magnitude.ToString("F2") + " m.");
                LogFlag("T17b carried movement", flag, match);
                await Task.Delay(700);
            }

            carrier.GetComponent<PlayerStun>().ServerApplyStun();
            if (!await WaitForFlagStateAsync(flag, FlagState.Dropped, 3f))
            {
                LogFlag("T19 FAILED", flag, match);
                return;
            }

            LogFlag("T19 drop by stun", flag, match);

            if (teammate != null)
            {
                var dropped = flag.transform.position;
                TeleportPlayer(teammate, new Vector3(dropped.x, 0.1f, dropped.z));
                if (await WaitForFlagStateAsync(flag, FlagState.Carried, 3f))
                {
                    LogFlag("T21 pickup before return", flag, match);
                    await Task.Delay(600);
                }
                else
                {
                    LogFlag("T21 FAILED", flag, match);
                }
            }
            else
            {
                Debug.LogWarning("[FlagTest] T21 skipped: no teammate.");
            }

            var currentCarrier = FindPlayerByClientId(PlayerRegistry.GetPlayers(), flag.CarrierClientId.Value);
            if (currentCarrier != null)
            {
                currentCarrier.GetComponent<PlayerStun>().ServerApplyStun();
                await WaitForFlagStateAsync(flag, FlagState.Dropped, 3f);
                LogFlag("T20 dropped for return timer", flag, match);
            }

            TeleportToSpawns(PlayerRegistry.GetPlayers());
            if (await WaitForFlagStateAsync(flag, FlagState.AtCenter, 20f))
            {
                LogFlag("T20 returned after 15 s", flag, match);
            }
            else
            {
                LogFlag("T20 FAILED", flag, match);
            }

            TeleportPlayer(carrier, centre);
            if (await WaitForFlagStateAsync(flag, FlagState.Carried, 3f))
            {
                LogFlag("T18 pickup for capture", flag, match);
                TeleportPlayer(carrier, new Vector3(-14f, 0.1f, 0f));
                if (await WaitForFlagStateAsync(flag, FlagState.AtCenter, 3f))
                {
                    LogFlag("T18 capture and reset", flag, match);
                    await Task.Delay(2000);
                }
                else
                {
                    LogFlag("T18 FAILED", flag, match);
                }
            }
            else
            {
                LogFlag("T18 pickup FAILED", flag, match);
            }

            var victim = all.FirstOrDefault(player =>
                             player.OwnerClientId != NetworkManager.ServerClientId &&
                             player.Team.Value == TeamId.Red)
                         ?? all.FirstOrDefault(player =>
                             player.OwnerClientId != NetworkManager.ServerClientId);
            if (victim != null)
            {
                TeleportPlayer(victim, centre);
                if (await WaitForFlagStateAsync(flag, FlagState.Carried, 3f))
                {
                    LogFlag("T22 pickup before disconnect", flag, match);
                    var victimId = victim.OwnerClientId;
                    NetworkManager.Singleton.DisconnectClient(victimId);
                    if (await WaitForFlagStateAsync(flag, FlagState.Dropped, 5f))
                    {
                        LogFlag("T22 drop after disconnect", flag, match);
                    }
                    else
                    {
                        LogFlag("T22 FAILED", flag, match);
                    }
                }
                else
                {
                    LogFlag("T22 pickup FAILED", flag, match);
                }
            }

            Debug.Log("[FlagTest] Suite complete. " + FormatPositions());
        }

        private static async Task RunFlagWatchAsync()
        {
            var deadline = Time.realtimeSinceStartup + 60f;
            var lastState = (FlagState)(-1);
            var lastCarrier = ulong.MaxValue;
            var lastScore = -1;

            while (Time.realtimeSinceStartup < deadline)
            {
                var flag = FlagNetwork.Instance;
                var match = MatchManager.Instance;
                if (flag != null)
                {
                    var state = flag.State.Value;
                    var carrier = flag.CarrierClientId.Value;
                    var score = match != null
                        ? match.BlueCaptures.Value * 100 + match.RedCaptures.Value
                        : 0;
                    if (state != lastState || carrier != lastCarrier || score != lastScore)
                    {
                        lastState = state;
                        lastCarrier = carrier;
                        lastScore = score;
                        LogFlag("watch", flag, match);
                    }
                }

                await Task.Delay(250);
            }
        }

        private static async Task<bool> WaitForFlagStateAsync(FlagNetwork flag, FlagState state,
            float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (flag != null && flag.State.Value == state)
                {
                    return true;
                }

                await Task.Delay(100);
            }

            return false;
        }

        private static async Task RunMatchAutomationAsync(string[] arguments)
        {
            var watch = HasArgument(arguments, "-autoMatchWatch");
            var winSuite = HasArgument(arguments, "-autoMatchSuite");
            var drawSuite = HasArgument(arguments, "-autoDrawSuite");
            var leaveSuite = HasArgument(arguments, "-autoLeaveSuite");
            if (!watch && !winSuite && !drawSuite && !leaveSuite)
            {
                return;
            }

            if (watch || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                await RunMatchWatchAsync();
                return;
            }

            if (!await WaitForArenaRosterAsync())
            {
                Debug.LogError("[MatchTest] Arena roster never became ready.");
                return;
            }

            if (!await WaitForPlayingAsync())
            {
                Debug.LogError("[MatchTest] Round never reached Playing.");
                return;
            }

            if (drawSuite)
            {
                await RunDrawSuiteAsync();
            }
            else if (leaveSuite)
            {
                await RunLeaveSuiteAsync();
            }
            else
            {
                await RunWinReturnRehostSuiteAsync();
            }
        }

        private static async Task RunWinReturnRehostSuiteAsync()
        {
            var match = MatchManager.Instance;
            var flag = FlagNetwork.Instance;
            if (match == null || flag == null)
            {
                Debug.LogError("[MatchTest] MatchManager or FlagNetwork missing.");
                return;
            }

            var all = PlayerRegistry.GetPlayers();
            var carrier = all.Where(player => player.Team.Value == TeamId.Blue)
                .OrderBy(player => player.OwnerClientId).FirstOrDefault();
            if (carrier == null)
            {
                Debug.LogError("[MatchTest] No blue carrier for the capture suite.");
                return;
            }

            var centre = new Vector3(0f, 0.1f, 0f);
            var blueBase = new Vector3(-14f, 0.1f, 0f);
            LogMatch("T23 start");

            for (var capture = 1; capture <= GameConstants.CapturesToWin; capture++)
            {
                TeleportPlayer(carrier, centre);
                if (!await WaitForFlagStateAsync(flag, FlagState.Carried, 4f))
                {
                    Debug.LogError("[MatchTest] T23 pickup " + capture + " FAILED.");
                    LogMatch("T23 pickup failed");
                    return;
                }

                TeleportPlayer(carrier, blueBase);
                if (!await WaitForFlagStateAsync(flag, FlagState.AtCenter, 4f))
                {
                    Debug.LogError("[MatchTest] T23 capture " + capture + " FAILED.");
                    LogMatch("T23 capture failed");
                    return;
                }

                await Task.Delay(250);
                Debug.Log("[MatchTest] T23 capture " + capture + " registered: " +
                          match.ScoreLine() + " phase=" + match.Phase.Value +
                          " result=" + match.Result.Value + ".");
            }

            if (!await WaitForResultAsync(RoundResult.BlueWin, 5f))
            {
                Debug.LogError("[MatchTest] T23 did not finish with BlueWin.");
                LogMatch("T23 FAILED");
                return;
            }

            LogMatch("T23 finished after three captures");
            await Task.Delay(2500);

            var localCamera = UnityEngine.Object.FindFirstObjectByType<PlayerCamera>();
            Debug.Log("[MatchTest] T25 result screen: cursor lockState=" + Cursor.lockState +
                      " visible=" + Cursor.visible +
                      " camera=" + (localCamera != null ? "present" : "missing") + ".");

            var resultUi = UnityEngine.Object.FindFirstObjectByType<ResultUI>();
            if (resultUi == null)
            {
                Debug.LogError("[MatchTest] ResultUI missing in Arena.");
                return;
            }

            resultUi.RequestReturnToMenu();
            if (!await WaitForSceneAsync(SceneNames.MainMenu, 20f))
            {
                Debug.LogError("[MatchTest] T25 MainMenu load FAILED.");
                return;
            }

            if (!await WaitForSessionClearedAsync(15f))
            {
                Debug.LogWarning("[MatchTest] T25 session cleanup timed out.");
            }

            Debug.Log("[MatchTest] T25 returned to MainMenu. Session=" +
                      (SessionService.Instance.CurrentSession == null ? "cleared" : "still-active") + ".");

            await Task.Delay(1500);
            await NetworkFlow.HostGameAsync("HostE6Rejoin",
                message => Debug.Log("[MatchTest] rehost: " + message));
            if (!await WaitForSceneAsync(SceneNames.Lobby, 20f))
            {
                Debug.LogError("[MatchTest] T26 new room did not reach Lobby.");
                return;
            }

            Debug.Log("[MatchTest] T26 new room ready. code=" + SessionService.Instance.JoinCode +
                      " scene=" + SceneManager.GetActiveScene().name + ".");
            await Task.Delay(2500);
            await NetworkFlow.LeaveGameAsync();
            await Task.Delay(1500);
            Application.Quit();
        }

        private static async Task RunDrawSuiteAsync()
        {
            var match = MatchManager.Instance;
            if (match == null)
            {
                Debug.LogError("[MatchTest] MatchManager missing for the draw suite.");
                return;
            }

            match.SetTestRoundSeconds(12f);
            Debug.Log("[MatchTest] T24 waiting for the short round to expire without captures.");
            if (!await WaitForResultAsync(RoundResult.Draw, 25f))
            {
                Debug.LogError("[MatchTest] T24 did not finish with Draw.");
                LogMatch("T24 FAILED");
                return;
            }

            LogMatch("T24 draw after time expired");
            await Task.Delay(2500);
            await NetworkFlow.LeaveGameAsync();
            await Task.Delay(1500);
            Application.Quit();
        }

        private static async Task RunLeaveSuiteAsync()
        {
            var flag = FlagNetwork.Instance;
            if (flag == null)
            {
                Debug.LogError("[MatchTest] FlagNetwork missing for the leave suite.");
                return;
            }

            var victim = PlayerRegistry.GetPlayers()
                .Where(player => player.OwnerClientId != NetworkManager.ServerClientId &&
                                 player.Team.Value == TeamId.Red)
                .OrderBy(player => player.OwnerClientId)
                .FirstOrDefault();
            if (victim == null)
            {
                Debug.LogError("[MatchTest] No red victim for the leave suite.");
                return;
            }

            TeleportPlayer(victim, new Vector3(0f, 0.1f, 0f));
            if (!await WaitForFlagStateAsync(flag, FlagState.Carried, 4f))
            {
                Debug.LogError("[MatchTest] T27 victim could not pick up the flag.");
                return;
            }

            Debug.Log("[MatchTest] T27 victim " + victim.OwnerClientId + " carries the flag; disconnecting.");
            NetworkManager.Singleton.DisconnectClient(victim.OwnerClientId);

            if (!await WaitForFlagStateAsync(flag, FlagState.Dropped, 5f))
            {
                Debug.LogError("[MatchTest] T27 flag did not drop after the disconnect.");
                return;
            }

            var playerDeadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < playerDeadline &&
                   PlayerRegistry.GetPlayers().Length > GameConstants.MaxPlayers - 1)
            {
                await Task.Delay(200);
            }

            LogMatch("T27 client left and flag dropped");

            var otherRed = PlayerRegistry.GetPlayers()
                .FirstOrDefault(player => player.OwnerClientId != NetworkManager.ServerClientId &&
                                          player.Team.Value == TeamId.Red);
            if (otherRed != null)
            {
                Debug.Log("[MatchTest] T27b disconnecting the last red player " +
                          otherRed.OwnerClientId + ".");
                NetworkManager.Singleton.DisconnectClient(otherRed.OwnerClientId);
                if (!await WaitForResultAsync(RoundResult.BlueWin, 6f))
                {
                    Debug.LogError("[MatchTest] T27b empty team did not finish with BlueWin.");
                    return;
                }

                LogMatch("T27b empty team finished the round");
            }

            await Task.Delay(2500);
            await NetworkFlow.LeaveGameAsync();
            await Task.Delay(1500);
            Application.Quit();
        }

        private static async Task RunMatchWatchAsync()
        {
            var deadline = Time.realtimeSinceStartup + 90f;
            var lastScene = string.Empty;
            var lastPhase = (MatchPhase)(-1);
            var lastResult = (RoundResult)(-1);
            var lastScore = -1;
            var a06Checked = false;

            while (Time.realtimeSinceStartup < deadline)
            {
                var scene = SceneManager.GetActiveScene().name;
                if (scene != lastScene)
                {
                    lastScene = scene;
                    Debug.Log("[MatchWatch] Scene=" + scene + ".");
                }

                var match = MatchManager.Instance;
                if (match != null)
                {
                    var score = match.BlueCaptures.Value * 100 + match.RedCaptures.Value;
                    if (match.Phase.Value != lastPhase || match.Result.Value != lastResult ||
                        score != lastScore)
                    {
                        lastPhase = match.Phase.Value;
                        lastResult = match.Result.Value;
                        lastScore = score;
                        Debug.Log("[MatchWatch] phase=" + lastPhase + " result=" + lastResult +
                                  " score=" + match.ScoreLine() + ".");
                    }

                    if (!a06Checked && scene == SceneNames.Arena &&
                        match.Phase.Value == MatchPhase.Playing)
                    {
                        a06Checked = true;
                        var loaded = await NetworkSceneLoader.LoadSceneAsync(SceneNames.Arena);
                        Debug.Log("[MatchWatch] A06 client scene-load denied=" + (!loaded) + ".");
                    }
                }

                await Task.Delay(250);
            }
        }

        private static void LogMatch(string label)
        {
            var match = MatchManager.Instance;
            var flag = FlagNetwork.Instance;
            var players = PlayerRegistry.GetPlayers();
            var blue = players.Count(player => player.Team.Value == TeamId.Blue);
            var red = players.Count(player => player.Team.Value == TeamId.Red);
            Debug.Log("[MatchTest] " + label + ": phase=" +
                      (match != null ? match.Phase.Value.ToString() : "none") + " result=" +
                      (match != null ? match.Result.Value.ToString() : "none") + " score=" +
                      (match != null ? match.ScoreLine() : "none") + " players=" + blue + "v" + red +
                      " flag=" + (flag != null ? flag.State.Value.ToString() : "none") + ".");
        }

        private static async Task<bool> WaitForArenaRosterAsync()
        {
            var deadline = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var players = PlayerRegistry.GetPlayers();
                if (SceneManager.GetActiveScene().name == SceneNames.Arena &&
                    players.Length >= GameConstants.MaxPlayers &&
                    players.All(player => player.ArenaReady.Value))
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return false;
        }

        private static async Task<bool> WaitForPlayingAsync(float timeoutSeconds = 45f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (MatchManager.Instance != null &&
                    MatchManager.Instance.Phase.Value == MatchPhase.Playing)
                {
                    return true;
                }

                await Task.Delay(200);
            }

            return false;
        }

        private static async Task<bool> WaitForResultAsync(RoundResult result, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                var match = MatchManager.Instance;
                if (match != null && match.Phase.Value == MatchPhase.Finished &&
                    match.Result.Value == result)
                {
                    return true;
                }

                await Task.Delay(150);
            }

            return false;
        }

        private static async Task<bool> WaitForSceneAsync(string sceneName, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                {
                    return true;
                }

                await Task.Delay(200);
            }

            return false;
        }

        private static async Task<bool> WaitForSessionClearedAsync(float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SessionService.Instance.CurrentSession == null)
                {
                    return true;
                }

                await Task.Delay(200);
            }

            return false;
        }

        private static void LogFlag(string label, FlagNetwork flag, MatchManager match)
        {
            var returnIn = "-";
            if (flag.ReturnAtServerTime.Value > 0d && NetworkManager.Singleton != null)
            {
                returnIn = (flag.ReturnAtServerTime.Value - NetworkManager.Singleton.ServerTime.Time)
                    .ToString("F2");
            }

            var score = match != null ? match.ScoreLine() : "no-score";
            Debug.Log("[FlagTest] " + label + ": state=" + flag.State.Value +
                      " carrier=" + flag.CarrierClientId.Value + " team=" + flag.CarrierTeam.Value +
                      " returnIn=" + returnIn + " pos=" + flag.transform.position.ToString("F2") +
                      " score=" + score + " dropReason=" + FlagDropReason());
        }

        private static string FlagDropReason()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                return "server-only";
            }

            var controller = FlagNetwork.Instance != null
                ? FlagNetwork.Instance.GetComponent<FlagController>()
                : null;
            return controller != null ? controller.LastDropReason : "n/a";
        }

        private static PlayerNetwork FindPlayerByClientId(PlayerNetwork[] players, ulong clientId)
        {
            return players.FirstOrDefault(player => player.OwnerClientId == clientId);
        }

        private static void TeleportPlayer(PlayerNetwork player, Vector3 position)
        {
            if (player == null)
            {
                return;
            }

            var controller = player.GetComponent<CharacterController>();
            var wasEnabled = controller != null && controller.enabled;
            if (wasEnabled)
            {
                controller.enabled = false;
            }

            var networkTransform = player.GetComponent<NetworkTransform>();
            if (networkTransform != null)
            {
                networkTransform.Teleport(position, player.transform.rotation, player.transform.localScale);
            }
            else
            {
                player.transform.position = position;
            }

            if (wasEnabled)
            {
                controller.enabled = true;
            }

            var motor = player.GetComponent<PlayerMotor>();
            if (motor != null)
            {
                motor.ResetVerticalVelocity();
            }

            Debug.Log("[FlagTest] Teleported client " + player.OwnerClientId + " to " + position + ".");
        }

        private static void TeleportToSpawns(PlayerNetwork[] players)
        {
            var blueIndex = 0;
            var redIndex = 0;
            foreach (var player in players)
            {
                if (player.Team.Value == TeamId.Blue)
                {
                    TeleportPlayer(player, new Vector3(-14f, 0.1f, blueIndex++ == 0 ? -2.5f : 2.5f));
                }
                else if (player.Team.Value == TeamId.Red)
                {
                    TeleportPlayer(player, new Vector3(14f, 0.1f, redIndex++ == 0 ? -2.5f : 2.5f));
                }
            }
        }

        private static void AimAt(PlayerCamera camera, Vector3 direction)
        {
            if (camera == null)
            {
                return;
            }

            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                return;
            }

            flat.Normalize();
            var yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            camera.SetAim(yaw, 0f);
        }

        private static void LogStunStates(string label)
        {
            var players = PlayerRegistry.GetPlayers();
            Debug.Log("[StunTest] States " + label + ": " + string.Join(" | ", players.Select(player =>
            {
                var stun = player.GetComponent<PlayerStun>();
                var stunned = stun != null && stun.IsStunned.Value;
                var remaining = stun != null ? stun.RemainingSeconds : 0f;
                return "#" + player.OwnerClientId + " " + player.Team.Value + " stunned=" + stunned +
                       " rem=" + remaining.ToString("F2");
            })));
        }

        private static void ApplyNetworkSimulation(string[] arguments)
        {
            var latencyRaw = GetArgument(arguments, "-latency");
            if (string.IsNullOrWhiteSpace(latencyRaw) || !int.TryParse(latencyRaw, out var latencyMs) ||
                latencyMs <= 0)
            {
                return;
            }

            var jitterMs = 0;
            if (int.TryParse(GetArgument(arguments, "-jitter"), out var parsedJitter))
            {
                jitterMs = parsedJitter;
            }

            var lossPercent = 0;
            if (int.TryParse(GetArgument(arguments, "-loss"), out var parsedLoss))
            {
                lossPercent = parsedLoss;
            }

            var networkManager = Unity.Netcode.NetworkManager.Singleton;
            if (networkManager == null)
            {
                Debug.LogWarning("[DebugFlowDriver] Network simulator skipped: NetworkManager missing.");
                return;
            }

            var simulator = networkManager.GetComponent<NetworkSimulator>();
            if (simulator == null)
            {
                simulator = networkManager.gameObject.AddComponent<NetworkSimulator>();
            }

            simulator.ConnectionPreset = NetworkSimulatorPreset.Create(
                "E3 test " + latencyMs + "ms/" + jitterMs + "ms",
                "Reconciliation test",
                latencyMs,
                jitterMs,
                0,
                lossPercent);
            simulator.enabled = true;

            Debug.Log("[DebugFlowDriver] Network simulator enabled: delay=" + latencyMs + " ms, jitter=" +
                      jitterMs + " ms, loss=" + lossPercent + "%.");
        }

        private static string FormatPositions()
        {
            var players = PlayerRegistry.GetPlayers();
            return string.Join(" | ", players.Select(player =>
                "#" + player.OwnerClientId + " " + player.Team.Value + " (" +
                player.transform.position.x.ToString("F2") + ", " +
                player.transform.position.y.ToString("F2") + ", " +
                player.transform.position.z.ToString("F2") + ")"));
        }

        private static async Task<PlayerNetwork> WaitForLocalPlayerAsync(float timeoutSeconds = 15f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                var local = PlayerRegistry.GetLocalPlayer();
                if (local != null)
                {
                    return local;
                }

                await Task.Delay(200);
            }

            return null;
        }

        private static TeamId ParseTeam(string raw)
        {
            if (raw.Equals("blue", StringComparison.OrdinalIgnoreCase) ||
                raw.Equals("azul", StringComparison.OrdinalIgnoreCase))
            {
                return TeamId.Blue;
            }

            if (raw.Equals("red", StringComparison.OrdinalIgnoreCase) ||
                raw.Equals("rojo", StringComparison.OrdinalIgnoreCase))
            {
                return TeamId.Red;
            }

            return TeamId.None;
        }

        private static string GetArgument(string[] arguments, string name)
        {
            for (var index = 0; index < arguments.Length; index++)
            {
                if (!arguments[index].Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (index + 1 < arguments.Length)
                {
                    return arguments[index + 1];
                }
            }

            return null;
        }

        private static bool HasArgument(string[] arguments, string name)
        {
            return arguments.Any(argument => argument.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
