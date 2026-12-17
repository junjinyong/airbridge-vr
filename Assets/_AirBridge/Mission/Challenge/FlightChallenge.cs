using AirBridge.VR;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("AirBridge.PlayModeTests")]

namespace AirBridge.Mission
{
    internal enum ChallengePhase { Off, FreeFlight, Ready, Countdown, Run, Recovery, Results }

    // Owns the game after the shared lesson. The controller, contact rules and pilot stay live in one scene.
    internal sealed class FlightChallenge
    {
        private readonly MountainCourse course;
        private readonly FlightMission flight;
        private readonly GroundRescuePlayer ground;
        private readonly FlightCamera camera;
        private readonly Transform root;
        private readonly ChallengeEffects effects;
        internal readonly FreeFlightCourse Free;
        internal ChallengePhase Phase { get; private set; }
        internal ChallengeLeaderboard Board { get; set; } = new();
        internal const float RevealSeconds = 4.5f;
        internal int Choice { get; private set; }
        private bool namePending;
        internal string PilotName { get; private set; } = "";
        internal bool Revealed => Phase == ChallengePhase.Results && PhaseTime>=RevealSeconds;
        internal bool EnteringName => Revealed && namePending;
        internal bool ShowMenu => Revealed && !namePending;
        internal bool WaitingForNeutral => Phase == ChallengePhase.Recovery && PhaseTime>=CrashDuration;
        private bool centered;
        private int awarded;
        internal int Passed => Free.Passed;
        internal float SkipProgress { get; private set; }
        internal CoinCourse Coins { get; private set; }
        internal PrecisionLanding Target { get; private set; }
        internal int Crashes { get; private set; }
        internal ChallengeScore Score { get; private set; }
        internal int Points => Mathf.Max(0,(Coins?.Count ?? 0)*ChallengeScore.CoinPoints-Crashes*ChallengeScore.CrashPenalty);
        internal int Countdown { get; private set; }
        internal float PhaseTime => Time.time - transitioned;
        internal bool Recovering => Time.time < immunityUntil;
        private float transitioned, immunityUntil;
        private bool liftArmed, neutral, tookOff;
        private enum SkipButton { None, Brake, Confirm }
        private SkipButton skipping;
        internal bool CanSkipWithBrake => !tookOff && flight.AwaitingLift;
        private const float CrashDuration = 1.55f;
        private const float GraceSeconds = 1f;
        private void Enter(ChallengePhase phase)
        {
            Phase = phase;
            transitioned = Time.time;
        }

        internal FlightChallenge(MountainCourse course, GroundRescuePlayer ground)
        {
            this.course = course;
            this.ground = ground;
            flight = course.flight;
            camera = flight.GetComponent<FlightInput>().cameraView;
            root = new GameObject("Flight Challenge").transform;
            root.SetParent(course.transform, true);
            effects = new ChallengeEffects(root,course.guidance.sharedMaterial);
            Free = new FreeFlightCourse(root, course.guidance.sharedMaterial, flight.launch.position, effects);
            root.gameObject.SetActive(false);
        }

        internal void Close()
        {
            if (Phase == ChallengePhase.Off) return;
            Enter(ChallengePhase.Off);
            ResetRun();
            root.gameObject.SetActive(false);
            course.resident.gameObject.SetActive(true);
            SkipProgress = 0;
        }

        internal void Dispose()
        {
            effects.Dispose();
            Free.Practice?.Dispose();
            Coins?.Dispose();
            Target?.Dispose();
        }

        private void ResetRun(bool recoveringFree=false)
        {
            Crashes = Countdown = Choice = awarded = 0;
            centered = false;
            PilotName = "";
            namePending = false;
            Score = default;
            immunityUntil = 0;
            skipping = SkipButton.None;
            liftArmed = neutral = false;
            SkipProgress = 0;
            if (!recoveringFree) Free.Reset(false);
            Coins?.Reset(false,flight.launch.position);
            Target?.Center.gameObject.SetActive(false);
        }

        internal void StartFree() => Prepare(true);
        internal void StartScore() => Prepare(false);
        private void Prepare(bool free, bool recoveringFree=false)
        {
            Enter(free ? ChallengePhase.FreeFlight : ChallengePhase.Ready);
            ResetRun(recoveringFree);
            if (!recoveringFree) tookOff=false;
            flight.Training.Clear();
            course.ResetCourse();
            course.resident.gameObject.SetActive(false);
            root.gameObject.SetActive(true);
            effects.Clear();
            flight.PrepareLaunch();
            if (free)
            {
                Free.Reset(true,recoveringFree);
                var pad = course.transform.Find("119 drone operations center/Launch apron/Apron");
                flight.Target(flight.launch,pad.GetComponent<Collider>(),false);
                flight.landingRadius = 3.8f;
            }
            else
            {
                Target ??= new PrecisionLanding(root,course);
                Coins ??= new CoinCourse(root,course,Target.Center,effects);
                Target.Center.gameObject.SetActive(true);
                Target.Sight(float.MaxValue);
                Coins.Reset(true,flight.launch.position);
                flight.Target(Target.Center,Target.Ground,false);
                flight.landingRadius = ChallengeScore.Radius;
            }
            flight.LandingCleared = !free;
            camera.ResetMissionView(free);
            ground.Exit(centerFlightView:true);
        }

        internal void Retry() => Prepare(Phase == ChallengePhase.FreeFlight);

        internal bool ReadInput(FlightInput pilot, bool confirm, bool pressed)
        {
            if (Phase == ChallengePhase.Results)
            {
                if (EnteringName)
                {
                    if (pressed) FinishName();
                }
                else if (ShowMenu) SelectResult(pilot,pressed);
                return true;
            }
            if (Phase == ChallengePhase.Run) return flight.State != FlightState.Flying;
            if (Phase == ChallengePhase.Recovery)
            {
                neutral = pilot.FlightNeutral && !confirm && !ground.ResetHeld;
                return true;
            }
            if (Phase == ChallengePhase.Ready)
            {
                float climb = pilot.FlightStick.y;
                if (Mathf.Abs(climb)<.05f) liftArmed = true;
                if (liftArmed && climb>.15f && !pilot.Braking && !ground.ResetHeld)
                {
                    Enter(ChallengePhase.Countdown);
                    Countdown = 3;
                    effects.Note(-5);
                }
                return true;
            }
            if (Phase != ChallengePhase.FreeFlight) return true;
            // Only a fresh press can start a hold. Never borrow time from the other button.
            if (!flight.AwaitingLift) tookOff = true;
            if (ground.ResetHeld || ground.Connecting ||
                (skipping==SkipButton.Confirm && !confirm) ||
                (skipping==SkipButton.Brake && (!pilot.Braking || !CanSkipWithBrake)))
            {
                skipping = SkipButton.None;
                SkipProgress = 0;
            }
            else if (skipping==SkipButton.None)
            {
                if (pressed) skipping=SkipButton.Confirm;
                else if (CanSkipWithBrake && pilot.BrakePressed) skipping=SkipButton.Brake;
            }
            if (skipping!=SkipButton.None)
                SkipProgress = Mathf.Min(1,SkipProgress+Time.unscaledDeltaTime/1.5f);
            if (SkipProgress < 1) return false;
            StartScore();
            return true;
        }

        internal void TypeName(char c)
        {
            if (!EnteringName) return;
            c=char.ToUpperInvariant(c);
            if (c=='\b' && PilotName.Length>0)
                PilotName=PilotName.Substring(0,PilotName.Length-1);
            else if (PilotName.Length<ChallengeLeaderboard.NameLimit && ChallengeLeaderboard.Allowed(c))
                PilotName+=c;
            else return;
            effects.Note(4,.08f);
        }

        internal void FinishName(bool skip=false)
        {
            if (!EnteringName) return;
            if (!skip) Board.NameCurrent(PilotName);
            namePending=false;
            centered=false;
            effects.Note(9,.12f);
        }

        private void SelectResult(FlightInput pilot, bool pressed)
        {
            var stick = pilot.MoveStick;
            float axis = Mathf.Abs(stick.x)>Mathf.Abs(stick.y) ? stick.x : -stick.y;
            if (Mathf.Abs(axis)<.2f) centered = true;
            if (centered && Mathf.Abs(axis)>.55f)
            {
                Choice = (Choice+(axis>0 ? 1 : 2))%3;
                centered = false;
                effects.Note(Choice*2,.12f);
            }
            if (pressed) ActivateResult(Choice);
        }

        internal void ActivateResult(int index)
        {
            if (!ShowMenu || index<0 || index>2) return;
            Choice=index;
            if (Choice==0) StartScore();
            else if (Choice==1) StartFree();
            else course.scenario.StartScenario();
        }

        internal static float StarTime(int index) => 2.75f+index*.48f;

        internal void Tick()
        {
            if (Phase == ChallengePhase.Results)
            {
                if (awarded<Score.Stars && PhaseTime>=StarTime(awarded))
                {
                    effects.Note(5+awarded*4);
                    effects.Note(12+awarded*4,.16f);
                    awarded++;
                }
                if (Board.Record && awarded==Score.Stars && PhaseTime>=4)
                {
                    effects.Note(12);
                    effects.Note(19);
                    awarded++;
                }
                return;
            }
            if (Phase == ChallengePhase.Countdown)
            {
                int remaining = Mathf.CeilToInt(3-PhaseTime);
                if (remaining == Countdown) return;
                Countdown = remaining;
                if (remaining>0) effects.Note(-5);
                else
                {
                    effects.Note(7);
                    effects.Note(12);
                    Enter(ChallengePhase.Run);
                    flight.ReadLaunch(0,false);
                    flight.ReadLaunch(1,false);
                }
                return;
            }
            if (Phase == ChallengePhase.Run)
            {
                if (flight.State == FlightState.Failed)
                {
                    Enter(ChallengePhase.Recovery);
                    Crashes++;
                    neutral = false;
                    course.ClearChallengeWeather();
                    effects.Note(-22,.45f);
                    effects.Note(-21,.3f);
                    return;
                }
                Target.Sight(flight.Distance);
                // The one-second obstacle grace period does not suppress legitimate pickups.
                Coins.Sample(flight.Body.position,flight.Elapsed,true);
                if (flight.State == FlightState.Succeeded)
                {
                    Score = new ChallengeScore(Coins.Count,flight.Elapsed,flight.Distance,Crashes);
                    Board.Submit(Score.Total);
                    namePending=Board.CurrentSlot>=0;
                    Enter(ChallengePhase.Results);
                    course.ClearChallengeWeather();
                    effects.Note(4);
                    effects.Note(7);
                }
                return;
            }
            if (Phase == ChallengePhase.Recovery && PhaseTime>=CrashDuration && neutral)
            {
                flight.RecoverChallenge(Coins.Spawn,Coins.Bearing);
                Coins.Resume(Coins.Spawn);
                Coins.Sample(Coins.Spawn,flight.Elapsed,false);
                camera.ResetLook(camera.UsesHeadTracking ? ground.PilotEye : null);
                immunityUntil = Time.time+GraceSeconds;
                Enter(ChallengePhase.Run);
                effects.Note(5);
                return;
            }
            if (Phase != ChallengePhase.FreeFlight) return;
            if (flight.State == FlightState.Failed) { Prepare(true,true); return; }
            if (flight.State == FlightState.Succeeded) { StartScore(); return; }
            if (flight.AwaitingLift) return;
            tookOff=true;
            Vector3 pos = flight.Body.position;
            if (pos.y - flight.launch.position.y > 2f) flight.LandingCleared = true;
            Free.Sample(pos, Time.time, ground.Eyes);
        }
    }
}
