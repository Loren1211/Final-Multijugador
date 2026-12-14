using System;
using FinalProject.Core;
using FinalProject.Flag;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Game
{
    public sealed class MatchManager : NetworkBehaviour
    {
        public static MatchManager Instance { get; private set; }

        public NetworkVariable<int> BlueCaptures = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> RedCaptures = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<MatchPhase> Phase = new NetworkVariable<MatchPhase>(
            MatchPhase.Waiting, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<double> CountdownEndServerTime = new NetworkVariable<double>(
            -1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<double> RoundEndServerTime = new NetworkVariable<double>(
            -1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<RoundResult> Result = new NetworkVariable<RoundResult>(
            RoundResult.None, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        private float _roundDurationOverride;

        private void Awake()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (!arguments[index].Equals("-autoRoundSeconds", StringComparison.OrdinalIgnoreCase) ||
                    index + 1 >= arguments.Length)
                {
                    continue;
                }

                if (float.TryParse(arguments[index + 1], out var seconds) && seconds > 0f)
                {
                    _roundDurationOverride = seconds;
                    Debug.Log("[MatchManager] Test round duration: " + seconds.ToString("F1") + " s.");
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                Phase.Value = MatchPhase.Waiting;
                CountdownEndServerTime.Value = -1d;
                RoundEndServerTime.Value = -1d;
                Result.Value = RoundResult.None;
                BlueCaptures.Value = 0;
                RedCaptures.Value = 0;
            }

            Debug.Log("[MatchManager] Match state spawned. Phase=" + Phase.Value + " score " +
                      ScoreLine() + ".");
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            var now = NetworkManager.ServerTime.Time;
            switch (Phase.Value)
            {
                case MatchPhase.Waiting:
                    TryStartCountdown(now);
                    break;

                case MatchPhase.Countdown:
                    if (now >= CountdownEndServerTime.Value)
                    {
                        StartRound(now);
                    }

                    break;

                case MatchPhase.Playing:
                    TryFinishForEmptyTeam();
                    if (Phase.Value != MatchPhase.Playing)
                    {
                        break;
                    }

                    if (now >= RoundEndServerTime.Value)
                    {
                        FinishByTime();
                    }

                    break;
            }
        }

        private void TryStartCountdown(double now)
        {
            if (SceneManager.GetActiveScene().name != SceneNames.Arena)
            {
                return;
            }

            var players = PlayerRegistry.GetPlayers();
            if (players.Length < GameConstants.MaxPlayers ||
                Array.Exists(players, player => !player.ArenaReady.Value))
            {
                return;
            }

            BlueCaptures.Value = 0;
            RedCaptures.Value = 0;
            Result.Value = RoundResult.None;
            Phase.Value = MatchPhase.Countdown;
            CountdownEndServerTime.Value = now + GameConstants.CountdownSeconds;
            Debug.Log("[MatchManager] Countdown started: " + GameConstants.CountdownSeconds.ToString("F1") +
                      " s with " + players.Length + " players.");
        }

        private void StartRound(double now)
        {
            Phase.Value = MatchPhase.Playing;
            CountdownEndServerTime.Value = -1d;
            RoundEndServerTime.Value = now + RoundDuration;
            Debug.Log("[MatchManager] Round started. Phase=Playing, ends in " +
                      RoundDuration.ToString("F0") + " s.");
        }

        public void ServerAddCapture(TeamId team)
        {
            if (!IsServer || !IsSpawned || Phase.Value != MatchPhase.Playing)
            {
                return;
            }

            if (team == TeamId.Blue)
            {
                BlueCaptures.Value++;
            }
            else if (team == TeamId.Red)
            {
                RedCaptures.Value++;
            }
            else
            {
                return;
            }

            Debug.Log("[MatchManager] Capture for " + team + ". Score " + ScoreLine() + ".");
            if (Captures(team) >= GameConstants.CapturesToWin)
            {
                Finish(team == TeamId.Blue ? RoundResult.BlueWin : RoundResult.RedWin,
                    "capture limit");
            }
        }

        private void FinishByTime()
        {
            var blue = BlueCaptures.Value;
            var red = RedCaptures.Value;
            if (blue == red)
            {
                Finish(RoundResult.Draw, "time expired with a tie");
            }
            else
            {
                Finish(blue > red ? RoundResult.BlueWin : RoundResult.RedWin,
                    "time expired");
            }
        }

        private void TryFinishForEmptyTeam()
        {
            var players = PlayerRegistry.GetPlayers();
            var blue = 0;
            var red = 0;
            foreach (var player in players)
            {
                if (player.Team.Value == TeamId.Blue)
                {
                    blue++;
                }
                else if (player.Team.Value == TeamId.Red)
                {
                    red++;
                }
            }

            if (blue > 0 && red > 0)
            {
                return;
            }

            if (blue == 0 && red == 0)
            {
                Finish(RoundResult.Draw, "both teams empty");
            }
            else
            {
                Finish(blue > 0 ? RoundResult.BlueWin : RoundResult.RedWin, "empty team");
            }
        }

        private void Finish(RoundResult result, string reason)
        {
            if (!IsServer || !IsSpawned || Phase.Value == MatchPhase.Finished)
            {
                return;
            }

            Phase.Value = MatchPhase.Finished;
            Result.Value = result;
            RoundEndServerTime.Value = -1d;

            var flag = UnityEngine.Object.FindFirstObjectByType<FlagController>();
            if (flag != null)
            {
                flag.ServerResetToCentre();
            }

            Debug.Log("[MatchManager] Round finished (" + reason + "). Result=" + result +
                      " score " + ScoreLine() + ".");
        }

        public void SetTestRoundSeconds(float seconds)
        {
            if (!IsServer || !IsSpawned || seconds <= 0f)
            {
                return;
            }

            _roundDurationOverride = seconds;
            if (Phase.Value == MatchPhase.Playing)
            {
                RoundEndServerTime.Value = NetworkManager.ServerTime.Time + seconds;
            }

            Debug.Log("[MatchManager] Test round duration set to " + seconds.ToString("F1") + " s.");
        }

        public int Captures(TeamId team)
        {
            switch (team)
            {
                case TeamId.Blue:
                    return BlueCaptures.Value;
                case TeamId.Red:
                    return RedCaptures.Value;
                default:
                    return 0;
            }
        }

        private float RoundDuration =>
            _roundDurationOverride > 0f ? _roundDurationOverride : GameConstants.RoundDurationSeconds;

        public string ScoreLine()
        {
            return "blue=" + BlueCaptures.Value + " red=" + RedCaptures.Value;
        }
    }
}
