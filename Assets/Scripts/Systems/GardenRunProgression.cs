using UnityEngine;

namespace GardenRun.Systems
{
    /// <summary>Persists completed levels and derives which scenes are available.</summary>
    public static class GardenRunProgression
    {
        private static readonly string[] SceneNames = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05" };
        private static readonly string[] LevelNames = { "Pradera", "Territorio enemigo", "Cruce del arroyo", "Jardín inundado", "Hormiguero" };
        private const string KeyPrefix = "GardenRun.Progress.";
        private static string _activePrefix = KeyPrefix;

        public static int LevelCount => SceneNames.Length;
        public static bool CampaignComplete => IsCompleted(SceneNames[SceneNames.Length - 1]);

        public static string SceneAt(int index) => index >= 0 && index < SceneNames.Length ? SceneNames[index] : string.Empty;
        public static string DisplayName(string sceneName)
        {
            int index = System.Array.IndexOf(SceneNames, sceneName);
            return index >= 0 ? LevelNames[index] : sceneName;
        }

        public static bool IsCompleted(string sceneName) => PlayerPrefs.GetInt(_activePrefix + "Completed." + sceneName, 0) == 1;

        public static bool IsUnlocked(int index)
        {
            if (index <= 0) return index == 0;
            if (index >= SceneNames.Length) return false;
            return IsCompleted(SceneNames[index - 1]);
        }

        public static void RecordCompletion(string sceneName)
        {
            if (System.Array.IndexOf(SceneNames, sceneName) < 0) return;
            PlayerPrefs.SetInt(_activePrefix + "Completed." + sceneName, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Uses a disposable isolated PlayerPrefs namespace for progression checks.</summary>
        public static void BeginIsolatedTestProfile(string id)
        {
            _activePrefix = "GardenRun.Test." + (string.IsNullOrWhiteSpace(id) ? "Default" : id) + ".";
            for (int i = 0; i < SceneNames.Length; i++) PlayerPrefs.DeleteKey(_activePrefix + "Completed." + SceneNames[i]);
            PlayerPrefs.Save();
        }

        public static void EndIsolatedTestProfile()
        {
            _activePrefix = KeyPrefix;
        }
    }
}
