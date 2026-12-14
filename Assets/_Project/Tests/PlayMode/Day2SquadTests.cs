using System;
using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Operator=BlackoutProtocol.Squad.Operator;
using Object=UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day2SquadTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev",LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(false);
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator SelectionSupportsSlotsCycleAllClickDragAndUiProtection()
        {
            yield return LoadSandbox();
            SquadManager squad=Object.FindFirstObjectByType<SquadManager>();
            SquadInputController input=Object.FindFirstObjectByType<SquadInputController>();
            Assert.That(squad.Count,Is.EqualTo(3)); Assert.That(squad.SelectedMask,Is.EqualTo(1));
            for (int i=0;i<3;i++)
            { input.ProcessFrame(new SquadInputFrame(default,slot:i),false); Assert.That(squad.SelectedMask,Is.EqualTo(1<<i)); }
            input.ProcessFrame(new SquadInputFrame(default,cycle:true),false); Assert.That(squad.SelectedMask,Is.EqualTo(1));
            input.ProcessFrame(new SquadInputFrame(default,selectAll:true),false); Assert.That(squad.SelectedMask,Is.EqualTo(7));
            Vector3 bravo=squad.ViewCamera.WorldToScreenPoint(squad[1].transform.position+Vector3.up*0.9f);
            Physics.SyncTransforms();
            input.ProcessFrame(new SquadInputFrame(bravo,pressed:true),false);
            input.ProcessFrame(new SquadInputFrame(bravo,released:true),false);
            Assert.That(squad.SelectedMask,Is.EqualTo(2)); Assert.That(squad[1].IsSelected,Is.True);
            input.ProcessFrame(new SquadInputFrame(bravo,pressed:true),true);
            input.ProcessFrame(new SquadInputFrame(bravo,released:true),true);
            Assert.That(squad.SelectedMask,Is.EqualTo(2));
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=Vector2.zero;
            for (int i=0;i<3;i++)
            { Vector3 p=squad.ViewCamera.WorldToScreenPoint(squad[i].transform.position+Vector3.up*0.9f); min=Vector2.Min(min,p); max=Vector2.Max(max,p); }
            min-=Vector2.one*18f; max+=Vector2.one*18f;
            input.ProcessFrame(new SquadInputFrame(max,pressed:true),false);
            input.ProcessFrame(new SquadInputFrame(min),false);
            input.ProcessFrame(new SquadInputFrame(min,released:true),false);
            Assert.That(squad.SelectedMask,Is.EqualTo(7));
            input.ProcessFrame(new SquadInputFrame(default,slot:1,additive:true),false);
            Assert.That(squad.SelectedMask,Is.EqualTo(5));
            System.IO.Directory.CreateDirectory("Logs/Day2");
            ScreenCapture.CaptureScreenshot("Logs/Day2/Squad.png");
            for (int i=0;i<5;i++) yield return null;
        }

        [UnityTest]
        public IEnumerator OperatorsMoveAnimateAndRejectInvalidReplacementWithoutLosingRoute()
        {
            yield return LoadSandbox();
            SquadManager squad=Object.FindFirstObjectByType<SquadManager>(); Operator alpha=squad[0];
            Vector3 target=new Vector3(-1.4f,alpha.transform.position.y,2f);
            Assert.That(alpha.TryMoveTo(target),Is.True);
            yield return null;
            Assert.That(alpha.TryMoveTo(new Vector3(500f,0f,500f)),Is.False);
            Assert.That(alpha.IsMoving,Is.True);
            bool animated=false; float maximumSpeed=0f;
            Transform leg=alpha.transform.Find("Visual/Rig/Hips/LeftUpperLeg"); Quaternion initial=leg.localRotation;
            float deadline=Time.realtimeSinceStartup+15f;
            while (alpha.IsMoving && Time.realtimeSinceStartup<deadline)
            {
                maximumSpeed=Mathf.Max(maximumSpeed,alpha.Animator.GetFloat("Speed"));
                animated|=Quaternion.Angle(initial,leg.localRotation)>1f;
                yield return null;
            }
            Assert.That(alpha.IsMoving,Is.False); Assert.That(Vector3.Distance(alpha.transform.position,target),Is.LessThan(0.25f));
            Assert.That(maximumSpeed,Is.GreaterThan(1f)); Assert.That(animated,Is.True,"The actual skeletal rig must animate.");
            Assert.That(alpha.Agent.speed,Is.EqualTo(2.024f).Within(0.001f));
            squad.SelectAll(); Assert.That(squad.MoveSelection(new Vector3(0f,0f,5f)),Is.True);
            deadline=Time.realtimeSinceStartup+20f;
            while (AnyMoving(squad) && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(AnyMoving(squad),Is.False);
            for (int i=0;i<3;i++) Assert.That(Mathf.Abs(squad[i].transform.position.z-5f),Is.LessThan(0.3f));
            for (int i=0;i<3;i++) for (int j=i+1;j<3;j++)
                Assert.That(Vector3.Distance(squad[i].transform.position,squad[j].transform.position),Is.GreaterThan(0.65f));
        }

        [UnityTest]
        public IEnumerator OperatorCrossesDoorAndCannotCutThroughWall()
        {
            yield return LoadSandbox();
            SquadManager squad=Object.FindFirstObjectByType<SquadManager>(); Operator bravo=squad[1];
            Assert.That(bravo.Agent.Warp(new Vector3(-8f,0f,-9f)),Is.True);
            yield return null;
            Assert.That(bravo.TryMoveTo(new Vector3(-8f,0f,-3f)),Is.True);
            float deadline=Time.realtimeSinceStartup+15f;
            while (bravo.IsMoving && Time.realtimeSinceStartup<deadline)
            {
                if (Mathf.Abs(bravo.transform.position.z+6f)<0.3f)
                    Assert.That(Mathf.Abs(bravo.transform.position.x+8f),Is.LessThan(0.3f));
                yield return null;
            }
            Assert.That(bravo.IsMoving,Is.False); Assert.That(bravo.transform.position.z,Is.GreaterThan(-3.3f));
            Assert.That(bravo.Agent.Warp(new Vector3(-10f,0f,-9f)),Is.True); yield return null;
            Assert.That(bravo.TryMoveTo(new Vector3(-10f,0f,-3f)),Is.True);
            deadline=Time.realtimeSinceStartup+18f;
            while (bravo.IsMoving && Time.realtimeSinceStartup<deadline)
            {
                if (Mathf.Abs(bravo.transform.position.z+6f)<0.3f)
                    Assert.That(Mathf.Abs(bravo.transform.position.x+10f),Is.GreaterThan(1f));
                yield return null;
            }
            Assert.That(bravo.IsMoving,Is.False); Assert.That(bravo.transform.position.z,Is.GreaterThan(-3.3f));
        }

        [UnityTest]
        public IEnumerator QueuedMoveRebuildsItsPathFromThePreviousArrival()
        {
            yield return LoadSandbox(); Operator op=Object.FindFirstObjectByType<SquadManager>()[1];
            Assert.That(op.Agent.Warp(new Vector3(7.2f,0f,-9f)),Is.True); yield return null;
            Assert.That(op.TryMoveTo(new Vector3(7.2f,0f,3f)),Is.True);
            Assert.That(op.TryMoveTo(new Vector3(0f,0f,3f),true),Is.True);
            bool reachedTurn=false; float deadline=Time.realtimeSinceStartup+22f;
            while (op.IsMoving && Time.realtimeSinceStartup<deadline)
            {
                reachedTurn|=op.transform.position.z>2.7f;
                if (reachedTurn) Assert.That(op.transform.position.z,Is.GreaterThan(2.5f),"The second command must not return to its old starting corridor.");
                yield return null;
            }
            Assert.That(reachedTurn,Is.True); Assert.That(op.IsMoving,Is.False);
            Assert.That(Vector3.Distance(op.transform.position,new Vector3(0f,0f,3f)),Is.LessThan(0.3f));
        }

        [UnityTest]
        public IEnumerator RepeatedNavigationRequestsReuseBuffersAndCommands()
        {
            yield return LoadSandbox(); Operator op=Object.FindFirstObjectByType<SquadManager>()[0];
            for (int i=0;i<30;i++) op.TryMoveTo(new Vector3(-1.4f,0f,2f));
            long before=GC.GetAllocatedBytesForCurrentThread();
            bool accepted=true;
            for (int i=0;i<200;i++) accepted&=op.TryMoveTo(new Vector3(-1.4f,0f,2f));
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Assert.That(accepted,Is.True); Assert.That(allocated,Is.Zero,"Measures request validation and command replacement, not the full Unity frame.");
            op.CancelMovement(); Assert.That(op.IsMoving,Is.False);
        }

        private static bool AnyMoving(SquadManager squad)
        { for (int i=0;i<squad.Count;i++) if (squad[i].IsMoving) return true; return false; }
    }
}
