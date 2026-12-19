using System;

namespace LiftOperator
{
    // 17.5 — отдельный маршрут. В списке обычных этажей его нет.
    public sealed class PenaltyFloorController
    {
        public enum Phase { Off, Detour, Mother, Return, Lost }
        public enum Answer { Yes, WhoAreYou, KeepPlaying }
        public event Action<Phase> Changed;
        public Phase State { get; private set; }
        public float Remaining { get; private set; }
        public bool Active => State != Phase.Off;
        public int ReturnFloor { get; private set; }

        public void Start(int safeFloor)
        {
            if (Active) return;
            ReturnFloor = safeFloor;
            Set(Phase.Detour, 3f);
        }

        public void Tick(float seconds)
        {
            if (Remaining <= 0 || seconds <= 0) return;
            Remaining = Math.Max(0, Remaining - seconds);
            if (Remaining > 0) return;
            switch (State)
            {
                case Phase.Detour: Set(Phase.Mother, 15); break;
                case Phase.Mother: Set(Phase.Lost, 0); break;
                case Phase.Return: Set(Phase.Off, 0); break;
            }
        }

        public void Respond(Answer answer)
        {
            if (State != Phase.Mother) return;
            if (answer == Answer.KeepPlaying) Set(Phase.Return, 3f);
            else Set(Phase.Lost, 0);
        }

        void Set(Phase phase, float seconds)
        {
            State = phase;
            Remaining = seconds;
            Changed?.Invoke(phase);
        }
    }
}
