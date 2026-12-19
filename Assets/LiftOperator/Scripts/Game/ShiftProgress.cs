using UnityEngine;
using UnityEngine.SceneManagement;

namespace LiftOperator
{
    // Контрольная точка — начало смены.
    public static class ShiftProgress
    {
        const string Key = "Lift.Shift";
        public static int Day => PlayerPrefs.GetInt(Key, 1);
        public static bool Saved => PlayerPrefs.HasKey(Key);

        public static void Mark(int day)
        {
            PlayerPrefs.SetInt(Key, day);
            PlayerPrefs.Save();
        }

        public static void Load(int day)
        {
            Mark(day);
            Time.timeScale = 1;
            AudioListener.pause = false;
            SceneManager.LoadScene("day1");
        }

        public static void Menu()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            SceneManager.LoadScene("menu");
        }
    }
}
