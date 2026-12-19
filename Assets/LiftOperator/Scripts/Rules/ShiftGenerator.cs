using System;

namespace LiftOperator
{
    public readonly struct Visit
    {
        public readonly PassengerCard Card;
        public readonly Traits Traits;
        public readonly bool PowerCut;
        public Visit(PassengerCard card, bool inRed = false, bool powerCut = false)
        {
            Card = card;
            PowerCut = powerCut;
            Traits = card.traits;
            if (inRed && card.prefab.redCoat && !Has(Traits.DecoyNormal))
                Traits |= Traits.RedOutfit;
        }
        public bool Has(Traits trait) => (Traits & trait) != 0;
    }

    public static class ShiftGenerator
    {
        // Один слот даёт одного пассажира. Слоты двойников не теряются при перемешивании.
        public static Visit[] Generate(ShiftPlan plan, int seed)
        {
            var random = new Random(seed);
            var visits = new Visit[plan.stops.Length];
            for (int i = 0; i < visits.Length; i++)
            {
                var slot = plan.stops[i];
                var card = slot.variants[random.Next(slot.variants.Length)];
                bool red = slot.redOutfit || (slot.varyCoat && random.Next(2) == 1);
                visits[i] = new Visit(card, red, slot.powerCut);
                if (!plan.shuffle) continue;
                int j = random.Next(i + 1);
                (visits[i], visits[j]) = (visits[j], visits[i]);
            }
            return visits;
        }
    }
}
