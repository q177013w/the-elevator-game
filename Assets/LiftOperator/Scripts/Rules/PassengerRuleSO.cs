using System;
using UnityEngine;

namespace LiftOperator
{
    [Flags]
    public enum Traits
    {
        None = 0, Faceless = 1, WetUmbrella = 2, NormalWoman = 4,
        TVHead = 8, Bloody = 16, RedOutfit = 32, Void = 64,
        FestivalMask = 128, PocketWatch = 256, FlowerBouquet = 512,
        DecoyNormal = 1024, Child = 2048, Umbrella = 4096
    }

    [Flags]
    public enum Reply
    {
        None = 0, Silence = 1, Why = 2, Weather = 4, AskFloor = 8,
        Agree = 16, Answer = 32, Decline = 64
    }

    [Flags]
    public enum Mechanic
    {
        None = 0, KeepLooking = 1, Television = 2, Protest = 4,
        Cold = 8, Masks = 16, FalseAnswer = 32
    }

    public enum Destination { Requested, Fixed, Seconds, Minutes, LivingFlowers }
    public enum Severity { Fine, Critical }

    [CreateAssetMenu(menuName = "Лифтёр/Правило")]
    public sealed class PassengerRuleSO : ScriptableObject
    {
        public string title;
        [TextArea(2, 6)] public string note;
        [Header("Когда применять")]
        public Traits required;
        public Traits excluded = Traits.DecoyNormal;
        public bool checkRequest;
        public int requestedFloor;
        [Header("Маршрут")]
        public int priority;
        public Destination destination;
        public int fixedFloor = 1;
        [Header("Разговор и действия")]
        public Reply forbidden;
        public Reply requiredReply;
        public Mechanic mechanics;
        public Severity severity = Severity.Critical;

        public bool Matches(Traits traits, int request)
        {
            return (traits & required) == required && (traits & excluded) == 0
                && (!checkRequest || request == requestedFloor);
        }

        public int GetFloor(int request, DateTime boardingTime, int livingFlowers)
        {
            switch (destination)
            {
                case Destination.Fixed: return fixedFloor;
                case Destination.Seconds: return LastDigit(boardingTime.Second);
                case Destination.Minutes: return LastDigit(boardingTime.Minute);
                case Destination.LivingFlowers: return livingFlowers;
                default: return request;
            }
        }

        static int LastDigit(int number) => number % 10 == 0 ? 10 : number % 10;
    }
}
