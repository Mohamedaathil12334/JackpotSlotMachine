using System;

namespace Jackpot
{
    // Distances are in symbol heights. No Unity objects or random draws are needed here.
    public static class ReelMotion
    {
        public const int CellHeight = 96;
        public const float SettleSeconds = 0.14f;

        public static int Travel(int start, int target, int count, int turns)
        {
            return turns * count + (target - start + count) % count;
        }

        public static float Distance(float elapsed, float duration, int steps)
        {
            if (elapsed <= 0f) return 0f;
            if (elapsed >= duration + SettleSeconds) return steps;
            if (elapsed >= duration)
            {
                // About five pixels of spring travel, then back to the exact stop.
                double wave = Math.Sin(Math.PI * (elapsed - duration) / SettleSeconds);
                return steps + 0.055f * (float)(wave * wave);
            }

            // Integrate a speed curve with a short start, steady middle and longer brake.
            const float start = 0.15f;
            const float brake = 0.38f;
            const float area = 1f - (start + brake) / 2f;
            float t = elapsed / duration;
            if (t < start) return steps * t * t / (2f * start * area);
            if (t > 1f - brake) return steps * (1f - (1f - t) * (1f - t) / (2f * brake * area));
            return steps * (t - start / 2f) / area;
        }

        // Rows -1, 0, 1, 2 cover the window even halfway through a move.
        public static int SymbolAt(int start, int passed, int row, int count)
        {
            return (start + passed + row + count) % count;
        }
    }
}
