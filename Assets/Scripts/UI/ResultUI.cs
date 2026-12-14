using FinalProject.Core;
using FinalProject.Game;
using FinalProject.Network;
using FinalProject.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.UI
{
    public sealed class ResultUI : MonoBehaviour
    {
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text hintText;
        [SerializeField] private Button returnButton;

        private bool _shown;
        private bool _returning;

        private void Start()
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }

            if (returnButton != null)
            {
                returnButton.onClick.AddListener(RequestReturnToMenu);
            }
        }

        private void OnDestroy()
        {
            if (returnButton != null)
            {
                returnButton.onClick.RemoveListener(RequestReturnToMenu);
            }
        }

        private void Update()
        {
            var match = MatchManager.Instance;
            if (match == null)
            {
                return;
            }

            if (match.Phase.Value == MatchPhase.Finished)
            {
                if (!_shown)
                {
                    Show(match);
                }
            }
            else if (_shown)
            {
                _shown = false;
                if (resultPanel != null)
                {
                    resultPanel.SetActive(false);
                }
            }
        }

        private void Show(MatchManager match)
        {
            _shown = true;
            var isServer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            var local = PlayerRegistry.GetLocalPlayer();
            var localTeam = local != null ? local.Team.Value : TeamId.None;
            var result = match.Result.Value;

            if (titleText != null)
            {
                titleText.text = TitleFor(result, localTeam);
                titleText.color = ColorFor(result, localTeam);
            }

            if (subtitleText != null)
            {
                subtitleText.text = "AZUL " + match.BlueCaptures.Value + "   -   " +
                                    match.RedCaptures.Value + " ROJO";
            }

            if (hintText != null)
            {
                hintText.text = isServer
                    ? "Podés volver al menú para crear otra sala."
                    : "Esperando a que el Host vuelva al menú...";
            }

            if (returnButton != null)
            {
                returnButton.gameObject.SetActive(isServer);
                returnButton.interactable = isServer && !_returning;
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
            }

            Debug.Log("[ResultUI] Result shown: " + result + " for local team " + localTeam +
                      " (server=" + isServer + ").");
        }

        public void RequestReturnToMenu()
        {
            if (_returning)
            {
                return;
            }

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                Debug.LogWarning("[ResultUI] Only the Host can return everyone to the menu.");
                return;
            }

            _returning = true;
            if (returnButton != null)
            {
                returnButton.interactable = false;
            }

            if (hintText != null)
            {
                hintText.text = "Volviendo al menú...";
            }

            Debug.Log("[ResultUI] Host requested the synchronized return to MainMenu.");
            _ = ReturnAsync();
        }

        private async System.Threading.Tasks.Task ReturnAsync()
        {
            try
            {
                await NetworkFlow.LeaveGameAsync();
                Debug.Log("[ResultUI] Return flow completed.");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                _returning = false;
                if (returnButton != null)
                {
                    returnButton.interactable = true;
                }
            }
        }

        private static string TitleFor(RoundResult result, TeamId localTeam)
        {
            switch (result)
            {
                case RoundResult.BlueWin:
                    return localTeam == TeamId.Blue ? "¡VICTORIA!" :
                        localTeam == TeamId.Red ? "DERROTA" : "GANÓ AZUL";
                case RoundResult.RedWin:
                    return localTeam == TeamId.Red ? "¡VICTORIA!" :
                        localTeam == TeamId.Blue ? "DERROTA" : "GANÓ ROJO";
                case RoundResult.Draw:
                    return "EMPATE";
                default:
                    return "FIN DE LA PARTIDA";
            }
        }

        private static Color ColorFor(RoundResult result, TeamId localTeam)
        {
            if (result == RoundResult.Draw)
            {
                return new Color(1f, 0.85f, 0.35f);
            }

            var won = (result == RoundResult.BlueWin && localTeam == TeamId.Blue) ||
                      (result == RoundResult.RedWin && localTeam == TeamId.Red);
            return won ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.45f, 0.45f);
        }
    }
}
