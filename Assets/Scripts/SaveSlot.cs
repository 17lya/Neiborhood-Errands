using System;
using System.IO;
using UnityEngine;

namespace NeighborhoodErrands
{
    public sealed class SaveSlot
    {
        private readonly string path;
        private string Backup => path + ".bak";

        public SaveSlot(string directory)
        {
            path = Path.Combine(directory, "neighborhood-v1.json");
        }

        public string Write(ErrandState state)
        {
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(pending, JsonUtility.ToJson(state, true));
                if (File.Exists(path) && ReadFile(path) != null)
                    File.Replace(pending, path, Backup);
                else if (File.Exists(path))
                    File.Replace(pending, path, null);
                else
                    File.Move(pending, path);
                return "Progress saved.";
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return "Save failed. " + error.Message;
            }
        }

        public ErrandState Read(out string message)
        {
            ErrandState state = ReadFile(path);
            message = "Progress loaded.";
            if (state != null)
                return state;

            state = ReadFile(Backup);
            message = state != null ? "Recovered the previous save." : "No readable save found.";
            return state;
        }

        private static ErrandState ReadFile(string candidate)
        {
            try
            {
                if (!File.Exists(candidate))
                    return null;
                string json = File.ReadAllText(candidate);
                var state = new ErrandState { version = 0 };
                JsonUtility.FromJsonOverwrite(json, state);
                return state.IsValid() ? state : null;
            }
            catch (Exception error) when (error is IOException ||
                error is UnauthorizedAccessException || error is ArgumentException)
            {
                return null;
            }
        }
    }
}
