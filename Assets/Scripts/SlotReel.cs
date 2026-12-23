using UnityEngine;
using UnityEngine.UI;

namespace Jackpot
{
    [RequireComponent(typeof(RectMask2D))]
    public sealed class SlotReel : MonoBehaviour
    {
        [SerializeField] private Sprite[] strip;
        [SerializeField] private Image[] cells;
        [SerializeField, Min(1)] private int turns = 3;
        [SerializeField, Min(0.1f)] private float duration = 1.4f;

        private int current;
        private int target;
        private int steps;
        private bool moving;

        public Sprite CenterSymbol => strip[current];

        private void Awake() => Draw(0f);

        public void BeginSpin()
        {
            // One independent draw per reel. Frame rate never changes the result.
            target = Random.Range(0, strip.Length);
            steps = ReelMotion.Travel(current, target, strip.Length, turns);
            moving = true;
        }

        public bool Advance(float elapsed)
        {
            if (!moving) return false;
            if (elapsed >= duration + ReelMotion.SettleSeconds)
            {
                Finish();
                return false;
            }

            Draw(ReelMotion.Distance(elapsed, duration, steps));
            return true;
        }

        public void Finish()
        {
            if (!moving) return;
            current = target;
            moving = false;
            Draw(0f);
        }

        private void Draw(float distance)
        {
            int passed = Mathf.FloorToInt(distance);
            float fraction = distance - passed;
            for (int i = 0; i < cells.Length; i++)
            {
                int row = i - 1;
                Sprite symbol = strip[ReelMotion.SymbolAt(current, passed, row, strip.Length)];
                Image cell = cells[i];
                if (cell.sprite != symbol) cell.sprite = symbol;
                cell.rectTransform.anchoredPosition =
                    new Vector2(0f, (row - fraction) * ReelMotion.CellHeight);
            }
        }
    }
}
