using UnityEngine;
using UnityEngine.UI;

namespace LiftOperator
{
    public sealed class MainMenu : MonoBehaviour
    {
        public Button resume;
        public GameObject select, options, about;
        public RuleBook book;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SettingsPanel.Apply();
            resume.interactable = ShiftProgress.Saved;
            select.SetActive(gameObject.scene.name == "DaySelectMenu");
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Play(int day) => ShiftProgress.Load(day);
        public void Continue() => Play(ShiftProgress.Day);
        public void Select() => select.SetActive(true);
        public void Settings() => options.SetActive(true);
        public void Read() => book.Show();
        public void Credits() => about.SetActive(true);

        public void Close()
        {
            select.SetActive(false);
            options.SetActive(false);
            about.SetActive(false);
            book.gameObject.SetActive(false);
        }

        public void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
