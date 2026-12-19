using UnityEngine;
using UnityEngine.UI;

namespace LiftOperator
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        public Slider volume, sensitivity;
        public Toggle flicker;
        public static float Sensitivity => PlayerPrefs.GetFloat("Lift.Look", 2.6f);
        public static bool Flicker => PlayerPrefs.GetInt("Lift.Flicker", 1) == 1;
        public static void Apply() => AudioListener.volume = PlayerPrefs.GetFloat("Lift.Sound", .75f);

        void OnEnable()
        {
            volume.SetValueWithoutNotify(PlayerPrefs.GetFloat("Lift.Sound", .75f));
            sensitivity.SetValueWithoutNotify(Sensitivity);
            flicker.SetIsOnWithoutNotify(Flicker);
        }

        public void Save()
        {
            PlayerPrefs.SetFloat("Lift.Sound", volume.value);
            PlayerPrefs.SetFloat("Lift.Look", sensitivity.value);
            PlayerPrefs.SetInt("Lift.Flicker", flicker.isOn ? 1 : 0);
            Apply();
        }

        void OnDisable() => PlayerPrefs.Save();
    }
}
