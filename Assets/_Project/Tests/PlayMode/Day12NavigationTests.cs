using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlackoutProtocol.Tests
{
    public sealed class Day12NavigationTests
    {
        [UnityTest]
        public IEnumerator AdditiveBakesSupportAllThreeEntriesAndActualAgentTraversal()
        {
            yield return SceneManager.LoadSceneAsync("10_M01_Systems", LoadSceneMode.Single);
            yield return SceneManager.LoadSceneAsync("11_M01_Geometry", LoadSceneMode.Additive);
            yield return SceneManager.LoadSceneAsync("12_M01_Lighting", LoadSceneMode.Additive);
            yield return SceneManager.LoadSceneAsync("13_M01_Gameplay", LoadSceneMode.Additive);
            yield return SceneManager.LoadSceneAsync("14_M01_Audio", LoadSceneMode.Additive);
            yield return null;

            Transform layout = GameObject.Find("M01_Anchors_D12").transform;
            Transform entries = layout.Find("Entries");
            Transform spawns = layout.Find("OperatorSpawns");
            Vector3 extraction = layout.Find("F_Extraction").position;
            int operatorId = AgentId("Operator"), guardId = AgentId("Guard");
            var guardFilter = new NavMeshQueryFilter { agentTypeID = guardId, areaMask = NavMesh.AllAreas };
            var opFilter = new NavMeshQueryFilter { agentTypeID = operatorId, areaMask = NavMesh.AllAreas };
            var actors = new NavMeshAgent[3];
            var route = new Vector3[3][];
            var index = new int[3];

            for (int i = 0; i < actors.Length; i++)
            {
                Transform entry = entries.GetChild(i);
                Vector3 outside = entry.Find("Outside").position, inside = entry.Find("Inside").position;
                Assert.That(NavMesh.Raycast(outside, inside, out _, guardFilter), Is.False, entry.name);
                Assert.That(NavMesh.Raycast(outside, inside, out _, opFilter), Is.False, entry.name);
                var actor = new GameObject("M01 Route Probe " + i);
                actor.SetActive(false);
                actor.transform.position = spawns.GetChild(i).position;
                var agent = actor.AddComponent<NavMeshAgent>();
                agent.agentTypeID = operatorId;
                agent.radius = 0.35f;
                agent.height = 1.8f;
                agent.speed = 7f;
                agent.acceleration = 36f;
                agent.angularSpeed = 720f;
                agent.stoppingDistance = 0.12f;
                agent.avoidancePriority = 30 + i * 10;
                actor.SetActive(true);
                Assert.That(agent.isOnNavMesh, Is.True, entry.name);
                actors[i] = agent;
                Vector3 finish = extraction + Vector3.right * (i - 1) * 1.2f;
                route[i] = new[] { outside, inside, finish };
                Assert.That(agent.SetDestination(outside), Is.True);
            }

            float previousCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.05f;
                double deadline = Time.timeAsDouble + 48d;
                double watchdog = Time.realtimeSinceStartupAsDouble + 70d;
                int finished = 0;
                while (finished < actors.Length && Time.timeAsDouble < deadline && Time.realtimeSinceStartupAsDouble < watchdog)
                {
                    for (int i = 0; i < actors.Length; i++)
                    {
                        NavMeshAgent agent = actors[i];
                        if (index[i] == route[i].Length || agent.pathPending) continue;
                        Assert.That(agent.pathStatus, Is.EqualTo(NavMeshPathStatus.PathComplete), entries.GetChild(i).name);
                        if ((agent.transform.position - route[i][index[i]]).sqrMagnitude > 0.3f * 0.3f) continue;
                        index[i]++;
                        if (index[i] < route[i].Length) Assert.That(agent.SetDestination(route[i][index[i]]), Is.True);
                        else finished++;
                    }
                    yield return null;
                }
                Assert.That(finished, Is.EqualTo(3), "All three agents should enter through their respective gates and reach F.");
                for (int i = 0; i < actors.Length; i++)
                    Assert.That(Vector3.Distance(actors[i].transform.position, extraction), Is.LessThan(4f));
            }
            finally
            {
                Time.captureDeltaTime = previousCapture;
                for (int i = 0; i < actors.Length; i++) if (actors[i] != null) Object.Destroy(actors[i].gameObject);
            }

            yield return SceneManager.UnloadSceneAsync("11_M01_Geometry");
            Assert.That(NavMesh.SamplePosition(extraction, out _, 0.3f, opFilter), Is.False);
            Assert.That(NavMesh.SamplePosition(extraction, out _, 0.3f, guardFilter), Is.False);
        }

        private static int AgentId(string name)
        {
            for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
            {
                int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                if (NavMesh.GetSettingsNameFromID(id) == name) return id;
            }
            Assert.Fail("Missing agent type " + name);
            return -1;
        }
    }
}
