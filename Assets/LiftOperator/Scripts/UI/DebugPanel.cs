using System;
using UnityEngine;
using UnityEngine.UI;

namespace LiftOperator
{
    public sealed class DebugPanel : MonoBehaviour
    {
        public ShiftController host;
        public Text meters, lastFault;
        public Toggle inRed, zero;
        public float Speed { get; private set; } = 1;
        public bool Hold { get; private set; }
        public DateTime Now => zero.isOn ? DateTime.Today.AddHours(23).AddMinutes(40) : DateTime.Now;

        public void Toggle()
        {
            if (host.Paused) host.Begin();
            gameObject.SetActive(!gameObject.activeSelf);
            if (!gameObject.activeSelf) SetRate(1);
        }

        public void Spawn(int index)
        {
            var card = host.manual.passengers[index];
            host.Game.Force(new Visit(card, inRed.isOn));
        }

        public void TestMother() => host.Game.TestPenalty();
        public void SetRate(float multiplier)
        {
            Hold = multiplier == 0;
            if (!Hold) Speed = multiplier;
            host.SyncPause();
        }

        public void SingleStep()
        {
            SetRate(0);
            host.Step(.1f);
        }

        public void Read(LiftSession g)
        {
            meters.text = $"{g.State}  /  {g.Penalty.State}\n{g.Guest.Traits}\n" +
                $"Этаж {g.Rules.Floor}    Время {g.Remaining:0.0}    17.5  {g.Penalty.Remaining:0.0}\n" +
                $"Взгляд {g.Ride.Away:0.00} / {g.Plan.gazeGrace:0.00}    Цветы {g.Guest.Card.livingFlowers}\n" +
                $"ТВ {g.Ride.Elapsed:0.00}    [{g.Ride.ScreenStart:0.00} … {g.Ride.ScreenEnd:0.00})";
            var log = g.Log.Lines;
            lastFault.text = log.Count > 0 ? log[log.Count - 1] : "Нарушений нет";
        }
    }
}
