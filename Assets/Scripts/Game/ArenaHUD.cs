using FinalProject.Core;
using FinalProject.Flag;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Game
{
    public sealed class ArenaHUD : MonoBehaviour
    {
        [SerializeField] private Text teamText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text flagText;
        [SerializeField] private Text captureBanner;

        private float _bannerUntil;
        private Color _bannerColor = Color.white;
        private string _lastTimerText;
        private Color _lastTimerColor = Color.clear;
        private MatchPhase _lastTimerPhase = (MatchPhase)(-2);
        private int _lastTimerValue = int.MinValue;
        private bool _lastScoreAvailable;
        private int _lastBlueScore = int.MinValue;
        private int _lastRedScore = int.MinValue;
        private bool _lastFlagAvailable;
        private FlagState _lastFlagState = (FlagState)(-2);
        private TeamId _lastFlagTeam = (TeamId)(-1);
        private int _lastFlagSeconds = int.MinValue;

        private void OnEnable()
        {
            FlagNetwork.EventReceived += HandleFlagEvent;
        }

        private void OnDisable()
        {
            FlagNetwork.EventReceived -= HandleFlagEvent;
        }

        private void Start()
        {
            PlayerRegistry.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            PlayerRegistry.Changed -= Refresh;
        }

        private void Update()
        {
            RefreshTimer();
            RefreshScore();
            RefreshFlag();
            RefreshBanner();
        }

        private void Refresh()
        {
            if (teamText == null)
            {
                return;
            }

            var local = PlayerRegistry.GetLocalPlayer();
            if (local == null)
            {
                teamText.text = "Tu equipo: --";
                teamText.color = Color.white;
                return;
            }

            teamText.text = "Tu equipo: " + TeamName(local.Team.Value);
            teamText.color = TeamColor(local.Team.Value);
        }

        private void RefreshTimer()
        {
            if (timerText == null)
            {
                return;
            }

            var match = MatchManager.Instance;
            var networkManager = NetworkManager.Singleton;
            var phase = match != null && networkManager != null ? match.Phase.Value : (MatchPhase)(-1);
            var value = int.MinValue;

            if (match != null && networkManager != null)
            {
                var now = networkManager.ServerTime.Time;
                switch (phase)
                {
                    case MatchPhase.Countdown:
                        value = Mathf.Max(0, Mathf.CeilToInt(
                            (float)(match.CountdownEndServerTime.Value - now)));
                        break;

                    case MatchPhase.Playing:
                        value = Mathf.Max(0, Mathf.CeilToInt(
                            (float)(match.RoundEndServerTime.Value - now)));
                        break;

                    case MatchPhase.Finished:
                        value = 0;
                        break;

                    default:
                        value = Mathf.RoundToInt(GameConstants.RoundDurationSeconds);
                        break;
                }
            }

            if (phase == _lastTimerPhase && value == _lastTimerValue)
            {
                return;
            }

            _lastTimerPhase = phase;
            _lastTimerValue = value;

            string text;
            Color color;
            switch (phase)
            {
                case MatchPhase.Countdown:
                    text = value > 0 ? value.ToString() : "¡YA!";
                    color = new Color(1f, 0.9f, 0.45f);
                    break;

                case MatchPhase.Playing:
                    text = FormatClock(value);
                    color = value <= 30 ? new Color(1f, 0.6f, 0.35f) : Color.white;
                    break;

                case MatchPhase.Finished:
                    text = "FIN";
                    color = new Color(1f, 0.85f, 0.35f);
                    break;

                case MatchPhase.Waiting:
                    text = FormatClock(value);
                    color = Color.white;
                    break;

                default:
                    text = "--:--";
                    color = Color.white;
                    break;
            }

            if (text != _lastTimerText)
            {
                _lastTimerText = text;
                timerText.text = text;
            }

            if (color != _lastTimerColor)
            {
                _lastTimerColor = color;
                timerText.color = color;
            }
        }

        private static string FormatClock(int totalSeconds)
        {
            var minutes = totalSeconds / 60;
            var seconds = totalSeconds % 60;
            return minutes.ToString("00") + ":" + seconds.ToString("00");
        }

        private void RefreshScore()
        {
            if (scoreText == null)
            {
                return;
            }

            var match = MatchManager.Instance;
            var available = match != null;
            var blue = available ? match.BlueCaptures.Value : 0;
            var red = available ? match.RedCaptures.Value : 0;
            if (available == _lastScoreAvailable && blue == _lastBlueScore && red == _lastRedScore)
            {
                return;
            }

            _lastScoreAvailable = available;
            _lastBlueScore = blue;
            _lastRedScore = red;
            scoreText.text = available
                ? "AZUL " + blue + "   -   " + red + " ROJO"
                : "AZUL 0   -   0 ROJO";
        }

        private void RefreshFlag()
        {
            if (flagText == null)
            {
                return;
            }

            var flag = FlagNetwork.Instance;
            var available = flag != null;
            var state = available ? flag.State.Value : (FlagState)(-1);
            var team = available ? flag.CarrierTeam.Value : (TeamId)(-1);
            var seconds = 0;
            if (available && state == FlagState.Dropped && NetworkManager.Singleton != null)
            {
                var now = NetworkManager.Singleton.ServerTime.Time;
                seconds = Mathf.Max(0, Mathf.CeilToInt(
                    (float)(flag.ReturnAtServerTime.Value - now)));
            }

            if (available == _lastFlagAvailable && state == _lastFlagState &&
                team == _lastFlagTeam && seconds == _lastFlagSeconds)
            {
                return;
            }

            _lastFlagAvailable = available;
            _lastFlagState = state;
            _lastFlagTeam = team;
            _lastFlagSeconds = seconds;

            string text;
            Color color;
            if (!available)
            {
                text = "Bandera: --";
                color = Color.white;
            }
            else
            {
                switch (state)
                {
                    case FlagState.AtCenter:
                        text = "Bandera en el centro";
                        color = new Color(1f, 0.85f, 0.25f);
                        break;

                    case FlagState.Carried:
                        text = "Bandera llevada por " + TeamName(team);
                        color = TeamColor(team);
                        break;

                    case FlagState.Dropped:
                        text = "Bandera en el piso: " + seconds + " s";
                        color = new Color(1f, 0.6f, 0.35f);
                        break;

                    default:
                        text = "La bandera vuelve al centro...";
                        color = new Color(0.75f, 0.85f, 1f);
                        break;
                }
            }

            flagText.text = text;
            flagText.color = color;
        }

        private void RefreshBanner()
        {
            if (captureBanner == null)
            {
                return;
            }

            var match = MatchManager.Instance;
            var remaining = match != null && match.Phase.Value == MatchPhase.Finished
                ? 0f
                : _bannerUntil - Time.time;
            var alpha = remaining > 0f ? Mathf.Clamp01(remaining / 0.5f) : 0f;
            var current = captureBanner.color;
            if (Mathf.Abs(current.a - alpha) <= 0.01f)
            {
                return;
            }

            current = _bannerColor;
            current.a = alpha;
            captureBanner.color = current;
        }

        private void HandleFlagEvent(FlagEvent flagEvent, TeamId team, ulong carrierClientId)
        {
            if (captureBanner == null)
            {
                return;
            }

            switch (flagEvent)
            {
                case FlagEvent.PickedUp:
                    captureBanner.text = "Bandera tomada por " + TeamName(team);
                    _bannerColor = TeamColor(team);
                    break;

                case FlagEvent.Dropped:
                    captureBanner.text = "¡Bandera suelta!";
                    _bannerColor = new Color(1f, 0.65f, 0.3f);
                    break;

                case FlagEvent.Returned:
                    captureBanner.text = "La bandera volvió al centro";
                    _bannerColor = new Color(1f, 0.85f, 0.3f);
                    break;

                case FlagEvent.Captured:
                    captureBanner.text = "¡" + TeamName(team) + " captura!";
                    _bannerColor = TeamColor(team);
                    break;
            }

            _bannerUntil = Time.time + 2.2f;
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
                    return new Color(0.45f, 0.65f, 1f);
                case TeamId.Red:
                    return new Color(1f, 0.5f, 0.5f);
                default:
                    return Color.white;
            }
        }
    }
}
