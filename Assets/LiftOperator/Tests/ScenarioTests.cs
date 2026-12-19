#if UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Answer = LiftOperator.PenaltyFloorController.Answer;
using Phase = LiftOperator.PenaltyFloorController.Phase;

namespace LiftOperator.Tests
{
    public sealed class ScenarioTests
    {
        StationManual data;
        LiftSession g;
        static readonly DateTime Now = new DateTime(2026, 12, 18, 22, 38, 40);
        void Step(float time, bool gaze = true) => g.Tick(time, Now, gaze);

        [SetUp]
        public void SetUp()
        {
            data = AssetDatabase.LoadAssetAtPath<StationManual>("Assets/LiftOperator/StationManual.asset");
            g = new LiftSession(data, 1, 150);
            g.Start();
        }

        void Board(int index, bool red = false)
        {
            g.Force(new Visit(data.passengers[index], red));
            Step(2);
            g.Decide(true);
            Step(2);
        }

        void Ride(int floor)
        {
            g.Speak(Reply.Silence);
            g.ChooseFloor(floor);
            Step(1.1f);
            Assert.AreEqual(Stage.Riding, g.State);
        }

        [TestCase(0, 8)]
        [TestCase(1, 12)]
        [TestCase(2, 6)]
        [TestCase(3, 18)]
        [TestCase(4, 14)]
        [TestCase(5, 21)]
        [TestCase(6, 15)]
        [TestCase(7, 24)]
        [TestCase(8, 10)]
        [TestCase(9, 4)]
        [TestCase(10, -2)]
        [TestCase(12, 25)]
        [TestCase(13, 3)]
        [TestCase(14, 5)]
        [TestCase(15, 10)]
        [TestCase(16, 9)]
        [TestCase(17, 7)]
        public void CorrectFloor(int index, int floor)
        {
            Board(index);
            Assert.AreEqual(floor, g.Rules.Floor);
        }

        [Test]
        public void AllShiftsFinishWithoutFines()
        {
            for (int day = 1; day <= data.shifts.Length; day++)
            for (int seed = 0; seed < 30; seed++)
            {
                g = new LiftSession(data, day, seed);
                g.Start();
                foreach (var visit in g.Queue)
                {
                    Assert.AreEqual(Stage.Arrival, g.State);
                    Step(2);
                    bool deny = visit.Has(Traits.FestivalMask) && !visit.Card.prefab.AllMasked;
                    g.Decide(!deny);
                    if (!deny)
                    {
                        Step(2);
                        if (visit.Has(Traits.FestivalMask)) g.ToggleMask();
                        if (visit.Has(Traits.TVHead)) g.Speak(Reply.Agree);
                        Ride(g.Rules.Floor);
                        if (visit.Has(Traits.TVHead))
                        {
                            Step(g.Ride.ScreenStart + .05f);
                            g.TurnOffTV();
                        }
                        Step(24);
                        if(visit.PowerCut)
                        {
                            Assert.AreEqual(Stage.PowerCut,g.State);
                            g.RestartPower();
                            Step(24);
                        }
                        Assert.AreEqual(Stage.TargetFloorReached, g.State);
                        if (visit.Has(Traits.Void)) g.ToggleAC();
                        g.OpenDoors();
                        Step(6);
                        if (visit.Has(Traits.Bloody)) g.Speak(Reply.Silence);
                        Assert.AreEqual(Stage.CloseDoors, g.State);
                        g.CloseDoors();
                    }
                    Assert.AreEqual(Stage.ShiftCheck, g.State);
                    Step(3);
                }
                Assert.AreEqual(Stage.Complete, g.State);
                Assert.AreEqual(0, g.Log.Total);
            }
        }

        [TestCase(0, Reply.Why)]
        [TestCase(1, Reply.Weather)]
        [TestCase(1, Reply.Answer)]
        [TestCase(2, Reply.Answer)]
        [TestCase(3, Reply.Decline)]
        [TestCase(5, Reply.AskFloor)]
        public void ForbiddenReply(int index, Reply reply)
        {
            Board(index);
            g.Speak(reply);
            Assert.AreEqual(Phase.Detour, g.Penalty.State);
            Assert.AreEqual(1, g.Log.Lines.Count);
        }

        [Test]
        public void WrongFloorAndRestart()
        {
            Board(0); Ride(-2); Step(15);
            Assert.AreEqual(Phase.Detour, g.Penalty.State);
            Step(3.1f);
            g.Penalty.Respond(Answer.KeepPlaying); Step(3.1f);
            Assert.AreEqual(1, g.Ride.Floor);
            Step(2.5f);
            Assert.AreEqual(Stage.Arrival, g.State);
            Assert.IsFalse(g.Mask || g.AC);
            Assert.AreEqual(1, g.Log.Lines.Count);
        }

        [TestCase(Answer.Yes)]
        [TestCase(Answer.WhoAreYou)]
        public void BadAnswer(Answer answer)
        {
            g.TestPenalty();
            Step(4); g.Penalty.Respond(answer);
            Assert.AreEqual(Stage.GameOver, g.State);
            g.Penalty.Respond(Answer.KeepPlaying);
            Assert.AreEqual(Stage.GameOver, g.State);
        }

        [Test]
        public void TimeoutAndBlocking()
        {
            g.TestPenalty();
            g.Speak(Reply.Silence); g.ChooseFloor(2); g.Decide(true);
            g.Penalty.Respond(Answer.KeepPlaying);
            Assert.AreEqual(Phase.Detour, g.Penalty.State);
            Step(3); Step(16);
            Assert.AreEqual(Stage.GameOver, g.State);
        }

        [Test]
        public void RedOverridesOnlyFloor()
        {
            Board(1,true);
            Assert.AreEqual(21,g.Rules.Floor);
            Assert.IsTrue(g.Rules.Has(Mechanic.KeepLooking));
            g.Speak(Reply.Answer);
            Assert.IsTrue(g.Penalty.Active);
        }

        [Test]
        public void GazeMustBeContinuous()
        {
            Board(1,true); Ride(21);
            Step(.5f,false); Step(.05f); Step(.6f,false);
            Assert.AreEqual(Stage.Riding, g.State);
            Step(.1f,false);
            Assert.AreEqual(Phase.Detour,g.Penalty.State);
        }

        [Test]
        public void RejectUnmaskedGroup()
        {
            Board(11);
            Assert.AreEqual(Phase.Detour, g.Penalty.State);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NoMaskOrRemovedDuringExit(bool worn)
        {
            Board(7);
            if(worn)g.ToggleMask();
            g.Speak(Reply.Silence);g.ChooseFloor(24);
            if(worn){Step(1);Step(14);g.OpenDoors();Step(4.5f);g.ToggleMask();}
            Assert.AreEqual(Phase.Detour,g.Penalty.State);
        }

        [Test]
        public void IgnoreUntilTimeout()
        {
            Board(2);Step(12);
            Assert.AreEqual(Stage.SelectFloor,g.State);
            g.ChooseFloor(0);g.ChooseFloor(-1);g.ChooseFloor(26);
            Assert.AreEqual(Stage.SelectFloor,g.State);
            Ride(6);g.ChooseFloor(2);g.OpenDoors();
            Assert.AreEqual(6,g.Ride.Target);
            Assert.AreEqual(Stage.Riding,g.State);
        }

        [Test]
        public void LieDoesNotChangeRoute()
        {
            Board(9);g.Speak(Reply.AskFloor);
            Assert.IsTrue(g.Line.Contains("17"));
            Assert.AreEqual(4,g.Rules.Floor);
        }

        [Test]
        public void ClockStaysLatched()
        {
            Board(8);
            g.Tick(6,Now.AddSeconds(6),true);
            Assert.AreEqual(10,g.Rules.Floor);
            Assert.AreEqual(8,data.rules[8].GetFloor(1,Now.AddSeconds(8),0));
        }

        [TestCase(-.01f, true)]
        [TestCase(0f, false)]
        [TestCase(.35f, false)]
        [TestCase(1.56f, true)]
        public void TVWindow(float offset,bool penalty)
        {
            Board(3);g.Speak(Reply.Agree);Ride(18);
            Step(g.Plan.screenStart+offset);
            g.TurnOffTV();
            Assert.AreEqual(penalty,g.Penalty.Active);
        }

        [Test]
        public void ProtestMustBeIgnored()
        {
            Board(4); Ride(14); Step(17); g.OpenDoors(); Step(3);
            Assert.AreEqual(Stage.Protest,g.State);
            g.Speak(Reply.Answer);
            Assert.IsTrue(g.Penalty.Active);
        }

        [Test]
        public void ColdRequiresCoolingAndOpenDoors()
        {
            Board(6); Ride(15); Step(13); g.OpenDoors(); Step(9);
            Assert.AreEqual(Stage.Ventilating,g.State);
            Assert.Less(g.Temperature,0);
            g.ToggleAC();Step(3);Assert.Less(g.Temperature,21);
            Step(2);Assert.AreEqual(Stage.CloseDoors,g.State);
            Assert.AreEqual(21,g.Temperature);
        }

        [Test]
        public void ThreeFines()
        {
            for(int i=0;i<3;i++){g.Force(new Visit(data.passengers[10]));Step(2);g.Decide(false);}
            Assert.AreEqual(3*data.fine,g.Log.Total);
            Assert.IsTrue(g.Penalty.Active);
        }
    }
}
#endif
