using System;
using UnityEngine;
using Phase = LiftOperator.PenaltyFloorController.Phase;

namespace LiftOperator
{
    public enum Stage
    {
        Arrival, BoardingDecision, Boarding, Dialogue, SelectFloor, Closing, Riding, PowerCut,
        TargetFloorReached, Exit, Protest, Ventilating, CloseDoors, ShiftCheck,
        Penalty, GameOver, Complete
    }

    // Здесь только правила одной смены. Сцена подписывается на события.
    public sealed class LiftSession
    {
        public event Action<Stage> Changed;
        public event Action Updated;
        public readonly ShiftPlan Plan;
        public readonly Visit[] Queue;
        public readonly PenaltyFloorController Penalty = new PenaltyFloorController();
        public readonly ViolationLog Log;
        public readonly int Day;
        public Visit Guest { get; private set; }
        public Stage State { get; private set; }
        public RuleResolver Rules { get; private set; }
        public RideClock Ride { get; private set; }
        public DateTime BoardingTime { get; private set; }
        public int Stop { get; private set; }
        public float Remaining { get; private set; }
        public bool Mask { get; private set; }
        public bool AC { get; private set; }
        public float Temperature { get; private set; } = 21;
        public string Line { get; private set; }
        public string Result { get; private set; }
        public bool DebugVisit { get; private set; }
        public bool IsLastShift => Day == manual.shifts.Length;
        public int JournalUses { get; private set; }
        public bool CanRead => Plan.journalLimit == 0 || JournalUses < Plan.journalLimit;
        public void ReadJournal() { if (CanRead) JournalUses++; }
        public bool MaskLocked => Rules.Has(Mechanic.Masks) && State >= Stage.Closing && State <= Stage.Exit;
        public bool Frozen => State == Stage.Penalty || State == Stage.GameOver || State == Stage.Complete;

        readonly StationManual manual;
        readonly System.Random noise;
        bool interrupted;
        int safeFloor = 1;
        public LiftSession(StationManual manual, int day, int seed)
        {
            this.manual = manual;
            noise = new System.Random(seed);
            Day = day;
            Plan = manual.shifts[day - 1];
            Queue = ShiftGenerator.Generate(Plan, seed);
            Log = new ViolationLog(manual);
            Penalty.Changed += OnPenalty;
        }

        public void Start() => Arrive(Queue[0]);

        public void TestPenalty()
        {
            if (Frozen) return;
            DebugVisit = true;
            Result = "Проверка аварийного маршрута";
            Penalty.Start(safeFloor);
        }

        public void Force(Visit guest)
        {
            if (Frozen) return;
            DebugVisit = true;
            Arrive(guest);
        }

        void Arrive(Visit guest)
        {
            Guest = guest;
            interrupted = false;
            Ride = new RideClock(Plan, safeFloor, (float)noise.NextDouble() * Plan.channelJitter);
            AC = Mask = false;
            Temperature = 21;
            Line = Result = "";
            BoardingTime = default;
            Resolve();
            Set(Stage.Arrival, 1.2f);
        }

        void Resolve()
        {
            Rules = new RuleResolver(manual.rules, Guest.Traits, Guest.Card.request,
                BoardingTime, Guest.Card.livingFlowers);
        }

        void Set(Stage stage, float seconds = 0)
        {
            State = stage;
            Remaining = seconds;
            Changed?.Invoke(stage);
            Updated?.Invoke();
        }

        public void Decide(bool admit)
        {
            if (State != Stage.BoardingDecision) return;
            bool mustRefuse = Rules.Has(Mechanic.Masks) && !Guest.Card.prefab.AllMasked;
            if (mustRefuse && admit) Fail("В группе был человек без маски");
            else if (!mustRefuse && !admit) Fail("Необоснованный отказ", Severity.Fine);
            else if (!admit) Finish("Группе отказано. Всё верно.");
            else
            {
                Line = Guest.Has(Traits.RedOutfit) && !string.IsNullOrEmpty(Guest.Card.redGreeting)
                    ? Guest.Card.redGreeting : Guest.Card.greeting;
                Set(Stage.Boarding, 1.9f);
            }
        }

        void Boarded(DateTime time)
        {
            BoardingTime = time;
            Resolve();
            if (Guest.Card.choices == Reply.None) Set(Stage.SelectFloor, Plan.floorSeconds);
            else Set(Stage.Dialogue, Plan.replySeconds);
        }

        public void Speak(Reply reply)
        {
            if (reply == Reply.None) return;
            if (State == Stage.Protest)
            {
                if (reply != Reply.Silence) Fail("Нельзя отвечать на возмущение");
                else Set(Stage.CloseDoors, Plan.replySeconds);
                return;
            }
            if (State != Stage.Dialogue || (reply != Reply.Silence && (Guest.Card.choices & reply) == 0)) return;
            var broken = Rules.Violation(reply);
            if (broken)
            {
                Fail("Нарушено правило разговора «" + broken.title + "»", broken.severity);
                return;
            }
            if (reply == Reply.AskFloor && !string.IsNullOrEmpty(Guest.Card.floorAnswer))
                Line = Guest.Card.floorAnswer;
            if (reply == Reply.Agree && Rules.Has(Mechanic.Television))
                Line = "Смотрите внимательно. Эту передачу не повторят.";
            Set(Stage.SelectFloor, Plan.floorSeconds);
        }

        public void RestartPower()
        {
            if (State == Stage.PowerCut) Set(Stage.Riding);
        }

        public void ChooseFloor(int floor)
        {
            if (State != Stage.SelectFloor || (floor != -2 && (floor < 1 || floor > 25))) return;
            if (Rules.Has(Mechanic.Masks) && !Mask)
            {
                Fail("Поездка начата без маски");
                return;
            }
            Ride.Start(floor, Rules.Has(Mechanic.Television));
            Set(Stage.Closing, 1);
        }

        public void OpenDoors()
        {
            if (State != Stage.TargetFloorReached) return;
            if (Rules.Has(Mechanic.Cold)) Set(Stage.Ventilating);
            else Set(Stage.Exit, Guest.Has(Traits.FestivalMask) ? 4.8f : 2.7f);
        }

        public void CloseDoors()
        {
            if (State == Stage.CloseDoors) Finish("Двери закрыты.");
            else if (State == Stage.Ventilating) Fail("Двери закрыты до восстановления температуры");
            else if (State == Stage.Protest) Fail("Сначала дайте пассажиру договорить");
        }

        public void ToggleMask()
        {
            if (Frozen || State == Stage.ShiftCheck) return;
            if (Mask && MaskLocked) { Fail("Маска снята до выхода последнего гостя"); return; }
            Mask = !Mask;
            Updated?.Invoke();
        }

        public void ToggleAC()
        {
            if (Frozen || State == Stage.ShiftCheck) return;
            AC = !AC;
            Updated?.Invoke();
        }

        public void TurnOffTV()
        {
            if (State != Stage.Riding || !Ride.ScreenOn) return;
            if (!Ride.ElevatorFrame) { Fail("На экране ещё не было лифта"); return; }
            Ride.SwitchOff();
            Updated?.Invoke();
        }

        public void Tick(float dt, DateTime now, bool looking)
        {
            if (dt <= 0) return;
            if (State == Stage.Penalty) { Penalty.Tick(dt); return; }
            if (Frozen) return;
            var stage = State;
            UpdateTemperature(dt);
            if (stage != State) return;
            if (State == Stage.Riding) { Travel(dt, looking); return; }
            if (State == Stage.PowerCut && Rules.Has(Mechanic.KeepLooking))
            {
                Ride.Observe(dt, looking);
                if (Ride.Away >= Plan.gazeGrace) { Fail("Вы отвернулись от мужчины с зонтом"); return; }
            }
            if (Remaining <= 0) return;
            Remaining = Mathf.Max(0, Remaining - dt);
            if (Remaining > 0) return;
            switch (State)
            {
                case Stage.Arrival: Set(Stage.BoardingDecision, Plan.decisionSeconds); break;
                case Stage.BoardingDecision: Fail("Пропущен вызов", Severity.Fine); break;
                case Stage.SelectFloor: Fail("Этаж не выбран вовремя"); break;
                case Stage.PowerCut: Fail("Питание не восстановлено"); break;
                case Stage.TargetFloorReached: Fail("Не открыли двери", Severity.Fine); break;
                case Stage.Boarding: Boarded(now); break;
                case Stage.Dialogue:
                case Stage.Protest: Speak(Reply.Silence); break;
                case Stage.Closing: Set(Stage.Riding); break;
                case Stage.Exit:
                    if (Rules.Has(Mechanic.Protest))
                    {
                        Line = Guest.Card.protest;
                        Set(Stage.Protest, Plan.replySeconds);
                    }
                    else Set(Stage.CloseDoors, Plan.doorSeconds);
                    break;
                case Stage.CloseDoors: Fail("Двери остались открыты"); break;
                case Stage.ShiftCheck: Next(); break;
            }
        }

        void UpdateTemperature(float dt)
        {
            if (Rules.Has(Mechanic.Cold) && State == Stage.CloseDoors) return;
            if (!Rules.Has(Mechanic.Cold) || State == Stage.ShiftCheck)
            {
                Temperature = Mathf.MoveTowards(Temperature, AC ? 19 : 21, 2 * dt);
                return;
            }
            bool airing = State == Stage.Ventilating && AC;
            Temperature = Mathf.MoveTowards(Temperature, airing ? 21 : -4, dt * (airing ? 5 : 6));
            if (airing && Temperature >= 21) Set(Stage.CloseDoors, Plan.doorSeconds);
        }

        void Travel(float dt, bool looking)
        {
            Ride.Advance(dt, looking);
            if (Rules.Has(Mechanic.KeepLooking) && Ride.Away >= Plan.gazeGrace)
                Fail("Вы отвернулись от мужчины с зонтом");
            else if (Ride.ScreenOn && Ride.Elapsed >= Ride.ScreenEnd)
                Fail("Кадр с лифтом пропущен");
            else if (Guest.PowerCut && !interrupted && !Ride.ScreenOn && Ride.Elapsed >= Ride.Duration * .45f)
            {
                interrupted = true;
                Set(Stage.PowerCut, Plan.restartSeconds);
            }
            else if (Ride.Elapsed >= Ride.Duration)
            {
                if (Ride.Target != Rules.Floor)
                {
                    var severity = Rules.Route ? Rules.Route.severity : Severity.Fine;
                    Fail($"Выбран этаж {Ride.Target}, нужен {Rules.Floor}", severity);
                    return;
                }
                safeFloor = Ride.Target;
                Set(Stage.TargetFloorReached, Plan.doorSeconds);
            }
        }

        void Fail(string reason, Severity severity = Severity.Critical)
        {
            Result = reason;
            if (Log.Record(Day, Stop + 1, Guest.Card.title, reason, severity)) Penalty.Start(safeFloor);
            else Finish(reason + "  /  Штраф " + manual.fine + " ₽");
        }

        void OnPenalty(Phase phase)
        {
            switch (phase)
            {
                case Phase.Detour:
                    Mask = AC = false;
                    Temperature = 21;
                    Set(Stage.Penalty);
                    break;
                case Phase.Off:
                    safeFloor = Penalty.ReturnFloor;
                    Ride = new RideClock(Plan, safeFloor);
                    Finish("Связь восстановлена.");
                    break;
                case Phase.Lost: Set(Stage.GameOver); break;
            }
        }

        void Finish(string reason)
        {
            Result = reason;
            Set(Stage.ShiftCheck, 2.4f);
        }

        void Next()
        {
            if (DebugVisit) DebugVisit = false;
            else Stop++;
            if (Stop >= Queue.Length) Set(Stage.Complete);
            else Arrive(Queue[Stop]);
        }
    }
}
