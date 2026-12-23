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
        private CoinPanel coins;
        private float elapsed;

        public bool IsSpinning { get; private set; }
        public event Action<Sprite, Sprite, Sprite> SpinCompleted;

        // The original ReelRig prefab still works on its own for animation tests.
        private void Awake() => coins = GetComponentInChildren<CoinPanel>(true);

        private void OnEnable() => spinButton.onClick.AddListener(HandleButton);

        private void OnDisable()
        {
            spinButton.onClick.RemoveListener(HandleButton);
            if (!IsSpinning) return;
            // An interrupted spin keeps its existing draws and settles exactly once.
            foreach (SlotReel reel in reels) reel.Finish();
            CompleteSpin();
        }

        private void HandleButton()
        {
            if (coins == null || !coins.OutOfCoins)
            {
                Spin();
                return;
            }
            coins.Restart();
            SetBusy(false);
        }

        public void Spin()
        {
            if (!isActiveAndEnabled || IsSpinning) return;
            if (coins != null && !coins.BeginSpin()) return;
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

            if (!moving) CompleteSpin();
        }

        private void CompleteSpin()
        {
            Sprite left = reels[0].CenterSymbol;
            Sprite middle = reels[1].CenterSymbol;
            Sprite right = reels[2].CenterSymbol;
            if (coins != null) coins.Settle(left, middle, right);
            SetBusy(false);
            SpinCompleted?.Invoke(left, middle, right);
        }

        private void SetBusy(bool busy)
        {
            IsSpinning = busy;
            spinButton.interactable = !busy;
            spinLabel.text = busy ? "SPINNING" :
                coins != null && coins.OutOfCoins ? "NEW GAME" : "SPIN";
        }
    }
}
