using System;
using UnityEngine;
using UnityEngine.UI;

namespace Jackpot
{
    public sealed class ReelSpinner : MonoBehaviour
    {
        [SerializeField] private SlotReel[] reels;
        [SerializeField] private Button spinButton;
        [SerializeField] private Text spinLabel;
        private float elapsed;

        public bool IsSpinning { get; private set; }
        public event Action<Sprite, Sprite, Sprite> SpinCompleted;

        private void OnEnable() => spinButton.onClick.AddListener(Spin);

        private void OnDisable()
        {
            spinButton.onClick.RemoveListener(Spin);
            if (!IsSpinning) return;
            foreach (SlotReel reel in reels) reel.Finish();
            SetBusy(false);
        }

        public void Spin()
        {
            if (!isActiveAndEnabled || IsSpinning) return;
            SetBusy(true);
            elapsed = 0f;
            foreach (SlotReel reel in reels) reel.BeginSpin();
        }

        private void Update()
        {
            if (!IsSpinning) return;
            elapsed += Time.deltaTime;
            bool moving = false;
            // Each reel must advance, even when a previous one is still moving.
            foreach (SlotReel reel in reels)
                if (reel.Advance(elapsed)) moving = true;

            if (moving) return;
            SetBusy(false);
            // The payout system can subscribe here. Compare the three center sprites.
            SpinCompleted?.Invoke(reels[0].CenterSymbol, reels[1].CenterSymbol, reels[2].CenterSymbol);
        }

        private void SetBusy(bool busy)
        {
            IsSpinning = busy;
            spinButton.interactable = !busy;
            spinLabel.text = busy ? "SPINNING" : "SPIN";
        }
    }
}
