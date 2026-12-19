using System;
using UnityEngine;

namespace LiftOperator
{
    public sealed class RideClock
    {
        public int Floor { get; private set; }
        public int Target { get; private set; }
        public float Elapsed { get; private set; }
        public float Duration { get; private set; }
        public float Away { get; private set; }
        public bool ScreenOn { get; private set; }
        public bool ElevatorFrame => ScreenOn && Elapsed >= ScreenStart && Elapsed < ScreenEnd;
        public float ScreenStart { get; }
        public float ScreenEnd => ScreenStart + plan.screenWindow;

        readonly ShiftPlan plan;
        int from;
        public RideClock(ShiftPlan plan, int floor, float offset = 0)
        {
            this.plan = plan;
            ScreenStart = plan.screenStart + offset;
            Floor = floor;
        }

        public void Start(int target, bool television)
        {
            Target = target;
            from = Floor == -2 ? 0 : Floor;
            int to = Target == -2 ? 0 : Target;
            ScreenOn = television;
            Duration = Mathf.Max(3.6f, Mathf.Abs(to - from) * plan.secondsPerFloor);
            if (television) Duration = Mathf.Max(Duration, ScreenEnd + 1);
            Elapsed = Away = 0;
        }

        public void Advance(float dt, bool looking)
        {
            Elapsed += dt;
            Observe(dt, looking);
            int to = Target == -2 ? 0 : Target;
            int steps = Mathf.FloorToInt(Math.Abs(to - from) * Mathf.Clamp01(Elapsed / Duration));
            int display = from + Math.Sign(to - from) * steps;
            Floor = display == 0 ? -2 : display;
        }

        public void Observe(float seconds, bool looking) => Away = looking ? 0 : Away + seconds;

        public void SwitchOff() => ScreenOn = false;
    }
}
