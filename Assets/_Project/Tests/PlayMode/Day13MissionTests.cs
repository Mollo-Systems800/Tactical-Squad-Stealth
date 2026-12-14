using System;
using System.Collections;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day13MissionTests
    {
        private static Vector3 At(float x, float z) => new Vector3(x, 0f, z);

        [UnityTest]
        public IEnumerator MainMenuLoadsPopulationAndRetryRecreatesState()
        {
            yield return Launch();
            var mission = Find<MissionManager>();
            var squad = Find<SquadManager>();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("10_M01_Systems"));
            Assert.That(Object.FindObjectsByType<GuardController>().Length, Is.EqualTo(10));
            Assert.That(Object.FindObjectsByType<SecurityCamera>().Length, Is.EqualTo(4));
            Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length, Is.EqualTo(1));
            for (int i = 0; i < squad.Count; i++) Assert.That(squad[i].CanReceiveOrders, Is.True, squad[i].name);
            Assert.That(mission.Extraction.IsUnlocked, Is.False);
            var rings = GameObject.Find("CameraBlindSpots").GetComponentsInChildren<LineRenderer>();
            Assert.That(rings.Length, Is.EqualTo(8));
            Assert.That(Array.TrueForAll(rings, ring => !ring.enabled), Is.True);
            EventBus.RequestVisionOverlayToggle();
            Assert.That(Array.TrueForAll(rings, ring => ring.enabled), Is.True);
            EventBus.RequestVisionOverlayToggle();
            Assert.That(Array.TrueForAll(rings, ring => !ring.enabled), Is.True);

            Click("AbandonMission");
            Click("KeepPlaying");
            Assert.That(mission.IsFinished, Is.False);
            Click("AbandonMission");
            Click("ConfirmAbandon");
            Assert.That(mission.Result.Rank, Is.EqualTo(MissionRank.F));
            Assert.That(Time.timeScale, Is.Zero);
            squad.Pause.Toggle();
            Assert.That(Time.timeScale, Is.Zero);
            Click("RetryMission");
            yield return WaitFor(() => mission == null && !GameManager.Instance.Scenes.IsLoading
                && Object.FindAnyObjectByType<MissionManager>() != null, "Mission retry");
            MissionTestFlow.ContinueFromBriefing();
            mission = Find<MissionManager>();
            Assert.That(mission.IsFinished || mission.IsExtractionUnlocked, Is.False);
            Assert.That(mission.PeakAlert, Is.EqualTo(AlertLevel.Infiltration));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            SquadManager retried = Find<SquadManager>();
            for (int i = 0; i < retried.Count; i++)
                Assert.That(retried[i].Vitality.Remaining, Is.EqualTo(retried[i].Vitality.Maximum));
            for (int i = 0; i < retried.Count; i++) retried[i].Vitality.ApplyDamage(500f, null, false);
            Assert.That(mission.Result.Rank, Is.EqualTo(MissionRank.F));
            Click("ReturnToMenu");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu"
                && !GameManager.Instance.Scenes.IsLoading, "Return to menu");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator ExtractionRequiresBothPrimariesAndUnbrokenUnpausedHold()
        {
            yield return Launch();
            var mission = Find<MissionManager>();
            var squad = Find<SquadManager>();
            var objectives = Find<SandboxObjectives>();
            var alert = Find<AlertManager>();
            Vector3 center = mission.Extraction.transform.position;
            foreach (GuardController guard in Object.FindObjectsByType<GuardController>())
                guard.gameObject.SetActive(false);
            foreach (SecurityCamera camera in Object.FindObjectsByType<SecurityCamera>())
                camera.Shutdown();
            for (int i = 0; i < squad.Count; i++) Assert.That(squad[i].Agent.Warp(center + Vector3.right * (i - 1)), Is.True);

            EventBus.Publish(new OperatorMissionActionEvent(0,OperatorMissionActionKind.CampaignAccessBreached));
            EventBus.Publish(new OperatorMissionActionEvent(1,OperatorMissionActionKind.SilentTakedown));
            EventBus.Publish(new OperatorMissionActionEvent(1,OperatorMissionActionKind.ManifestRecovered));
            EventBus.Publish(new OperatorMissionActionEvent(2,OperatorMissionActionKind.CameraNetworkDisabled));
            EventBus.Publish(new OperatorMissionActionEvent(2,OperatorMissionActionKind.BeaconActivated));
            objectives.Complete(TrainingObjective.Manifest);
            yield return null;
            Assert.That(mission.Extraction.IsUnlocked, Is.False);
            Assert.That(mission.Extraction.Progress, Is.Zero);
            objectives.Complete(TrainingObjective.Beacon);
            yield return WaitFor(() => mission.Extraction.Progress > 0.3f, "Initial extraction hold");
            Assert.That(squad[0].Agent.Warp(center + Vector3.right * 4.5f), Is.True);
            yield return null;
            Assert.That(mission.Extraction.Progress, Is.Zero);

            EventBus.Publish(new AlertStimulus(AlertCause.Alarm, center));
            Assert.That(alert.IsLocked, Is.True);
            squad[0].Vitality.ApplyDamage(500f, null, false);
            yield return WaitFor(() => mission.Extraction.Progress > 0.3f, "Extraction with two survivors");
            squad.Pause.SetPaused(true);
            float held = mission.Extraction.Progress;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(mission.Extraction.Progress, Is.EqualTo(held));
            squad.Pause.SetPaused(false);
            yield return WaitFor(() => mission.IsFinished, "Extraction despite permanent alarm");
            Assert.That(mission.Extraction.Progress, Is.EqualTo(5f));
            Assert.That(mission.Result.Extracted, Is.EqualTo(2));
            Assert.That(mission.Result.Rank, Is.EqualTo(MissionRank.B));
            Assert.That(mission.Result.Secondaries & MissionSecondary.FullSquad, Is.EqualTo(MissionSecondary.None));
        }

        [UnityTest]
        public IEnumerator EastServiceDoorAndSecurityInteractionsUseMissionDurations()
        {
            yield return Launch();
            var squad = Find<SquadManager>();
            Operator alpha = squad[0], bravo = squad[1], charlie = squad[2];
            var guard = Find<GuardController>("E_Control_Sentry");
            guard.Neutralize(true);
            var service = Find<Door>("E2_ServiceEast");
            var hack = Find<SecurityTerminal>("CameraTerminal");
            var panel = Find<SecurityTerminal>("S1_Alarm");
            var card = Find<AccessCard>();
            var alarm = Find<AlarmDevice>();
            Assert.That(service.GetDuration(alpha, InteractionMode.Breach), Is.EqualTo(Door.BreachTime));
            Assert.That(service.CanInteract(alpha, InteractionMode.Breach), Is.True);
            Assert.That(service.CanInteract(bravo, InteractionMode.Breach), Is.False);
            Assert.That(service.CanInteract(alpha, InteractionMode.Quiet), Is.False);
            Assert.That(panel.GetDuration(bravo), Is.EqualTo(6f));
            Assert.That(card.GetDuration(bravo), Is.EqualTo(0.5f));
            Assert.That(hack.GetDuration(charlie), Is.EqualTo(4f));
            Assert.That(hack.CanInteract(charlie), Is.True);
            Assert.That(hack.CanInteract(bravo), Is.False);
            Time.timeScale = 2.5f;
            Assert.That(service.TryGetApproach(alpha.transform.position, out Vector3 serviceApproach), Is.True);
            Assert.That(alpha.Agent.Warp(serviceApproach), Is.True);
            Physics.SyncTransforms();
            yield return null;
            yield return Interact(alpha, service, () => service.State == DoorState.Open, InteractionMode.Breach);
            var cameras = Object.FindObjectsByType<SecurityCamera>();
            Assert.That(hack.TryGetApproach(charlie.transform.position, out Vector3 cameraApproach), Is.True);
            Assert.That(charlie.Agent.Warp(serviceApproach), Is.True);
            Physics.SyncTransforms();
            yield return null;
            yield return Move(charlie, cameraApproach);
            yield return Interact(charlie, hack, () => Array.TrueForAll(cameras, camera => camera.IsShutdown));
            WarpToApproach(bravo, panel);
            yield return Interact(bravo, panel, () => alarm.IsDisabled);
            WarpToApproach(bravo, card);
            yield return Interact(bravo, card, () => card.IsCollected);
            Assert.That(bravo.HasAccessCard, Is.True);
            var mission = Find<MissionManager>();
            mission.Abort();
            var securityFlags = MissionSecondary.Alarm | MissionSecondary.Keycard;
            Assert.That(mission.Result.Secondaries & securityFlags, Is.EqualTo(securityFlags));
        }

        [Test]
        public void GradeMatrixCoversMvpConditions()
        {
            var full = MissionSecondary.Ghost | MissionSecondary.FullSquad;
            Assert.That(new MissionResult(2, full, AlertLevel.Suspicion, 3, 0f).Rank, Is.EqualTo(MissionRank.S));
            Assert.That(new MissionResult(2, full, AlertLevel.Search, 2, 0f).Rank, Is.EqualTo(MissionRank.A));
            Assert.That(new MissionResult(2, full, AlertLevel.Suspicion, 1, 0f).Rank, Is.EqualTo(MissionRank.B));
            Assert.That(new MissionResult(2, full, AlertLevel.Combat, 3, 0f).Rank, Is.EqualTo(MissionRank.B));
            Assert.That(new MissionResult(1, MissionSecondary.None, AlertLevel.Search, 1, 0f).Rank, Is.EqualTo(MissionRank.C));
            Assert.That(new MissionResult(2, MissionSecondary.None, AlertLevel.Infiltration, 0, 0f).Rank, Is.EqualTo(MissionRank.F));
        }

        [UnityTest]
        public IEnumerator GhostTrialUsesSouthwestEntryAndExtractsTheSquad()
        {
            yield return Launch();
            var mission = Find<MissionManager>();
            var squad = Find<SquadManager>();
            var objectives = Find<SandboxObjectives>();
            objectives.ConfigureCampaignAssignments(false); // Isolate original M01 Ghost scoring from campaign role gates.
            Operator bravo = squad[1];
            var cut = Find<FenceCut>();
            var lockpick = Find<Door>("D_OfficeD3");
            var corridorGuard = Find<GuardController>("D_Corridor_Patrol");
            var p1 = Find<TrainingObjectiveTarget>("P1_Manifest");
            var p2 = Find<TrainingObjectiveTarget>("P2_Beacon_C17");
            Assert.That(cut.GetDuration(bravo), Is.EqualTo(3f));
            Assert.That(p1.GetDuration(squad[2]), Is.EqualTo(3f));
            Assert.That(p1.GetDuration(bravo), Is.EqualTo(5f));
            Assert.That(p2.GetDuration(bravo), Is.EqualTo(4f));

            Time.captureDeltaTime = 0.05f;
            for (int i = 0; i < squad.Count; i++) squad[i].ToggleCrouch();
            yield return Interact(bravo, cut, () => cut.IsCut);
            yield return WaitFor(() => CanCross(bravo, At(-30f, -16f)), "Southwest gate carving clears");
            yield return Move(bravo, At(-30f, -16f));
            yield return Move(bravo, At(-34.4f, -12.5f));
            yield return Move(bravo, At(-35f, 18f));
            yield return WaitFor(() => corridorGuard.transform.position.x > -27f && corridorGuard.transform.forward.x > 0.6f,
                "D patrol opens an approach window");
            yield return Interact(bravo, lockpick, () => lockpick.State == DoorState.Closed, InteractionMode.Lockpick);
            yield return WaitFor(() => CanCross(bravo, At(-30f, 20.6f)), "Manager lock carving clears");
            yield return Interact(bravo, lockpick, () => lockpick.State == DoorState.Open, InteractionMode.Quiet);
            yield return Interact(bravo, p1, () => objectives.HasCompleted(TrainingObjective.Manifest));
            Assert.That(mission.PeakAlert, Is.LessThanOrEqualTo(AlertLevel.Suspicion), "Ghost after P1");
            yield return WaitFor(() => corridorGuard.transform.position.x > -26f && corridorGuard.transform.forward.x > 0.6f,
                "D patrol opens a retreat window");
            yield return Move(bravo, At(-30f, 20.65f));
            yield return Move(bravo, At(-30f, 18.2f));
            yield return Move(bravo, At(-32.7f, 18f));
            yield return Move(bravo, At(-35.1f, 18f));
            yield return Move(bravo, At(-35.1f, 24.9f));
            yield return Move(bravo, At(-10.5f, 24.9f));
            yield return Move(bravo, At(19.5f, 24.9f));
            yield return Move(bravo, At(19.5f, 22.7f));
            yield return Move(bravo, At(18.6f, 20.2f));
            yield return Move(bravo, At(18f, 17.6f));
            yield return Move(bravo, At(13.1f, 17.6f));
            yield return Move(bravo, At(13.1f, 14.5f));
            yield return Move(bravo, At(17.65f, 14.5f));
            yield return Move(bravo, At(17.65f, 12.7f));
            yield return Interact(bravo, p2, () => objectives.IsComplete);
            yield return Move(bravo, At(17.65f, 12.7f));
            yield return Move(bravo, At(17.65f, 14.5f));
            yield return Move(bravo, At(13.1f, 14.5f));
            yield return Move(bravo, At(13.1f, 17.6f));
            yield return Move(bravo, At(18f, 17.6f));
            yield return Move(bravo, At(18.6f, 20.2f));
            yield return Move(bravo, At(19.5f, 22.7f));
            yield return Move(bravo, At(19.5f, 24.9f));
            Assert.That(mission.PeakAlert, Is.LessThanOrEqualTo(AlertLevel.Suspicion), "Ghost after P2");
            yield return Move(bravo, At(21.3f, 24.85f));
            for (int i = 0; i < squad.Count; i++)
            {
                if (i == 1) continue;
                Operator op = squad[i];
                yield return Move(op, At(-30f, -19.6f));
                yield return Move(op, At(-30f, -16f));
                yield return Move(op, At(-34.45f, -12.5f));
                yield return Move(op, At(-35.1f, 24.8f));
                yield return Move(op, At(-10.5f, 24.8f));
                yield return Move(op, At(i == 0 ? 20f : 18.7f, 24.9f));
            }
            Assert.That(mission.PeakAlert, Is.LessThanOrEqualTo(AlertLevel.Suspicion), "Ghost at north approach");
            var gatePatrol = Find<GuardController>("F_Gate_Patrol");
            bool ScanningSouth() => gatePatrol.WaypointIndex == 1 && gatePatrol.IsScanning;
            yield return WaitFor(() => !ScanningSouth(), "F patrol completes its current scan", 22f);
            yield return WaitFor(() => ScanningSouth() && gatePatrol.transform.forward.z < -0.75f,
                "F patrol opens an extraction window", 28f);
            foreach (int slot in new[] { 1, 0, 2 })
            {
                Operator op = squad[slot];
                Assert.That(op.TryMoveTo(At(22.35f, 24.75f)), Is.True);
                Assert.That(op.TryMoveTo(At(22.35f, 27.1f), enqueue: true), Is.True);
                Assert.That(op.TryMoveTo(At(21.5f + slot * 0.85f, 28.5f + slot * 0.75f), enqueue: true), Is.True);
            }
            yield return WaitFor(() => mission.IsFinished, "Ghost extraction", 25f);
            Assert.That(mission.Result.Extracted, Is.EqualTo(3));
            Assert.That(mission.Result.PeakAlert, Is.LessThanOrEqualTo(AlertLevel.Suspicion));
            Assert.That(mission.Result.Rank, Is.EqualTo(MissionRank.S));
            Debug.Log($"D13 Ghost trial: {mission.Result.Elapsed:F1}s simulation, alert {(int)mission.Result.PeakAlert}, rank {mission.Result.Rank}.");
        }

        [UnityTest]
        public IEnumerator AssaultTrialBreachesGatesCompletesBothPrimariesAndExtracts()
        {
            yield return Launch();
            var mission = Find<MissionManager>();
            var squad = Find<SquadManager>();
            var objectives = Find<SandboxObjectives>();
            objectives.ConfigureCampaignAssignments(false); // Isolate original M01 Assault scoring from campaign role gates.
            Operator alpha = squad[0];
            var gate = Find<Door>("E3_VehicleSE");
            var shutter = Find<Door>("C_LoadingShutter");
            var managerDoor = Find<Door>("D_OfficeD3");
            var p1 = Find<TrainingObjectiveTarget>("P1_Manifest");
            var p2 = Find<TrainingObjectiveTarget>("P2_Beacon_C17");
            Time.captureDeltaTime = 0.05f;
            UnityEngine.Random.InitState(13);
            for (int i = 1; i < squad.Count; i++)
            {
                Operator op = squad[i];
                yield return Move(op, At(10f, -27.1f));
                yield return Move(op, At(21.8f, -24.2f));
                yield return Move(op, At(i == 1 ? 24.7f : 27.4f, -19.65f));
            }
            yield return Interact(alpha, gate, () => gate.State == DoorState.Open, InteractionMode.Breach);
            yield return WaitFor(() => CanCross(alpha, At(26f, -16.4f)), "Vehicle gate carving clears");
            yield return Move(alpha, At(25f, -15f), allowCasualty: true);
            for (int i = 1; i < squad.Count; i++)
                yield return Move(squad[i], At(26f + (i - 1) * 1.05f, -15.4f), allowCasualty: true);

            var yardGuard = Find<GuardController>("B_East_Patrol");
            if (mission.PeakAlert < AlertLevel.Combat)
            {
                Operator point = FirstAlive(squad);
                Vector3 approach = yardGuard.transform.position + yardGuard.transform.forward * 1.35f;
                yield return Move(point, approach, allowCasualty: true);
            }
            yield return WaitFor(() => mission.PeakAlert == AlertLevel.Combat, "Confirmed contact in the yard", 24f);
            for (int i = 0; i < squad.Count; i++)
                if (!squad[i].FireAtWill) squad[i].ToggleFireRule();
            Operator leader = FirstAlive(squad);
            yield return Move(leader, At(24.55f, -10.5f));
            yield return Move(leader, At(24.55f, -4f));
            yield return Move(leader, At(24.55f, 3.35f));
            yield return Move(leader, At(21.2f, 3.6f));
            yield return Move(leader, At(15f, 4.75f));
            yield return Interact(leader, shutter, () => shutter.State == DoorState.Open, InteractionMode.Breach);
            yield return Interact(leader, p2, () => objectives.HasCompleted(TrainingObjective.Beacon));
            yield return Move(leader, At(19.5f, 8.1f));
            yield return Move(leader, At(15f, 7.6f));
            yield return Move(leader, At(15f, 3f));
            yield return Move(leader, At(2f, 3f));
            yield return Move(leader, At(-10.7f, 4.25f));
            yield return Move(leader, At(-16f, 8.5f));
            yield return Move(leader, At(-18.8f, 18f));
            yield return Move(leader, At(-22f, 18f));
            yield return Interact(leader, managerDoor, () => managerDoor.State == DoorState.Open, InteractionMode.Breach);
            yield return WaitFor(() => CanCross(leader, At(-30f, 20.6f)), "Office door carving clears");
            yield return Interact(leader, p1, () => objectives.IsComplete);
            yield return Move(leader, At(-30f, 20.55f));
            yield return Move(leader, At(-30f, 18.15f));
            yield return Move(leader, At(-21.3f, 18f));
            yield return Move(leader, At(-18.7f, 18f));

            yield return Move(leader, At(-16.7f, 24.7f));
            yield return Move(leader, At(-9.9f, 24.9f));
            yield return Move(leader, At(20.7f, 24.9f));

            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                if (op == leader || !op.CanReceiveOrders) continue;
                yield return Move(op, At(24.55f, -10.5f));
                yield return Move(op, At(24.55f, -4f));
                yield return Move(op, At(24.55f, 4.4f));
                yield return Move(op, At(23.65f, 8.8f));
                yield return Move(op, At(23.65f, 18.4f));
                yield return Move(op, At(24.65f + i * 1.02f, 24.8f), allowCasualty: true);
            }

            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                if (!op.CanReceiveOrders) continue;
                yield return Move(op, At(24.7f, 24.85f), allowCasualty: true);
                if (op.CanReceiveOrders) yield return Move(op, At(24.7f, 27.2f), allowCasualty: true);
                if (op.CanReceiveOrders) yield return Move(op, At(22.5f + i * 1.15f, 31.5f), allowCasualty: true);
            }
            yield return WaitFor(() => mission.IsFinished, "Assault extraction");
            Assert.That(mission.Result.Extracted, Is.Positive);
            Assert.That(mission.Result.PeakAlert, Is.EqualTo(AlertLevel.Combat));
            Assert.That(mission.Result.Rank, Is.EqualTo(MissionRank.B));
            Debug.Log($"D13 Assault trial: {mission.Result.Elapsed:F1}s simulation, alert {(int)mission.Result.PeakAlert}, rank {mission.Result.Rank}.");
        }

        private static IEnumerator Launch()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu"
                && GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading, "Main menu");
            Click("StartMission01");
            yield return WaitFor(() => !GameManager.Instance.Scenes.IsLoading
                && Object.FindAnyObjectByType<MissionManager>() != null, "Mission additive load");
            MissionTestFlow.ContinueFromBriefing();
            EventBus.AlertChanged += TraceAlert;
            yield return null;
        }

        private static void TraceAlert(AlertChangedEvent value)
        {
            if (value.Current > value.Previous)
                Debug.Log($"D13 trial alert {value.Current}, cause {value.Cause}, at {value.Position}");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            EventBus.AlertChanged -= TraceAlert;
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu"
                && GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading, "Restore menu");
        }

        private static void WarpToApproach(Operator op, InteractionTarget target)
        {
            Assert.That(target.TryGetApproach(op.transform.position, out Vector3 point), Is.True, target.name + " approach point");
            Assert.That(op.Agent.Warp(point), Is.True, op.name + " warp to " + target.name);
            Physics.SyncTransforms();
        }

        private static IEnumerator Interact(Operator op, InteractionTarget target, Func<bool> complete,
            InteractionMode mode = InteractionMode.Default)
        {
            InteractionFailure failure = InteractionFailure.None;
            void OnInteraction(OperatorInteractionEvent value)
            {
                if (value.OperatorId == op.Profile.Id && value.Failure != InteractionFailure.None) failure = value.Failure;
            }
            EventBus.OperatorInteracted += OnInteraction;
            try
            {
                bool queued = op.TryInteract(target, mode: mode);
                Assert.That(queued, Is.True, $"Queue {target.name} from {op.transform.position}: {failure}");
                yield return WaitFor(() => complete() || !op.CanReceiveOrders || failure != InteractionFailure.None, target.name, 42f);
                Assert.That(complete(), Is.True, $"{op.name} at {op.transform.position} did not complete {target.name}: {failure}");
            }
            finally { EventBus.OperatorInteracted -= OnInteraction; }
        }

        private static IEnumerator Move(Operator op, Vector3 target, bool allowCasualty = false)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = op.Agent.agentTypeID, areaMask = op.Agent.areaMask };
            Assert.That(NavMesh.SamplePosition(target, out NavMeshHit hit, 1.1f, filter), Is.True, $"Waypoint {target}");
            MoveFailure failure = MoveFailure.None;
            void OnMove(OperatorMoveEvent value)
            {
                if (value.OperatorId == op.Profile.Id && value.Phase == MovementPhase.Failed) failure = value.Failure;
            }
            EventBus.OperatorMoved += OnMove;
            try
            {
                Assert.That(op.TryMoveTo(target), Is.True, $"Queue move for {op.name} to {target} from {op.transform.position}");
                bool Arrived() => (op.transform.position - hit.position).sqrMagnitude < 0.16f;
                float deadline = Time.realtimeSinceStartup + 26f;
                while (!Arrived() && op.CanReceiveOrders && failure == MoveFailure.None && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (allowCasualty && !op.CanReceiveOrders) yield break;
                Assert.That(Arrived(), Is.True, $"{op.name} at {op.transform.position} did not reach {hit.position}: {failure}, alert {Find<MissionManager>().PeakAlert}");
            }
            finally { EventBus.OperatorMoved -= OnMove; }
        }

        private static bool CanCross(Operator op, Vector3 target)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = op.Agent.agentTypeID, areaMask = op.Agent.areaMask };
            return !NavMesh.Raycast(op.Agent.nextPosition, target, out _, filter);
        }

        private static Operator FirstAlive(SquadManager squad)
        {
            for (int i = 0; i < squad.Count; i++) if (squad[i].CanReceiveOrders) return squad[i];
            throw new InvalidOperationException("No surviving operator.");
        }

        private static T Find<T>(string name = null) where T : Component
        {
            foreach (T item in Object.FindObjectsByType<T>())
                if (name == null || item.name == name) return item;
            throw new InvalidOperationException("Missing " + typeof(T).Name + " " + name);
        }

        private static void Click(string name) => Find<Button>(name).onClick.Invoke();

        private static IEnumerator WaitFor(Func<bool> condition, string context, float seconds = 12f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, context);
        }
    }
}
