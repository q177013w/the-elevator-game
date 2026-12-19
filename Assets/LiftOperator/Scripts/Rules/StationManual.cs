using UnityEngine;

namespace LiftOperator
{
    [CreateAssetMenu(menuName = "Лифтёр/Инструкция")]
    public sealed class StationManual : ScriptableObject
    {
        public ShiftPlan[] shifts;
        public PassengerRuleSO[] rules;
        public PassengerCard[] passengers;
        [TextArea(3, 10)] public string basics;
        [TextArea(3, 10)] public string lastPage;
        public int fine = 250;
        public int finesBeforePenalty = 3;
    }
}
