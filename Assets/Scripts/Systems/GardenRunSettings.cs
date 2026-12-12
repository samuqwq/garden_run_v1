using UnityEngine;

namespace GardenRun.Systems
{
    public static class GardenRunSettings
    {
        private const string PerspectiveKey = "GardenRun.CameraPerspective";
        private const string VolumeKey = "GardenRun.MasterVolume";

        public static bool FirstPerson => PlayerPrefs.GetInt(PerspectiveKey, 0) == 1;
        public static float MasterVolume => PlayerPrefs.GetFloat(VolumeKey, 0.8f);

        public static void SetFirstPerson(bool enabled)
        {
            PlayerPrefs.SetInt(PerspectiveKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetMasterVolume(float value)
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            Apply();
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
        }
    }
}
