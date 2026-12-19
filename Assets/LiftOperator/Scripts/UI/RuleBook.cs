using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LiftOperator
{
    public sealed class RuleBook : MonoBehaviour
    {
        public StationManual manual;
        public Text leftTitle, rightTitle, leftBody, rightBody, counter;
        public Button back, next;
        int page;
        List<string> log;

        public void Show(List<string> lines = null)
        {
            log = lines;
            gameObject.SetActive(true);
            Read(0);
        }

        public void Read(int direction)
        {
            int spreads = 1 + (manual.rules.Length + 1) / 2;
            if (log != null && log.Count > 0) spreads++;
            page = Mathf.Clamp(page + direction, 0, spreads - 1);
            counter.text = $"{page + 1}  /  {spreads}";
            back.interactable = page > 0;
            next.interactable = page < spreads - 1;
            if (page == 0)
            {
                leftTitle.text = "Инструкция";
                leftBody.text = manual.basics;
                rightTitle.text = "Записка сменщика";
                rightBody.text = manual.lastPage;
            }
            else
            {
                int first = (page - 1) * 2;
                if (first < manual.rules.Length)
                {
                    Page(first, leftTitle, leftBody);
                    Page(first + 1, rightTitle, rightBody);
                }
                else
                {
                    leftTitle.text = "Нарушения";
                    rightTitle.text = "Продолжение";
                    leftBody.text = rightBody.text = "";
                    for (int i = 0; i < log.Count; i++)
                        (i < 3 ? leftBody : rightBody).text += log[i] + "\n\n";
                }
            }
        }

        void Page(int index, Text title, Text body)
        {
            if (index >= manual.rules.Length) { title.text = body.text = ""; return; }
            var rule = manual.rules[index];
            title.text = rule.title;
            body.text = $"СЛУЖЕБНАЯ ЗАПИСКА №{index + 1:00}\n\n" + rule.note;
        }
    }
}
