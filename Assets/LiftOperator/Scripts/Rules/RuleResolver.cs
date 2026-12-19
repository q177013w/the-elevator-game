using System;
using System.Collections.Generic;

namespace LiftOperator
{
    // Результат принадлежит одной поездке. Общие ассеты правил не меняются.
    public sealed class RuleResolver
    {
        public readonly List<PassengerRuleSO> Active = new List<PassengerRuleSO>();
        public PassengerRuleSO Route { get; private set; }
        public Mechanic Mechanics { get; private set; }
        public Reply RequiredReply { get; private set; }
        public int Floor { get; private set; }
        public bool Has(Mechanic mechanic) => (Mechanics & mechanic) != 0;

        public RuleResolver(IEnumerable<PassengerRuleSO> rules, Traits traits, int request,
                            DateTime boardingTime, int livingFlowers)
        {
            Floor = request;
            foreach (var rule in rules)
                if (rule && rule.Matches(traits, request)) Active.Add(rule);

            // Для этажа и ответа независимо выбираем наибольший приоритет. Ничья — по порядку в каталоге.
            int priority = int.MinValue;
            int replyPriority = int.MinValue;
            foreach (var rule in Active)
            {
                Mechanics |= rule.mechanics;
                if (rule.requiredReply != Reply.None && rule.priority > replyPriority)
                {
                    replyPriority = rule.priority;
                    RequiredReply = rule.requiredReply;
                }
                if (rule.destination == Destination.Requested || rule.priority <= priority) continue;
                priority = rule.priority;
                Route = rule;
                Floor = rule.GetFloor(request, boardingTime, livingFlowers);
            }
        }

        public PassengerRuleSO Violation(Reply answer)
        {
            foreach (var rule in Active)
            {
                if ((rule.forbidden & answer) != 0) return rule;
                if (rule.requiredReply != Reply.None && rule.requiredReply == RequiredReply
                    && answer != RequiredReply) return rule;
            }
            return null;
        }
    }
}
