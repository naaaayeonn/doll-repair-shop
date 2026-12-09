using System;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class ShiftSessionTests
    {
        private static ShiftConfig Config()
        {
            return new ShiftConfig { abnormalChance=0, durationSeconds=300, passiveDrainPerSecond=0,
                templates=new[] { new ShiftTemplate { name="Test", variant="RABBIT", note="Normal", suspiciousNote="Suspicious", steps=new[]{"Prep","Stitch"},price=40,targetSeconds=30 } } };
        }
        private static ShiftSession Kind(ShiftConfig config,Oddity kind)
        {
            config.abnormalChance=1;
            for(int seed=0;seed<10000;seed++) { var s=new ShiftSession(config,seed); if(s.Current.Oddity==kind) return s; }
            throw new Exception("Seed not found.");
        }
        private static void Repair(ShiftSession s)
        {
            s.Move(RoomId.WORKSHOP); Assert.IsTrue(s.Accept());
            Assert.IsTrue(s.PrepareStep(s.Current.Id,0)); Assert.IsTrue(s.SubmitRepair(s.Current.Id,100));
        }
        private static void Place(ShiftSession s,int index)
        { Repair(s); s.Move(RoomId.SHOWROOM); Assert.IsTrue(s.Place(index)); }
        [Test] public void StorybookChangesRequireObservationAndResetWithNextOrder()
        {
            var s=Kind(Config(),Oddity.Note);
            Assert.IsFalse(s.Current.ExtraCheckbox);
            s.Observe(ObservationTarget.Request); Assert.IsTrue(s.Current.ExtraCheckbox);
            s.Reject(); Assert.IsFalse(s.Current.RequestRead); Assert.IsFalse(s.Current.ExtraCheckbox);
            s=Kind(Config(),Oddity.Motion);
            Assert.IsFalse(s.Current.ChangedPose); Assert.IsFalse(s.Current.CameraMismatch);
            s.Observe(ObservationTarget.DollTurn); Assert.IsTrue(s.Current.ChangedPose);
            s.Observe(ObservationTarget.Monitor); Assert.IsTrue(s.Current.CameraMismatch);
        }
        [Test] public void OrdinaryDollsAndPausedSessionsNeverAcquireVisualOddities()
        {
            var normal=new ShiftSession(Config(),1);
            foreach(ObservationTarget target in Enum.GetValues(typeof(ObservationTarget))) normal.Observe(target);
            Assert.IsFalse(normal.Current.ExtraCheckbox || normal.Current.ExtraSeam || normal.Current.ChangedPose || normal.Current.CameraMismatch || normal.Current.ExtraButton);
            var odd=Kind(Config(),Oddity.Appearance); odd.SetPaused(true);
            odd.Observe(ObservationTarget.Monitor); Assert.IsFalse(odd.Current.ExtraButton);
            odd.SetPaused(false); odd.Observe(ObservationTarget.Monitor); Assert.IsTrue(odd.Current.ExtraButton);
        }
        [Test] public void AllFourCameraChannelsClearWhenClosed()
        {
            var s=new ShiftSession(Config(),1);
            foreach(var room in new[]{RoomId.WORKSHOP,RoomId.SHOWROOM,RoomId.MYROOM,RoomId.FRONT})
            { s.Watch(room); Assert.AreEqual(room,s.WatchedRoom); }
            s.Watch((RoomId)999); Assert.AreEqual(RoomId.FRONT,s.WatchedRoom);
            s.Watch(null); Assert.IsNull(s.WatchedRoom);
        }
        [Test] public void DuplicateRepairAndPlacementCannotPayTwice()
        {
            var s=new ShiftSession(Config(),1); int id=s.Current.Id; Repair(s);
            Assert.IsFalse(s.SubmitRepair(id,100)); Assert.AreEqual(0,s.Money);
            s.Move(RoomId.SHOWROOM); Assert.IsTrue(s.Place(4)); int money=s.Money;
            Assert.IsFalse(s.Place(4)); Assert.AreEqual(money,s.Money); Assert.IsNotNull(s.Slots[4]); Assert.IsNull(s.Slots[0]);
        }
        [Test] public void PreparationMustBeCompletedInOrder()
        {
            var s=new ShiftSession(Config(),1); s.Accept();
            Assert.IsFalse(s.PrepareStep(s.Current.Id,1)); Assert.IsFalse(s.SubmitRepair(s.Current.Id,100));
            Assert.IsFalse(s.PrepareStep(-1,0)); Assert.IsTrue(s.PrepareStep(s.Current.Id,0)); Assert.IsFalse(s.PrepareStep(s.Current.Id,0));
        }
        [Test] public void InvalidAccuracyAndWrongOrderCannotChangeState()
        {
            var s=new ShiftSession(Config(),1); s.Accept(); s.PrepareStep(s.Current.Id,0);
            foreach(float value in new[]{float.NaN,float.PositiveInfinity,-1f,101f,30f}) Assert.IsFalse(s.SubmitRepair(s.Current.Id,value));
            Assert.IsFalse(s.SubmitRepair(-5,100)); Assert.AreEqual(ShiftPhase.Repair,s.Phase);
        }
        [Test] public void LastOrderWaitsForTimeInsteadOfEndingEarly()
        {
            var c=Config(); c.orderCount=1; var s=new ShiftSession(c,1); Place(s,0);
            Assert.AreEqual(ShiftPhase.Waiting,s.Phase); Assert.IsNull(s.Report);
            int ended=0; s.OnEnded+=_=>ended++; s.Advance(400); s.Advance(400);
            Assert.AreEqual(1,ended); Assert.IsNotNull(s.Report);
        }
        [Test] public void PauseBlocksTimeAndPlayerActions()
        {
            var s=new ShiftSession(Config(),1); s.SetPaused(true); s.Advance(25);
            Assert.AreEqual(0,s.Elapsed); Assert.IsFalse(s.Accept()); Assert.IsFalse(s.Reject()); Assert.IsFalse(s.Move(RoomId.FRONT));
            s.SetPaused(false); Assert.IsTrue(s.Accept());
        }
        [Test] public void AcceptanceShockOccursOnlyOnce()
        {
            var c=Config(); var s=Kind(c,Oddity.Note); s.Accept(); float sanity=s.Sanity;
            Assert.IsFalse(s.Accept()); Assert.AreEqual(sanity,s.Sanity); Assert.AreEqual(c.maxSanity-c.acceptanceShock,sanity);
        }
        [Test] public void RejectionDoesNotApplyAcceptanceShock()
        {
            var c=Config(); var s=Kind(c,Oddity.Motion); s.Reject();
            Assert.AreEqual(c.maxSanity,s.Sanity); Assert.AreEqual(0,s.Money);
        }
        [Test] public void AbnormalRateIsDeterministicAndApproximatelyQuarter()
        {
            var c=Config(); c.abnormalChance=.25f; c.orderCount=4000;
            var a=new ShiftSession(c,21); var b=new ShiftSession(c,21); int abnormal=0;
            for(int i=0;i<4000;i++) { Assert.AreEqual(a.Current.Oddity,b.Current.Oddity); if(a.Current.Oddity!=Oddity.None) abnormal++; a.Reject(); b.Reject(); }
            Assert.That(abnormal,Is.InRange(850,1150));
        }
        [Test] public void CctvFreezesWanderingButNotClockOrSanity()
        {
            var c=Config(); c.incidentDelay=1; c.movementSeconds=0;
            var s=Kind(c,Oddity.Wander); Place(s,0); s.Advance(2);
            float before=s.Slots[0].IncidentSeconds, sanity=s.Sanity, time=s.Elapsed;
            s.Watch(RoomId.SHOWROOM); s.Advance(10);
            Assert.That(s.Slots[0].IncidentSeconds,Is.EqualTo(before).Within(.001)); Assert.Greater(s.Elapsed,time); Assert.Less(s.Sanity,sanity);
        }
        [Test] public void CctvCannotExtinguishFireOrPreventItsDeadline()
        {
            var c=Config(); c.incidentDelay=1; c.movementSeconds=0;
            var s=Kind(c,Oddity.Fire); Place(s,0); s.Advance(2); s.Watch(RoomId.SHOWROOM);
            Assert.IsFalse(s.Respond(0,ResponseTool.Blanket)); s.Advance(c.incidentDeadline+1);
            Assert.IsTrue(s.Slots[0].Damaged); Assert.Less(s.Money,72);
        }
        [Test] public void CorrectLocalResponseStopsIncident()
        {
            var c=Config(); c.incidentDelay=1; c.movementSeconds=0;
            var s=Kind(c,Oddity.Assault); Place(s,0); s.Advance(2);
            Assert.IsFalse(s.Respond(0,ResponseTool.Thread)); Assert.IsTrue(s.Respond(0,ResponseTool.Scissors));
            Assert.IsFalse(s.Slots[0].IncidentActive); s.Advance(50); Assert.IsFalse(s.Slots[0].Damaged);
        }
        [Test] public void DoorResponseSkipsDollsStillInShowroomAndUsesMostUrgentTarget()
        {
            var c=Config(); c.movementSeconds=0; c.incidentDelay=1;
            var s=Kind(c,Oddity.Wander); Place(s,0);
            // A saved shift can contain several wanderers in any slot order.
            var saved=s.Capture(); saved.issued=4; saved.current.id=4; saved.completed=3;
            for(int i=0;i<3;i++) saved.slots[i]=new SavedDisplayDoll {
                order=new SavedShiftOrder { id=i+1, templateId=c.templates[0].id, oddity=Oddity.Wander },
                incidentActive=true, secondsOnShelf=12, incidentSeconds=i*4, approachStage=i+1
            };
            s=ShiftSession.Restore(c,saved); s.Move(RoomId.FRONT);
            Assert.IsTrue(s.RespondAtDoor());
            Assert.IsTrue(s.Slots[0].IncidentActive); Assert.IsTrue(s.Slots[1].IncidentActive);
            Assert.IsFalse(s.Slots[2].IncidentActive);
            Assert.IsTrue(s.RespondAtDoor()); Assert.IsFalse(s.Slots[1].IncidentActive);
            Assert.IsFalse(s.RespondAtDoor()); Assert.IsTrue(s.Slots[0].IncidentActive);
        }
        [Test] public void DoorResponseRequiresLocalUnpausedInteractionOutsideCctv()
        {
            var c=Config(); c.movementSeconds=0; c.incidentDelay=1;
            var s=Kind(c,Oddity.Wander); Place(s,0); s.Advance(11);
            Assert.GreaterOrEqual(s.Slots[0].ApproachStage,2);
            Assert.IsFalse(s.RespondAtDoor());
            s.Move(RoomId.FRONT); s.SetPaused(true); Assert.IsFalse(s.RespondAtDoor());
            s.SetPaused(false); s.Watch(RoomId.FRONT); Assert.IsFalse(s.RespondAtDoor());
            s.Watch(null); Assert.IsTrue(s.RespondAtDoor());
        }
        [Test] public void FaintLimitEndsOnceAndRetryHasFreshState()
        {
            var c=Config(); c.maxSanity=10; c.faintRestore=10; c.faintTimeLoss=0; c.passiveDrainPerSecond=10;
            var s=new ShiftSession(c,1); int ended=0; s.OnEnded+=_=>ended++; s.Advance(10);
            Assert.AreEqual(3,s.Faints); Assert.AreEqual(1,ended); Assert.IsTrue(s.Report.Value.RestartRequired);
            var retry=new ShiftSession(c,1); Assert.AreEqual(0,retry.Faints); Assert.AreEqual(0,retry.Money);
        }
        [Test] public void WrongSlotAndFullShelfKeepPendingDoll()
        {
            var c=Config(); c.slotCount=1; c.movementSeconds=0; var s=new ShiftSession(c,1); Place(s,0); Repair(s); s.Move(RoomId.SHOWROOM);
            Assert.IsFalse(s.Place(-1)); Assert.IsFalse(s.Place(9)); Assert.IsFalse(s.Place(0)); Assert.AreEqual(ShiftPhase.ReadyToPlace,s.Phase);
            s.Advance(s.CollectionSeconds+1); Assert.IsTrue(s.Collect(0)); Assert.IsTrue(s.Place(0));
        }
        [Test] public void SeamCannotFinishByHoldingOrTeleporting()
        {
            var points=new[]{new Vector2(0,0),new Vector2(20,40),new Vector2(40,0),new Vector2(60,40)};
            var trace=new SeamTrace(points,10); Assert.IsFalse(trace.TryBegin(points[3])); Assert.IsTrue(trace.TryBegin(points[0]));
            for(int i=0;i<60;i++) trace.Move(points[0]); Assert.AreEqual(0,trace.Progress);
            trace.Move(points[3]); Assert.Less(trace.Progress,1);
        }
        [Test] public void SeamCanResumeAndFinishOrderedCurve()
        {
            var points=new Vector2[40]; for(int i=0;i<40;i++) points[i]=new Vector2(i*4,Mathf.Sin(i*.1f)*20);
            var trace=new SeamTrace(points,12); Assert.IsTrue(trace.TryBegin(points[0]));
            for(int i=1;i<20;i++) trace.Move(points[i]);
            trace.End(); float saved=trace.Progress; trace.Move(points[39]); Assert.AreEqual(saved,trace.Progress);
            Assert.IsTrue(trace.TryBegin(points[19])); for(int i=20;i<40;i++) trace.Move(points[i]);
            Assert.AreEqual(1,trace.Progress); Assert.Greater(trace.Accuracy,95);
        }
    }
}
