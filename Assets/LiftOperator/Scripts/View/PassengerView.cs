using UnityEngine;

namespace LiftOperator
{
    public sealed class PassengerView : MonoBehaviour
    {
        public Transform gazePoint;
        public Animation movement;
        public GameObject ordinaryCoat, redCoat;
        public GameObject[] festivalMasks;
        public Flower[] flowers;
        public Renderer screen;
        public Material[] channels;
        public Material elevator, off;
        public SkinnedMeshRenderer face;
        readonly float[] levels = new float[128];

        public void Speak(AudioSource source)
        {
            if (!face) return;
            StopAllCoroutines();
            StartCoroutine(AnimateLips(source, source.clip));
        }

        System.Collections.IEnumerator AnimateLips(AudioSource source, AudioClip clip)
        {
            float opening = 0;
            while (source && source.clip == clip && (source.isPlaying || AudioListener.pause))
            {
                if (!AudioListener.pause)
                {
                    source.GetOutputData(levels, 0);
                    float sum = 0;
                    foreach (float sample in levels) sum += Mathf.Abs(sample);
                    opening = Mathf.Lerp(opening, Mathf.Min(94, sum * 7), Time.deltaTime * 20);
                    face.SetBlendShapeWeight(0, opening);
                }
                yield return null;
            }
            face.SetBlendShapeWeight(0, 0);
        }

        public bool AllMasked
        {
            get
            {
                foreach (var mask in festivalMasks)
                    if (!mask || !mask.activeSelf) return false;
                return true;
            }
        }

        public int LivingFlowers
        {
            get
            {
                int count = 0;
                foreach (var flower in flowers)
                    if (flower && flower.isAlive) count++;
                return count;
            }
        }

        public void Dress(bool inRed)
        {
            if (!redCoat) return;
            ordinaryCoat.SetActive(!inRed);
            redCoat.SetActive(inRed);
        }

        public void ShowTV(RideClock ride)
        {
            if (!screen) return;
            var channel = channels[(int)(ride.Elapsed * 6) % channels.Length];
            screen.sharedMaterial = ride.ScreenOn ? (ride.ElevatorFrame ? elevator : channel) : off;
        }
    }
}
