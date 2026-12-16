using System;
using System.Collections;
using AirBridge.VR;
using UnityEngine;

namespace AirBridge.Mission
{
    internal enum InputOverlayMode { Off, TrainingOnly, Auto, Always }

    // Session settings belong to the operator, not the current attempt.
    internal sealed class PreflightOptions
    {
        internal bool GentleTurn, LargeCaptions;
        internal bool ChaseView, SnapTurn;
        internal InputOverlayMode Overlay { get; private set; } = InputOverlayMode.TrainingOnly;

        internal void CycleOverlay(bool quest)
        {
            Overlay = Overlay switch
            {
                InputOverlayMode.Off => InputOverlayMode.TrainingOnly,
                InputOverlayMode.TrainingOnly when quest => InputOverlayMode.Auto,
                InputOverlayMode.Always => InputOverlayMode.Off,
                _ => InputOverlayMode.Always
            };
        }
    }

    public enum RescuePhase
    {
        FlightOnly, ChooseExercise, AnswerPhone, ListenToReport, ConfirmReport, CollectSupply,
        LoadSupply, ReadyToFly, Flying, UnloadSupply, HandoverSupply, Complete, PilotBriefing, WitnessCollection,
        WitnessFirstCollection, OperatorBriefing
    }

    /// <summary>Owns the selected exercise, dispatch, cargo custody and transfer between ground and flight.</summary>
    public sealed class RescueScenario : MonoBehaviour
    {
        [SerializeField] private FlightMission flight;
        [SerializeField] private GroundRescuePlayer player;
        [SerializeField] private Transform hospitalSpawn, phone, station;
        [SerializeField] private Transform startViewTarget;
        [SerializeField] private GameObject dockedHandset, carriedHandset;
        [SerializeField] private AudioSource callAudio;
        private float phoneVolume;
        [SerializeField] private RescueSupply[] supplies;
        [SerializeField] private RescueArrival[] arrivals;

        public MountainCourse mountain;
        internal ChallengeLeaderboard Leaderboard => flight.Challenge.Board;
        internal PreflightOptions Options { get; } = new();
        private MountainOrder order;
        private static readonly string[] PracticeModes = { "Full mission", "Dispatch only", "Flight only", "Handover only" };
        private RescueCatalog catalog;
        private int dispatchIndex, routeIndex, handoverIndex, presetIndex, practice;
        private RescueArrival arrival;
        private RescueSupply supply;
        private int loaded;
        private bool receiverConfirmed;
        private Coroutine audioSequence;
        private GameObject deliveredProps;

        private RescueDispatch Dispatch => mountain ? order.dispatch : catalog.Dispatches[dispatchIndex];
        private RescueRoute Route => mountain ? order.route : catalog.Routes[routeIndex];
        private RescueHandover Handover => mountain ? order.handover : catalog.Handovers[handoverIndex];
        public RescuePhase Phase { get; private set; }
        public bool IsGroundPhase => Phase != RescuePhase.FlightOnly && Phase != RescuePhase.Flying;
        public bool HasCargo => (HoldingHandset || Phase is RescuePhase.LoadSupply or RescuePhase.CollectSupply or
            RescuePhase.ReadyToFly or RescuePhase.PilotBriefing or RescuePhase.Flying or RescuePhase.UnloadSupply or
            RescuePhase.WitnessFirstCollection or RescuePhase.WitnessCollection) && loaded > 0;
        public int LoadedCount => loaded;
        public int ExerciseCount => mountain ? 1 : catalog.Dispatches.Length * catalog.Routes.Length * catalog.Handovers.Length;
        public bool AtDestination => Phase is RescuePhase.UnloadSupply or RescuePhase.HandoverSupply;
        public string SupplyLabel => supply?.label;
        internal bool ChoosingFirstSupply => mountain && mountain.HasFirstDelivery && loaded == 0 &&
            !string.IsNullOrEmpty(order?.firstSupplyCorrection);
        public int RequestedQuantity => mountain && mountain.HasFirstDelivery ? 2 : Dispatch.quantity;
        public string RouteClue => Route.clue;
        public string HandoverClue => Handover.clue;
        public string ReportSubtitle { get; private set; }
        public Transform PilotStation => station;
        public string Feedback { get; private set; }
        public int MenuRow { get; private set; }
        public Vector3 CallerPosition => (arrival ?? arrivals[0]).caller.position;
        public bool HoldingHandset => Phase is RescuePhase.ListenToReport or RescuePhase.ConfirmReport;
        public GameObject InHand => Phase switch
        {
            RescuePhase.ListenToReport or RescuePhase.ConfirmReport => carriedHandset,
            RescuePhase.LoadSupply or RescuePhase.HandoverSupply => supply.carriedItem,
            _ => null
        };

        private void Awake()
        {
            phoneVolume = callAudio.volume;
            foreach (var item in supplies) item.shelfItem.SetActive(false);
        }

        private void Start()
        {
            if (!mountain) return;
            order = JsonUtility.FromJson<MountainOrder>(mountain.briefing.text);
            mountain.InitializeRadio(order);
            flight.Training = new PilotTraining(flight,player);
            flight.Challenge = new FlightChallenge(mountain,player);
            StartScenario();
        }

        private void OnDestroy() { if (flight) { flight.Training?.Dispose(); flight.Challenge?.Dispose(); } }

        public void StartScenario()
        {
            if (!mountain && catalog == null)
            {
                catalog = new RescueCatalog();
                ApplyPreset(catalog.Missions[presetIndex]);
            }
            ResetDeliveryFeedback();
            loaded = 0;
            receiverConfirmed = false;
            arrival = null;
            supply = null;
            if (mountain) { flight.Challenge?.Close(); player.ResetMissionView(); }
            dockedHandset.SetActive(true);
            foreach (var item in supplies) item.shelfItem.SetActive(false);
            if (mountain) { flight.ResetMission(); mountain.ResetCourse(); }
            else flight.ResetFlight();
            Phase = RescuePhase.ChooseExercise;
            MenuRow = 0;
            LookAtHospital(mountain && startViewTarget ? startViewTarget : phone);
        }

        public string MenuValue(int row) => row switch
        {
            0 => presetIndex < 0 ? "Custom mix" : catalog.Missions[presetIndex].title,
            1 => Dispatch.title,
            2 => Route.title,
            3 => Handover.title,
            _ => PracticeModes[practice]
        };

        public void StepMenu(int rowDelta, int valueDelta)
        {
            if (mountain) return;
            MenuRow = (MenuRow + rowDelta + 5) % 5;
            if (valueDelta == 0) return;
            switch (MenuRow)
            {
                case 0:
                    presetIndex = (presetIndex + valueDelta + 1 + catalog.Missions.Length + 1)
                        % (catalog.Missions.Length + 1) - 1;
                    if (presetIndex < 0) return;
                    ApplyPreset(catalog.Missions[presetIndex]);
                    return;
                case 1:
                    dispatchIndex = (dispatchIndex + valueDelta + catalog.Dispatches.Length) % catalog.Dispatches.Length;
                    break;
                case 2:
                    routeIndex = (routeIndex + valueDelta + catalog.Routes.Length) % catalog.Routes.Length;
                    break;
                case 3:
                    handoverIndex = (handoverIndex + valueDelta + catalog.Handovers.Length) % catalog.Handovers.Length;
                    break;
                default:
                    practice = (practice + valueDelta + PracticeModes.Length) % PracticeModes.Length;
                    return;
            }
            presetIndex = -1;
        }

        private void ApplyPreset(RescuePreset preset)
        {
            dispatchIndex = Array.FindIndex(catalog.Dispatches, option => option.id == preset.dispatch);
            routeIndex = Array.FindIndex(catalog.Routes, option => option.id == preset.route);
            handoverIndex = Array.FindIndex(catalog.Handovers, option => option.id == preset.handover);
        }

        public void BeginExercise()
        {
            bool fromStartScreen = Phase == RescuePhase.ChooseExercise;
            if (mountain && fromStartScreen) player.ClosePreflight();
            ResetDeliveryFeedback();
            receiverConfirmed = false;
            if (mountain) { mountain.ResetCourse(); player.ResetMissionView(); }
            supply = Array.Find(supplies, item => item.id == Dispatch.cargo);
            arrival = Array.Find(arrivals, site => site.id == Route.id);
            foreach (var site in arrivals)
            {
                site.root.SetActive(site == arrival);
                if (site.receiver) site.receiver.gameObject.SetActive(site == arrival && Handover.interaction == "Receiver");
                if (site.dropOff) site.dropOff.gameObject.SetActive(site == arrival && Handover.interaction == "Table");
            }
            loaded = practice >= 2 ? Dispatch.quantity : 0;
            foreach (var item in supplies) item.shelfItem.SetActive(practice < 2);
            flight.destination = arrival.destination;
            flight.destinationSurface = arrival.surface;
            flight.loadedItems = mountain && mountain.HasFirstDelivery
                ? new[] { supply.label, Array.Find(supplies, item => item.id == order.secondCargo).label }
                : new[] { $"{supply.label} ×{Dispatch.quantity}" };
            if (mountain)
            {
                mountain.SelectDepartureTarget();
                flight.ResetMission();
            }
            else flight.ResetFlight();
            dockedHandset.SetActive(true);

            if (practice == 2)
            {
                Phase = RescuePhase.ReadyToFly;
                BeginFlight();
            }
            else if (practice == 3)
            {
                Vector3 touchdown = arrival.destination.position + Vector3.up * .18f;
                flight.Body.position = touchdown;
                flight.transform.position = touchdown;
                EnterArrival(RescuePhase.UnloadSupply);
            }
            else if (mountain)
            {
                Phase = RescuePhase.OperatorBriefing;
                if (!fromStartScreen) LookAtHospital(startViewTarget ? startViewTarget : phone);
                audioSequence = StartCoroutine(BriefThenRing());
            }
            else RingPhone();
        }

        private IEnumerator BriefThenRing()
        {
            mountain.Radio.Brief();
            yield return new WaitUntil(() => !mountain.Radio.IsTransmitting);
            audioSequence = null;
            RingPhone();
        }

        private void RingPhone()
        {
            Phase = RescuePhase.AnswerPhone;
            if (!mountain) LookAtHospital(phone);
            callAudio.clip = RescueCatalog.Audio("ring");
            callAudio.loop = true;
            callAudio.Play();
        }

        private void LookAtHospital(Transform target)
        {
            Vector3 direction = target.position - hospitalSpawn.position;
            player.Enter(hospitalSpawn.position, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, target.position);
        }

        internal void BeginTutorial()
        {
            if (!mountain || Phase != RescuePhase.ChooseExercise) return;
            player.ClosePreflight();
            BeginTraining(inMission: false);
        }

        private void BeginTraining(bool inMission)
        {
            var apron = mountain.transform.Find("119 drone operations center/Launch apron/Apron").GetComponent<BoxCollider>();
            mountain.ResetSortie();
            if (!inMission) flight.loadedItems=Array.Empty<string>();
            mountain.ShowLoadedKits(inMission ? loaded : 0);
            Phase = RescuePhase.Flying;
            flight.BeginTraining(apron, inMission);
            // The lesson starts in chase view. The sortie restores the operator's preferred view.
            player.ResetMissionView(tutorial: true);
            player.Exit(centerFlightView: true);
        }

        internal void FinishTraining()
        {
            if (!flight.Practicing) return;
            if (!flight.Training.InMission) { flight.Challenge.StartFree(); return; }
            PrepareSortie();
        }

        private void PrepareSortie()
        {
            flight.Training.Clear();
            mountain.ResetSortie();
            loaded = RequestedQuantity;
            mountain.ShowLoadedKits(loaded);
            flight.PrepareLaunch();
            Phase = RescuePhase.Flying;
            player.ResetMissionView();
            player.Exit(centerFlightView: true);
        }

        public bool BeginFlight()
        {
            if (mountain && Phase == RescuePhase.ReadyToFly)
            {
                Phase = RescuePhase.PilotBriefing;
                player.FaceConsole(station);
                return true;
            }
            if (Phase != (mountain ? RescuePhase.PilotBriefing : RescuePhase.ReadyToFly)) return false;
            if (mountain) { BeginTraining(inMission: true); return true; }
            if (practice == 1)
            {
                Phase = RescuePhase.Complete;
                return true;
            }
            Phase = RescuePhase.Flying;
            player.Exit(centerFlightView: mountain);
            flight.BeginFlight();
            return true;
        }

        public bool ResetFlight()
        {
            if (Phase != RescuePhase.Flying) return false;
            if (mountain)
            {
                if (player.Connecting) return false;
                if (flight.InChallenge) flight.Challenge.Retry();
                else if (!flight.Practicing) PrepareSortie();
                else if (flight.State == FlightState.Failed) flight.Training.Retry();
                else if (flight.Training.InMission)
                    BeginTraining(flight.Training.InMission);
                else StartScenario();
                return true;
            }
            flight.ResetFlight();
            Phase = RescuePhase.ReadyToFly;
            if (practice == 2) return BeginFlight();
            LookAtHospital(station);
            return true;
        }

        private void Update()
        {
            if (Phase != RescuePhase.Flying) return;
            if (flight.Practicing)
            {
                if (flight.Training.Finished && !player.Connecting) player.EndTraining();
                return;
            }
            if (flight.InChallenge) { flight.Challenge.Tick(); return; }
            if (flight.State != FlightState.Succeeded) return;
            if (mountain)
            {
                mountain.Radio.Stop();
                Phase = RescuePhase.WitnessCollection;
                mountain.BeginCollection();
                Vector3 subject = flight.transform.position + Vector3.up * .8f;
                Vector3 position = mountain.FindWitnessEye(subject,new Vector3(-2.6f,0,-3.7f),1.64f,flight.destination);
                EnterWitnessView(position, subject);
                return;
            }
            EnterArrival(practice == 2 ? RescuePhase.Complete : RescuePhase.UnloadSupply);
        }

        public void ConfirmCollection()
        {
            if (!mountain || Phase != RescuePhase.WitnessCollection) return;
            loaded = 0;
            mountain.Radio.ConfirmDelivery();
            Phase = RescuePhase.Complete;
        }

        public bool TryReleaseFirstKit() => mountain && Phase == RescuePhase.Flying && loaded == 2 &&
            mountain.BeginFirstRelease();

        internal void BeginFirstWitness(Vector3 position, Vector3 subject)
        {
            Phase = RescuePhase.WitnessFirstCollection;
            EnterWitnessView(position, subject);
        }

        private void EnterWitnessView(Vector3 position, Vector3 subject)
        {
            position.y = flight.heightfield.Sample(position.x, position.z) + .05f;
            Vector3 direction = subject - position;
            player.Enter(position, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, subject);
        }

        internal void EndFirstWitness()
        {
            if (Phase != RescuePhase.WitnessFirstCollection) return;
            Phase = RescuePhase.Flying;
            player.Exit(centerFlightView: true);
        }

        public void ConfirmFirstRelease()
        {
            loaded = 1;
            EndFirstWitness();
        }

        private void EnterArrival(RescuePhase nextPhase)
        {
            Phase = nextPhase;
            Physics.SyncTransforms();
            Vector3 drone = flight.GetComponent<Collider>().bounds.center;
            Vector3 towardDrone = Vector3.ProjectOnPlane(drone - arrival.playerApproach.position, Vector3.up).normalized;
            // Keep the authored approach side when the drone lands at the far edge of the ring.
            Vector3 stand = drone - towardDrone * 2.6f;
            if (Physics.Raycast(stand + Vector3.up * 3f, Vector3.down, out var ground, 5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                stand.y = ground.point.y + .035f;
            else stand = arrival.playerApproach.position;
            player.Enter(stand, Mathf.Atan2(towardDrone.x, towardDrone.z) * Mathf.Rad2Deg, drone);
        }

        // Rebuild eligible targets only on a phase change. All available kits get the same cue.
        internal void MarkInteractions(RescuePickupOutline outline)
        {
            if (!mountain) return;
            switch (Phase)
            {
                case RescuePhase.AnswerPhone: outline.Add(dockedHandset.transform); break;
                case RescuePhase.CollectSupply:
                    foreach (var item in supplies) outline.Add(item.shelfItem.transform);
                    outline.Add(dockedHandset.transform, secondary: true);
                    break;
                case RescuePhase.LoadSupply: outline.Add(player.AircraftVisual); break;
                case RescuePhase.ReadyToFly: outline.Add(station); break;
            }
        }

        public string PromptFor(Transform hit) => PromptFor(hit, out _, out _);

        internal string PromptFor(Transform hit, out Transform pickup, out string purpose)
        {
            pickup = null;
            purpose = null;
            if (Phase == RescuePhase.ConfirmReport) return Dispatch.question;
            if (!hit) return null;
            if (Phase == RescuePhase.AnswerPhone && hit.IsChildOf(phone))
            {
                pickup = dockedHandset.transform;
                return mountain ? "Answer 119 dispatch" : "Pick up the ringing phone";
            }
            if (Phase == RescuePhase.CollectSupply)
            {
                var item = Array.Find(supplies, option => hit.IsChildOf(option.shelfItem.transform));
                if (item != null)
                {
                    pickup = item.shelfItem.transform;
                    if (order?.supplyPurposes != null)
                        purpose = Array.Find(order.supplyPurposes, note => note.id == item.id)?.text;
                    return $"Pick up {item.label}";
                }
                if (hit.IsChildOf(phone))
                {
                    pickup = dockedHandset.transform;
                    return mountain ? "Replay dispatch" : "Listen to the briefing again";
                }
            }
            if (Phase == RescuePhase.LoadSupply && hit.IsChildOf(flight.transform))
            {
                // Outline the airframe only, even when the first kit is already on board.
                pickup = player.AircraftVisual;
                return $"Load {SupplyLabel} onto drone";
            }
            if (Phase == RescuePhase.ReadyToFly && hit.IsChildOf(station))
            {
                if (mountain) pickup = station;
                return "Take the pilot seat";
            }
            if (Phase == RescuePhase.UnloadSupply && hit.IsChildOf(flight.transform)) return $"Remove {SupplyLabel} from drone";
            if (Phase != RescuePhase.HandoverSupply) return null;
            if (Handover.interaction == "Table" && hit.IsChildOf(arrival.dropOff)) return "Place supplies on the marked table";
            if (Handover.interaction == "Receiver" && hit.IsChildOf(arrival.receiver))
                return receiverConfirmed ? "Hand supplies to the site lead" : "Confirm this is the site lead";
            if (hit.IsChildOf(arrival.caller))
                return Handover.interaction == "Caller" ? "Hand supplies to the caller" : "Ask where to leave the supplies";
            return null;
        }


        public string ResultSummary => mountain ? $"{mountain.DeliveredCount}/{RequestedQuantity} delivered  |  {flight.Elapsed:0} s" : practice switch
        {
            1 => $"Dispatch complete\n{RequestedQuantity} × {SupplyLabel} loaded and pilot station reached.",
            2 => $"Safe landing confirmed in {flight.Elapsed:0.0} s.",
            3 => $"Receipt confirmed\n{RequestedQuantity} × {SupplyLabel} delivered.",
            _ => $"{RequestedQuantity} × {SupplyLabel} loaded\nSafe landing in {flight.Elapsed:0.0} s\nReceipt confirmed"
        };

        public void Interact(Transform hit)
        {
            if (PromptFor(hit) == null) return;
            Feedback = null;
            switch (Phase)
            {
                case RescuePhase.AnswerPhone:
                    StopAudio();
                    audioSequence = StartCoroutine(PlayReport(opening: true, replay: false));
                    break;
                case RescuePhase.ConfirmReport:
                    audioSequence = StartCoroutine(PlayReport(opening: false, replay: false));
                    break;
                case RescuePhase.CollectSupply:
                    if (hit.IsChildOf(phone))
                        audioSequence = StartCoroutine(PlayReport(opening: true, replay: true));
                    else if (hit.IsChildOf(supply.shelfItem.transform))
                    {
                        if (mountain || loaded + 1 == Dispatch.quantity) supply.shelfItem.SetActive(false);
                        Phase = RescuePhase.LoadSupply;
                    }
                    else if (ChoosingFirstSupply) Feedback = order.firstSupplyCorrection;
                    else Feedback = mountain ? $"Load the {SupplyLabel} next." : $"Dispatch requested {Dispatch.quantity} × {SupplyLabel}.";
                    break;
                case RescuePhase.LoadSupply:
                    loaded++;
                    if (mountain)
                    {
                        mountain.ShowLoadedKits(loaded);
                        if (loaded == 1 && mountain.HasFirstDelivery)
                            supply = Array.Find(supplies, item => item.id == order.secondCargo);
                    }
                    Phase = loaded < RequestedQuantity ? RescuePhase.CollectSupply : RescuePhase.ReadyToFly;
                    break;
                case RescuePhase.ReadyToFly:
                    BeginFlight();
                    break;
                case RescuePhase.UnloadSupply:
                    Phase = RescuePhase.HandoverSupply;
                    break;
                case RescuePhase.HandoverSupply:
                    HandOver(hit);
                    break;
            }
        }

        private void HandOver(Transform hit)
        {
            if (hit.IsChildOf(arrival.caller) && Handover.interaction != "Caller")
            {
                Feedback = HandoverClue;
                return;
            }
            if (Handover.interaction == "Receiver" && !receiverConfirmed)
            {
                receiverConfirmed = true;
                Feedback = "Confirmed. I am the site lead.";
                return;
            }
            if (Handover.interaction == "Table")
            {
                deliveredProps = new GameObject("Delivered supplies");
                deliveredProps.transform.SetParent(arrival.dropOff, false);
                for (int index = 0; index < loaded; index++)
                {
                    var item = Instantiate(supply.carriedItem, deliveredProps.transform, false);
                    item.transform.SetLocalPositionAndRotation(
                        new Vector3((index - (loaded - 1) * .5f) * .45f, 1.08f, 0), Quaternion.identity);
                    item.SetActive(true);
                }
            }
            loaded = 0;
            Feedback = "Supplies received.";
            callAudio.spatialBlend = 0;
            callAudio.PlayOneShot(RescueCatalog.Audio("receipt"));
            Phase = RescuePhase.Complete;
        }

        private IEnumerator PlayReport(bool opening, bool replay)
        {
            dockedHandset.SetActive(false);
            Phase = RescuePhase.ListenToReport;
            string key = "dispatch-" + Dispatch.id;
            if (opening) yield return Speak(key, Dispatch.opening);
            if (!string.IsNullOrEmpty(Dispatch.followup))
            {
                if (opening && !replay)
                {
                    Phase = RescuePhase.ConfirmReport;
                    ReportSubtitle = Dispatch.question;
                    audioSequence = null;
                    yield break;
                }
                yield return Speak(key + "-followup", Dispatch.followup);
            }
            yield return Speak("flight-" + Route.id, Route.opening);
            yield return Speak("handover-" + Handover.id, Handover.opening);
            FinishReport();
        }

        internal void SkipDispatch()
        {
            if (!mountain || Phase != RescuePhase.ListenToReport) return;
            // Cancel the whole sequence, including the wait before the next clip.
            StopAudio();
            FinishReport();
        }

        private void FinishReport()
        {
            dockedHandset.SetActive(true);
            ReportSubtitle = null;
            callAudio.volume = phoneVolume;
            Phase = RescuePhase.CollectSupply;
            audioSequence = null;
        }

        private IEnumerator Speak(string key, string subtitle)
        {
            ReportSubtitle = subtitle;
            callAudio.spatialBlend = 0;
            callAudio.clip = RescueCatalog.Audio(key);
            callAudio.Play();
            yield return new WaitForSecondsRealtime(callAudio.clip.length + .15f);
        }

        public void SetHandsetDistance(float meters)
        {
            // Keep the briefing intelligible at arm's length and reach full volume at either ear.
            float away = Mathf.InverseLerp(.15f, .72f, meters);
            callAudio.volume = phoneVolume * Mathf.SmoothStep(1f, .35f, away);
        }

        private void StopAudio()
        {
            if (audioSequence != null) StopCoroutine(audioSequence);
            audioSequence = null;
            callAudio.Stop();
            callAudio.volume = phoneVolume;
            callAudio.loop = false;
            callAudio.spatialBlend = 1;
        }

        private void ResetDeliveryFeedback()
        {
            StopAudio();
            if (deliveredProps)
            {
                deliveredProps.SetActive(false);
                Destroy(deliveredProps);
                deliveredProps = null;
            }
            ReportSubtitle = Feedback = null;
        }
    }
}
