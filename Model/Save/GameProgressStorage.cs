using System.Text.Json;

namespace CatMergeRowPaw.Model.Save
{
    public static class GameProgressStorage
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
        };

        public static string SaveFilePath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CatMergeRowPaw",
                "progress.json");

        private static string SavePath => SaveFilePath;

        public static bool DeleteSave()
        {
            try
            {
                if (!File.Exists(SavePath))
                {
                    return true;
                }

                File.Delete(SavePath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryLoad(out GameSaveData data)
        {
            data = new GameSaveData();
            try
            {
                if (!File.Exists(SavePath))
                {
                    return false;
                }

                var json = File.ReadAllText(SavePath);
                var loaded = JsonSerializer.Deserialize<GameSaveData>(json, JsonOptions);
                if (loaded == null)
                {
                    return false;
                }

                data = loaded;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void Save(GameSaveData data)
        {
            try
            {
                var directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(data, JsonOptions);
                File.WriteAllText(SavePath, json);
            }
            catch
            {
                // ignore IO errors for temp dev saves
            }
        }
    }
}
