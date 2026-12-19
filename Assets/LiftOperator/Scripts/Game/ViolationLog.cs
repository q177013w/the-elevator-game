using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiftOperator
{
    public sealed class ViolationLog
    {
        public event Action<string> Recorded;
        public readonly List<string> Lines = new List<string>();
        public int Total { get; private set; }
        public int Warnings { get; private set; }

        readonly StationManual manual;
        public ViolationLog(StationManual settings) => manual = settings;

        public bool Record(int shift, int stop, string passenger, string reason, Severity severity)
        {
            Total += manual.fine;
            Warnings++;
            bool critical = severity == Severity.Critical || Warnings >= manual.finesBeforePenalty;
            if (critical) Warnings = 0;
            string line = $"Смена {shift}, вызов {stop}. {passenger} — {reason} (−{manual.fine} ₽)";
            Lines.Add(line);
            Debug.Log("[Лифтёр] " + line + (critical ? " / 17.5" : ""));
            Recorded?.Invoke(line);
            return critical;
        }
    }
}
