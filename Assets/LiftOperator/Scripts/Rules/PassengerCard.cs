using UnityEngine;

namespace LiftOperator
{
    [CreateAssetMenu(menuName = "Лифтёр/Пассажир")]
    public sealed class PassengerCard : ScriptableObject
    {
        public string title;
        public PassengerView prefab;
        public AudioClip greetingVoice, answerVoice, protestVoice;
        public AudioClip redVoice;
        [TextArea] public string redGreeting;
        public Traits traits;
        public int request = 1;
        [TextArea] public string greeting;
        [TextArea] public string floorAnswer;
        [TextArea] public string protest;
        public Reply choices = Reply.Silence | Reply.AskFloor;
        public int livingFlowers => prefab ? prefab.LivingFlowers : 0;
    }
}
