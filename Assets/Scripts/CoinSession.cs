using System;
using System.Collections.Generic;

namespace Jackpot
{
    // This order matches slot-symbol1.png through slot-symbol4.png.
    public enum SlotSymbol { Seven, Cherry, Bell, Bar, Unknown }

    /// <summary>Virtual credits for one play session. No Unity or UI dependencies.</summary>
    public sealed class CoinSession
    {
        public const int StartingCoins = 500;
        public const int MinimumBet = 10;
        public static readonly IReadOnlyList<int> Bets = Array.AsReadOnly(new[] { MinimumBet, 50, 100 });

        public long Balance { get; private set; } = StartingCoins;
        public int Bet { get; private set; } = MinimumBet;
        public bool InProgress { get; private set; }
        public bool OutOfCoins => !InProgress && Balance < MinimumBet;
        public int LastStake { get; private set; }
        public int LastPayout { get; private set; }

        public static int Multiplier(SlotSymbol symbol)
        {
            switch (symbol)
            {
                case SlotSymbol.Seven: return 30;
                case SlotSymbol.Bar: return 15;
                case SlotSymbol.Bell: return 10;
                case SlotSymbol.Cherry: return 5;
                default: return 0;
            }
        }

        public bool TrySelectBet(int value)
        {
            if (InProgress || Balance < value) return false;
            foreach (int allowed in Bets)
            {
                if (allowed != value) continue;
                Bet = value;
                return true;
            }
            return false;
        }

        public bool TryBegin()
        {
            if (InProgress || Balance < Bet) return false;
            InProgress = true;
            LastStake = Bet;
            LastPayout = 0;
            Balance -= LastStake;
            return true;
        }

        public bool TrySettle(SlotSymbol left, SlotSymbol middle, SlotSymbol right)
        {
            if (!InProgress) return false;

            // The multiplier includes the stake. The stake was already paid at spin start.
            bool match = left == middle && middle == right;
            LastPayout = match ? LastStake * Multiplier(left) : 0;
            Balance += LastPayout;
            InProgress = false;
            if (Bet > Balance) Bet = MinimumBet;
            return true;
        }

        public bool TryRestart()
        {
            if (!OutOfCoins) return false;
            Balance = StartingCoins;
            Bet = MinimumBet;
            LastPayout = LastStake = 0;
            return true;
        }
    }
}
