#if UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LiftOperator.Tests
{
    public sealed class NightTests
    {
        StationManual data;
        LiftSession g;
        void Step(float seconds) => g.Tick(seconds, new DateTime(2026, 12, 19, 0, 0, 7), true);
        [SetUp]
        public void Setup()
        {
            data=AssetDatabase.LoadAssetAtPath<StationManual>("Assets/LiftOperator/StationManual.asset");
            g=new LiftSession(data,4,301);
            g.Start();
        }

        [Test]
        public void VoicesAndFacesAreAssets()
        {
            Assert.AreEqual(4,data.shifts.Length);
            foreach(var c in data.passengers)
            {
                Assert.IsNotNull(c.greetingVoice,c.title);
                Assert.Greater(c.greetingVoice.length,.75f,c.title);
                if(c.prefab.face)
                {
                    Assert.Greater(c.prefab.face.sharedMesh.vertexCount,2000);
                    Assert.AreEqual(2,c.prefab.face.sharedMesh.blendShapeCount);
                }
            }
        }

        [Test]
        public void WatchAndWetStayActiveInRed()
        {
            g.Force(new Visit(data.passengers[15],true));
            Step(2);g.Decide(true);Step(2);
            Assert.AreEqual(3,g.Rules.Active.Count);
            Assert.AreEqual(21,g.Rules.Floor);
            Assert.IsTrue(g.Rules.Has(Mechanic.KeepLooking));
            Assert.AreEqual(Reply.Silence,g.Rules.RequiredReply);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EmergencyBreaker(bool reset)
        {
            g.Force(new Visit(data.passengers[15],false,true));
            Step(2);g.Decide(true);Step(2);g.Speak(Reply.Silence);
            g.ChooseFloor(7);Step(1.1f);Step(2);
            Assert.AreEqual(Stage.PowerCut,g.State);
            if(reset)g.RestartPower();
            Step(4);
            Assert.AreEqual(reset?Stage.TargetFloorReached:Stage.Penalty,g.State);
        }

        [Test]
        public void LateFloorTimeout()
        {
            g.Force(new Visit(data.passengers[16]));
            Step(2);g.Decide(true);Step(2);Step(6);Step(9);
            Assert.AreEqual(Stage.Penalty,g.State);
        }

        [Test]
        public void LastNightJournal()
        {
            Assert.IsTrue(g.CanRead);g.ReadJournal();Assert.IsFalse(g.CanRead);
        }

        [Test]
        public void LateScreenChanges()
        {
            var times=Enumerable.Range(0,20).Select(i=>{
                var s=new LiftSession(data,4,i);s.Start();
                s.Force(new Visit(data.passengers[17]));
                return s.Ride.ScreenStart;
            });
            Assert.Greater(times.Distinct().Count(),10);
        }

        [Test]
        public void NoIntroInBuild()
        {
            CollectionAssert.AreEqual(new[]{"Assets/Scenes/menu.unity","Assets/Scenes/DaySelectMenu.unity","Assets/Scenes/day1.unity"},
                EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray());
        }
    }
}
#endif
