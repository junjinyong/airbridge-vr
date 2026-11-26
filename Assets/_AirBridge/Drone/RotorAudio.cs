using UnityEngine;

namespace AirBridge.Drone
{
    [RequireComponent(typeof(AudioSource), typeof(QuadcopterPid))]
    public sealed class RotorAudio : MonoBehaviour
    {
        private AudioSource motor;
        private QuadcopterPid aircraft;

        private void Awake()
        {
            motor = GetComponent<AudioSource>();
            aircraft = GetComponent<QuadcopterPid>();
        }

        private void Update()
        {
            float thrust = 0;
            foreach (float force in aircraft.RotorForces) thrust += force;
            float load = Mathf.Clamp01(thrust / (4 * aircraft.maximumRotorForce));
            float targetVolume = aircraft.Running ? .22f + .22f * load : 0;
            if (aircraft.Running && !motor.isPlaying) motor.Play();
            motor.volume = Mathf.MoveTowards(motor.volume, targetVolume, 1.4f * Time.deltaTime);
            motor.pitch = Mathf.MoveTowards(motor.pitch, .76f + .55f * load + .12f * aircraft.Command.y, Time.deltaTime);
            if (!aircraft.Running && motor.volume == 0 && motor.isPlaying) motor.Stop();
        }
    }
}
