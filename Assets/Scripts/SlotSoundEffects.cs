using UnityEngine;

namespace Jackpot
{
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public sealed class SlotSoundEffects : MonoBehaviour
    {
        [SerializeField] private AudioClip spin;
        [SerializeField] private AudioClip stop;
        [SerializeField] private AudioClip win;
        [SerializeField] private float firstStop = 1.4f;
        [SerializeField] private float secondStop = 1.8f;

        private ReelSpinner spinner;
        private AudioSource output;
        private bool rolling;
        private float elapsed;
        private int stops;

        private void Awake()
        {
            spinner = GetComponentInParent<ReelSpinner>();
            output = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (spinner != null) spinner.SpinCompleted += Finish;
        }

        private void OnDisable()
        {
            if (spinner != null) spinner.SpinCompleted -= Finish;
            rolling = false;
            if (output != null) output.Stop();
        }

        private void LateUpdate()
        {
            // Follow an accepted spin, never a rejected click or a restart.
            if (spinner == null || !spinner.IsSpinning) return;
            if (!rolling)
            {
                rolling = true;
                stops = 0;
                elapsed = 0;
                Play(spin, 0.42f);
            }
            elapsed += Time.deltaTime;
            if (stops == 0 && elapsed >= firstStop + ReelMotion.SettleSeconds)
            {
                Play(stop, 0.52f);
                stops++;
            }
            if (stops == 1 && elapsed >= secondStop + ReelMotion.SettleSeconds)
            {
                Play(stop, 0.52f);
                stops++;
            }
        }

        private void Finish(Sprite left, Sprite middle, Sprite right)
        {
            rolling = false;
            if (!isActiveAndEnabled || !spinner.isActiveAndEnabled) return;
            output.Stop();
            Play(stop, 0.44f);
            if (left != null && left == middle && middle == right)
                Play(win, 0.7f);
        }

        private void Play(AudioClip clip, float gain)
        {
            if (clip != null) output.PlayOneShot(clip, gain);
        }
    }
}
