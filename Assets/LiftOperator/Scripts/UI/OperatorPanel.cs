using System;
using UnityEngine;
using UnityEngine.UI;
using Phase = LiftOperator.PenaltyFloorController.Phase;

namespace LiftOperator
{
    public sealed class OperatorPanel : MonoBehaviour
    {
        public Text floor, clock, temperature, shift, fines, timestamp, air, mask;
        public Text heading, speech, timer, hint;
        public Text summaryTitle, summaryBody, nextLabel;
        public GameObject choices, decision, mothersAnswers, summary, tvButton;
        public ReplyButton[] replies;
        public Button open, close, journal;
        public Text uses;
        public GameObject breaker;
        public RectTransform linePanel;
        public Button[] floors;
        public Image airLamp, maskLamp;
        public Color lit, unlit, danger;
        public LiftSession Game { get; set; }
        public Action Advance, Replay;

        public void Admit(bool value) => Game.Decide(value);
        public void Floor(int value) => Game.ChooseFloor(value);
        public void Open() => Game.OpenDoors();
        public void Close() => Game.CloseDoors();
        public void AC() => Game.ToggleAC();
        public void Mask() => Game.ToggleMask();
        public void TV() => Game.TurnOffTV();
        public void Power() => Game.RestartPower();
        public void Mother(int choice) => Game.Penalty.Respond((PenaltyFloorController.Answer)choice);
        public void Restart() => Replay?.Invoke();
        public void Next() => Advance?.Invoke();
        public void Menu() => ShiftProgress.Menu();

        public void Refresh()
        {
            var g = Game;
            var state = g.State;
            bool dialogue = state == Stage.Dialogue || state == Stage.Protest;
            var available = state == Stage.Protest ? Reply.Silence | Reply.Answer : g.Guest.Card.choices;
            foreach (var b in replies) b.gameObject.SetActive((available & b.reply) != 0);
            choices.SetActive(dialogue);
            decision.SetActive(state == Stage.BoardingDecision);
            mothersAnswers.SetActive(g.Penalty.State == Phase.Mother);
            tvButton.SetActive(state == Stage.Riding && g.Ride.ScreenOn);
            breaker.SetActive(state == Stage.PowerCut);
            journal.interactable = g.CanRead && !g.Frozen;
            uses.text = g.Plan.journalLimit == 0 ? "ЖУРНАЛ   [ J ]"
                : $"ЖУРНАЛ   {g.Plan.journalLimit - g.JournalUses}/{g.Plan.journalLimit}";
            bool expanded = dialogue || decision.activeSelf || mothersAnswers.activeSelf || tvButton.activeSelf || breaker.activeSelf;
            linePanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, expanded ? 174 : 101);
            open.interactable = state == Stage.TargetFloorReached;
            close.interactable = state == Stage.CloseDoors || state == Stage.Ventilating || state == Stage.Protest;
            for (int i = 0; i < floors.Length; i++)
            {
                floors[i].interactable = state == Stage.SelectFloor;
                int number = i == 0 ? -2 : i;
                var colors = floors[i].colors;
                colors.disabledColor = state >= Stage.Closing && state <= Stage.CloseDoors && number == g.Ride.Target
                    ? new Color(1f, .52f, .26f) : new Color(.56f, .56f, .56f);
                floors[i].colors = colors;
            }
            timestamp.text = g.Guest.Has(Traits.PocketWatch) && g.BoardingTime != default
                ? "ПОСАДКА   " + g.BoardingTime.ToString("HH:mm:ss") : "";
            shift.text = $"СМЕНА  {g.Day:00}   /   {Math.Min(g.Stop + 1, g.Queue.Length):00} · {g.Queue.Length:00}";
            fines.text = g.Log.Total == 0 ? "ШТРАФОВ НЕТ" : $"ШТРАФ   {g.Log.Total} ₽";
            mask.text = g.Mask ? "СНЯТЬ МАСКУ" : "МАСКА";
            air.text = g.AC ? "ВОЗДУХ   ВКЛ" : "ВОЗДУХ   ВЫКЛ";
            maskLamp.color = g.Mask ? lit : unlit;
            airLamp.color = g.AC ? lit : unlit;
            summary.SetActive(state == Stage.GameOver || state == Stage.Complete);
            heading.color = g.Frozen ? danger : lit;
            Message();
        }

        void Say(string title, string line, string help = "")
        {
            heading.text = title;
            speech.text = line;
            hint.text = help;
        }

        void Message()
        {
            var g = Game;
            switch (g.State)
            {
                case Stage.Arrival: Say("ВЫЗОВ", "Кто-то ждёт у дверей."); break;
                case Stage.BoardingDecision: Say("ПОСАДКА", "Впустить пассажира?"); break;
                case Stage.Boarding: Say("ПОСАДКА", g.Line); break;
                case Stage.Dialogue: Say("ПАССАЖИР", g.Line); break;
                case Stage.SelectFloor: Say("ВЫБЕРИТЕ ЭТАЖ", g.Line); break;
                case Stage.Closing: Say("ОТПРАВЛЕНИЕ", "Двери закрываются."); break;
                case Stage.Riding:
                    Say("В ПУТИ", g.Ride.ScreenOn ? "«Не переключайтесь…»" : "Этаж  " + g.Ride.Target,
                        g.Ride.ScreenOn ? "T — выключить экран" : "");
                    break;
                case Stage.PowerCut: Say("ОБРЫВ ЦЕПИ", "Кабина встала. Верните питание.", "Резервная линия"); break;
                case Stage.TargetFloorReached: Say("ПРИБЫТИЕ", "Откройте двери."); break;
                case Stage.Exit: Say("ВЫХОД", "Подождите, пока проход освободится."); break;
                case Stage.Protest: Say("ПАССАЖИР", g.Line); break;
                case Stage.Ventilating: Say("СКВОЗНЯК", "Из шахты тянет ледяным воздухом."); break;
                case Stage.CloseDoors: Say("ВЫХОД", "Закройте двери."); break;
                case Stage.ShiftCheck: Say("ЖУРНАЛ СМЕНЫ", g.Result); break;
                case Stage.Penalty:
                    if (g.Penalty.State == Phase.Mother) Say("МАМА", "Сынок, пора домой кушать. Ты идёшь?");
                    else if (g.Penalty.State == Phase.Return) Say("МАМА", "Ну ладно… Только недолго.");
                    else Say("СБОЙ МАРШРУТА", string.IsNullOrEmpty(g.Result) ? "Лифт не отвечает." : g.Result);
                    break;
                case Stage.GameOver:
                    summaryTitle.text = "ПОРА ДОМОЙ";
                    summaryBody.text = "Ты больше не вернулся на работу.\n" + g.Result;
                    nextLabel.text = "Начать смену заново";
                    break;
                case Stage.Complete:
                    summaryTitle.text = g.IsLastShift ? "РАССВЕТ" : "СМЕНА ЗАКОНЧЕНА";
                    summaryBody.text = $"Вызовов  {g.Queue.Length}     Нарушений  {g.Log.Lines.Count}\nСумма штрафов  {g.Log.Total} ₽";
                    nextLabel.text = g.IsLastShift ? "Главное меню" : "Следующая смена";
                    break;
            }
        }

        public void ReadMeters(DateTime now)
        {
            var g = Game;
            clock.text = now.ToString("HH:mm:ss");
            temperature.text = g.Temperature.ToString("0.0") + " °C";
            temperature.color = g.Temperature < 15 ? new Color(.49f, .84f, 1) : lit;
            floor.color = g.Penalty.Active || g.State == Stage.PowerCut ? danger : lit;
            bool blink = g.Penalty.State == Phase.Detour && SettingsPanel.Flicker && (int)(g.Penalty.Remaining * 4) % 2 == 0;
            floor.font = g.Penalty.Active ? temperature.font : clock.font;
            floor.text = blink || g.State == Stage.PowerCut ? "--" : g.Penalty.Active ? "17.5" : g.Ride.Floor.ToString();
            float left = g.Penalty.State == Phase.Mother ? g.Penalty.Remaining : g.Remaining;
            bool show = g.State == Stage.Dialogue || g.State == Stage.Protest || g.Penalty.State == Phase.Mother
                || g.State == Stage.CloseDoors || g.State == Stage.PowerCut || g.State == Stage.SelectFloor
                || g.State == Stage.TargetFloorReached || g.State == Stage.BoardingDecision;
            timer.color = left < 3 ? danger : lit;
            timer.text = show && left > 0 ? Mathf.CeilToInt(left) + " с" : "";
        }
    }
}
