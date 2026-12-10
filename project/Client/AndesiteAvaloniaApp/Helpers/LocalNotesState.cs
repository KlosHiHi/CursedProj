using System;
using System.Diagnostics;
using System.IO;

namespace AndesiteAvaloniaApp.Helpers
{
    public sealed class LocalNotesState
    {
        private LocalNotesState() { }

        private static readonly Lazy<LocalNotesState> _instance = new(() => new LocalNotesState());

        public static LocalNotesState Instance => _instance.Value;

        private static readonly string _settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Andesite", "hasnetwork.txt");

        private string _notesState = "";
        public string HasInternet
        {
            get => _notesState;
            set
            {
                _notesState = value;
                Save();
            }
        }

        public bool IsLocalNotesSaves()
        {
            var result = _notesState;

            return String.IsNullOrWhiteSpace(result)
                ? true
                : result == "Yes";
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_settingsPath))
                    _notesState = File.ReadAllText(_settingsPath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                _notesState = "";
            }
        }

        public void Save()
        {
            var dir = Path.GetDirectoryName(_settingsPath)!;

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            try
            {
                File.WriteAllText(_settingsPath, _notesState);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
            }
        }
    }
}
