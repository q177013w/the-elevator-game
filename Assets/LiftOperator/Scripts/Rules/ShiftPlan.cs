using System;
using UnityEngine;

namespace LiftOperator
{
    [Serializable]
    public class Stop
    {
        public PassengerCard[] variants;
        [Tooltip("Добавочный признак меняет и костюм, и действующие правила.")]
        public bool redOutfit;
        public bool powerCut;
        public bool varyCoat;
    }

    [CreateAssetMenu(menuName = "Лифтёр/Смена")]
    public sealed class ShiftPlan : ScriptableObject
    {
        public string title;
        [TextArea(2, 5)] public string briefing;
        public Stop[] stops;
        public bool shuffle;
        [Min(0)] public int journalLimit;
        [Min(0)] public float decisionSeconds, floorSeconds, doorSeconds;
        [Min(1)] public float restartSeconds = 4;
        [Min(0)] public float channelJitter;
        [Min(2)] public float replySeconds = 10;
        [Min(0.1f)] public float gazeGrace = 0.6f;
        [Min(0.1f)] public float screenStart = 2.8f;
        [Min(0.1f)] public float screenWindow = 1.2f;
        [Min(0.1f)] public float secondsPerFloor = 0.36f;
    }
}
