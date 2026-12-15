using System.Collections;
using UnityEngine;

namespace AirBridge.Mission
{
    /// <summary>Plays authored transmissions and remembers the clue already received for each stage.</summary>
    public sealed class MountainRadio : MonoBehaviour
    {
        private MountainCourse course;
        private MountainOrder order;
        private AudioSource source;
        private Coroutine transmission;
        private int heardHints;
        private float clearAt;
        public string Caption { get; private set; }
        internal bool IsTransmitting => transmission != null || source.isPlaying;

        internal void Initialize(MountainCourse owner, MountainOrder lines)
        {
            course = owner;
            order = lines;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        public void Brief() => Play(order.briefing);
        public void ConfirmFirstReceipt() => Play(order.firstReceipt);
        public void ConfirmDelivery() => Play(order.delivered);

        internal bool AnnounceValley()
        {
            if (IsTransmitting) return false;
            Play(order.valleyClearance);
            return true;
        }

        public void ReplayOrder()
        {
            if (course.flight.State != FlightState.Flying) return;
            Play(course.DeliveredCount == 0 ? order.firstOrder : order.secondOrder);
        }

        public void RequestHint()
        {
            if (transmission != null || course.flight.State != FlightState.Flying || !course.flight.controller.Running) return;
            int stage = !course.Searching ? 0 : course.flight.HeightAboveGround < 14f ? 1 :
                course.DeliveredCount == 0 ? 2 : 3;
            MountainTransmission clue = stage switch
            {
                0 => order.passHint,
                1 => order.approachHint,
                2 => order.firstHint,
                _ => order.secondHint
            };
            if (clue == null) return;
            if ((heardHints & (1 << stage)) != 0)
            {
                Caption = clue.text;
                clearAt = Time.unscaledTime + 5f;
                return;
            }
            transmission = StartCoroutine(Exchange(stage, clue));
        }

        private void Play(MountainTransmission line)
        {
            if (line == null || transmission != null) return;
            transmission = StartCoroutine(Exchange(-1, line));
        }

        private IEnumerator Exchange(int hint, MountainTransmission line)
        {
            if (hint >= 0 && order.request != null)
            {
                yield return Speak(order.request);
                Caption = "119   |   WAITING FOR REPLY";
                yield return new WaitForSecondsRealtime(.65f);
            }
            yield return Speak(line);
            if (hint >= 0) heardHints |= 1 << hint;
            clearAt = Time.unscaledTime + 2.5f;
            transmission = null;
        }

        private IEnumerator Speak(MountainTransmission line)
        {
            Caption = line.text;
            var clip = RescueCatalog.Audio(line.clip);
            if (clip) source.PlayOneShot(clip);
            yield return new WaitForSecondsRealtime(clip ? clip.length : 2f);
        }

        private void Update()
        {
            if (transmission == null && Time.unscaledTime >= clearAt) Caption = null;
        }

        public void Stop()
        {
            if (transmission != null) StopCoroutine(transmission);
            transmission = null;
            source.Stop();
            Caption = null;
        }

        public void Clear()
        {
            Stop();
            heardHints = 0;
        }
    }
}
