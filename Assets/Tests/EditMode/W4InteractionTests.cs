using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class W4InteractionTests
    {
        [Test]
        public void ButtonRequiresPlacementAndContinuousHold()
        {
            var task=new ButtonPlacement(new[]{Vector2.zero,Vector2.right*100},60,1.2f);
            Assert.IsFalse(task.Press(Vector2.zero)); task.Advance(2); Assert.AreEqual(0,task.Attached);
            Assert.IsFalse(task.Drop(Vector2.one*100)); Assert.IsTrue(task.Drop(Vector2.zero));
            Assert.IsTrue(task.Press(Vector2.zero)); task.Advance(.6f); task.Release();
            Assert.That(task.HoldProgress,Is.EqualTo(.35f).Within(.001));
            task.Advance(5); Assert.AreEqual(0,task.Attached);
            Assert.IsTrue(task.Press(Vector2.zero)); task.Advance(.8f); Assert.AreEqual(1,task.Attached);
            Assert.IsTrue(task.Drop(Vector2.right*100)); Assert.IsTrue(task.Press(Vector2.right*100));
            task.Advance(1.3f); Assert.IsTrue(task.Finished); Assert.Less(task.Accuracy,100);
            task.Advance(10); Assert.AreEqual(2,task.Attached);
        }
        [Test]
        public void LeavingButtonStopsHoldWithoutLosingAttachment()
        {
            var task=new ButtonPlacement(new[]{Vector2.zero},60,1.2f);
            task.Drop(Vector2.zero); task.Press(Vector2.zero); task.Advance(.4f);
            task.MoveHeld(Vector2.one*100); task.Advance(2);
            Assert.IsTrue(task.Snapped); Assert.IsFalse(task.Holding); Assert.IsFalse(task.Finished);
        }
        private static Vector2[] StraightPath()
        {
            var points=new Vector2[101]; for(int i=0;i<points.Length;i++) points[i]=new Vector2(i*6,0); return points;
        }
        private static CutTrace CutAt(float speed,int stride)
        {
            var trace=new CutTrace(StraightPath(),20,400,900); trace.Begin(Vector2.zero,0);
            for(int x=stride;x<=600;x+=stride) trace.Move(new Vector2(x,0),x/(double)speed);
            return trace;
        }
        [TestCase(6)] [TestCase(12)] [TestCase(20)]
        public void CorrectCutIsIndependentOfInputSampleRate(int stride)
        {
            var trace=CutAt(600,stride);
            Assert.AreEqual(1,trace.Progress); Assert.That(trace.Accuracy,Is.GreaterThan(98));
        }
        [TestCase(100, CutFeedback.TooSlow)] [TestCase(1800, CutFeedback.TooFast)]
        public void WrongCutSpeedCannotEarnGoodQuality(float speed,CutFeedback feedback)
        {
            var trace=CutAt(speed,12);
            Assert.AreEqual(feedback,trace.Feedback); Assert.Less(trace.Accuracy,60);
        }
        [Test]
        public void CutCannotAdvanceWhileIdleOrAfterRelease()
        {
            var trace=new CutTrace(StraightPath(),20,400,900); trace.Begin(Vector2.zero,0);
            trace.Move(Vector2.zero,5); Assert.AreEqual(0,trace.Progress);
            trace.End(); trace.Move(new Vector2(600,0),6); Assert.AreEqual(0,trace.Progress);
        }
        private static ShiftSession Session()
        {
            return new ShiftSession(new ShiftConfig {abnormalChance=0,passiveDrainPerSecond=0,
                templates=new[]{new ShiftTemplate {name="Mixed",price=100,targetSeconds=40,
                    steps=new[]{"Eyes","Cut","Seam"},actions=new[]{RepairAction.Button,RepairAction.Cut,RepairAction.Seam}}}},1);
        }
        [Test]
        public void InteractiveStepsCannotBeSkippedByPreparationOrOldCompletion()
        {
            var session=Session(); session.Accept(); int id=session.Current.Id;
            Assert.IsFalse(session.PrepareStep(id,0)); Assert.IsFalse(session.SubmitRepair(id,100));
            Assert.IsFalse(session.CompleteRepairStep(id,1,100)); Assert.IsFalse(session.CompleteRepairStep(id,0,30));
            Assert.IsTrue(session.CompleteRepairStep(id,0,80));
            Assert.IsFalse(session.CompleteRepairStep(id,0,100));
            Assert.AreEqual(RepairAction.Cut,session.CurrentRepairAction);
        }
        [Test]
        public void AllInteractiveScoresContributeAndPaymentOccursOnlyOnce()
        {
            var session=Session(); session.Accept(); int id=session.Current.Id;
            session.CompleteRepairStep(id,0,60); session.CompleteRepairStep(id,1,60); session.CompleteRepairStep(id,2,100);
            Assert.AreEqual(ShiftPhase.ReadyToPlace,session.Phase); Assert.AreEqual(0,session.Money);
            session.Move(RoomId.SHOWROOM); Assert.IsTrue(session.Place(0));
            Assert.AreEqual(120,session.Money); Assert.IsFalse(session.CompleteRepairStep(id,2,100));
            Assert.IsFalse(session.Place(1)); Assert.AreEqual(120,session.Money);
        }
    }
}
