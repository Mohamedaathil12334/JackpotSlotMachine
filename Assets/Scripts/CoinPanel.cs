using System;
using UnityEngine;
using UnityEngine.UI;

namespace Jackpot
{
    /// <summary>Displays the session and connects the center-line sprites to the paytable.</summary>
    public sealed class CoinPanel : MonoBehaviour
    {
        [SerializeField] private Sprite[] symbols;
        [SerializeField] private Button[] betButtons;
        [SerializeField] private Text[] betLabels;
        [SerializeField] private Image[] payoutRows;
        [SerializeField] private Text balance;
        [SerializeField] private Text headline;
        [SerializeField] private Text detail;

        private readonly CoinSession session = new CoinSession();
        private static readonly Color Gold = new Color32(255, 207, 96, 255);
        private static readonly Color Ink = new Color32(29, 18, 71, 255);
        private static readonly Color Indigo = new Color32(61, 49, 118, 255);
        private static readonly Color Ice = new Color32(144, 232, 255, 255);
        public bool OutOfCoins => session.OutOfCoins;

        private void Awake()
        {
            // Buttons live on this panel, so register each handler only once.
            for (int i = 0; i < betButtons.Length; i++)
            {
                int amount = CoinSession.Bets[i];
                betButtons[i].onClick.AddListener(() => ChooseBet(amount));
            }
            ShowReady();
        }

        private void ChooseBet(int amount)
        {
            if (session.TrySelectBet(amount)) ShowReady();
        }

        private void ShowReady()
        {
            Render("READY", $"Bet  {session.Bet} G", Ice);
        }

        public bool BeginSpin()
        {
            if (!session.TryBegin()) return false;
            Render("SPINNING", $"Bet  {session.LastStake} G", Ice);
            return true;
        }

        private SlotSymbol Identify(Sprite symbol)
        {
            if (symbol == null) return SlotSymbol.Unknown;
            int index = Array.IndexOf(symbols, symbol);
            return index < 0 ? SlotSymbol.Unknown : (SlotSymbol)index;
        }

        public void Settle(Sprite left, Sprite middle, Sprite right)
        {
            SlotSymbol first = Identify(left);
            if (!session.TrySettle(first, Identify(middle), Identify(right))) return;

            if (session.LastPayout > 0)
            {
                Render($"+{session.LastPayout} G", $"{session.LastStake} G  x  {CoinSession.Multiplier(first)}",
                    Gold, first);
            }
            else if (session.OutOfCoins)
            {
                Render("OUT OF COINS", "Start a new game", Gold);
            }
            else
            {
                string message = session.Bet == session.LastStake
                    ? $"Paid 0 G   /   Bet {session.LastStake} G" : $"Next bet  {session.Bet} G";
                Render("NO MATCH", message, Color.white);
            }
        }

        public void Restart()
        {
            if (session.TryRestart()) ShowReady();
        }

        private void Render(string title, string message, Color tint, SlotSymbol win = SlotSymbol.Unknown)
        {
            balance.text = $"{session.Balance} G";
            headline.text = title;
            headline.color = tint;
            detail.text = message;
            for (int i = 0; i < betButtons.Length; i++)
            {
                int amount = CoinSession.Bets[i];
                bool selected = !session.OutOfCoins && amount == session.Bet;
                betButtons[i].interactable = !session.InProgress && session.Balance >= amount;
                betButtons[i].targetGraphic.color = selected ? Gold : Indigo;
                betLabels[i].color = selected ? Ink :
                    session.Balance < amount ? new Color32(160, 150, 195, 255) : Color.white;
            }
            for (int i = 0; i < payoutRows.Length; i++)
                payoutRows[i].color = i == (int)win ? new Color32(98, 63, 125, 255) : Color.clear;
        }
    }
}
