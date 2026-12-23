using System;
using UnityEditor;
using UnityEngine;

namespace Jackpot.Editor
{
    // These checks use isolated virtual balances. They never change a live spin or the scene.
    public static class JackpotPayoutChecks
    {
        [MenuItem("Tools/Jackpot/Verify Payouts")]
        public static void Verify()
        {
            int[] expected = { 30, 5, 10, 15 };
            int wins = 0, cases = 0;
            foreach (int stake in new[] { 10, 50, 100 })
            for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            for (int c = 0; c < 4; c++)
            {
                var game = new CoinSession();
                Require(game.TrySelectBet(stake) && game.TryBegin(), "Starting a spin");
                Require(game.Balance == 500 - stake, "Single debit");
                Require(!game.TryBegin() && !game.TrySelectBet(10), "Bet lock");
                int prize = (a == b && b == c) ? stake * expected[a] : 0;
                Require(game.TrySettle((SlotSymbol)a, (SlotSymbol)b, (SlotSymbol)c), "Settlement");
                Require(!game.TrySettle(SlotSymbol.Seven, SlotSymbol.Seven, SlotSymbol.Seven), "Duplicate result");
                Require(game.LastPayout == prize && game.Balance == 500 - stake + prize,
                    $"Result {a}/{b}/{c} at {stake} G");
                if (game.LastPayout != 0) wins++;
                cases++;
            }
            Require(cases == 192 && wins == 12, "Win count");

            var low = new CoinSession();
            Require(!low.TrySelectBet(-10) && !low.TrySelectBet(0) && !low.TrySelectBet(25), "Invalid bets");
            Lose(low, 10);
            for (int i = 0; i < 4; i++) Lose(low, 100);
            Require(low.Balance == 90 && low.Bet == 10 && !low.TrySelectBet(100), "Insufficient credit");
            Lose(low, 50);
            for (int i = 0; i < 3; i++) Lose(low, 10);
            Require(low.TryBegin() && !low.OutOfCoins && !low.TryRestart(), "Last stake in flight");
            low.TrySettle(SlotSymbol.Cherry, SlotSymbol.Cherry, SlotSymbol.Cherry);
            Require(low.Balance == 50 && !low.OutOfCoins, "Last stake win");
            Lose(low, 50);
            Require(low.OutOfCoins && !low.TryBegin(), "Empty balance");
            Require(low.TryRestart() && low.Balance == 500 && low.Bet == 10 && !low.TryRestart(), "New game");
            Debug.Log("Payout checks passed: 192 combinations, 12 wins, 180 misses, credit guards and restart.");
        }

        private static void Lose(CoinSession game, int stake)
        {
            Require(game.TrySelectBet(stake) && game.TryBegin(), "Placing test bet");
            Require(game.TrySettle(SlotSymbol.Seven, SlotSymbol.Bell, SlotSymbol.Seven), "Miss");
        }

        private static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException("Payout check failed: " + description);
        }
    }
}
