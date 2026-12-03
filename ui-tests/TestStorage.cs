namespace Ecm.UiChecks
{
    internal static class TestStorage
    {
        public static string RunRoot { get; set; } = "";
        public static string CurrentDirectory { get; private set; } = "";
        public static void Begin(string scenario)
        {
            CurrentDirectory = Path.Combine(RunRoot, "data", scenario);
            string root = Path.GetFullPath(RunRoot) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(CurrentDirectory).StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unsafe test data path.");
            // Every run has a new GUID directory. No pre-existing data is deleted.
            if (Directory.Exists(CurrentDirectory))
                throw new InvalidOperationException("Test scenario directory already exists.");
            Directory.CreateDirectory(CurrentDirectory);
        }
    }
}

namespace ErasmusCourseManager.WinForms.Configuration
{
    // Test-only replacement. The application's real AppSettings.cs is not compiled
    // into the test runner and is never edited on disk.
    public static class AppSettings
    {
        public static string DataDirectory => !string.IsNullOrEmpty(Ecm.UiChecks.TestStorage.CurrentDirectory)
            ? Ecm.UiChecks.TestStorage.CurrentDirectory
            : throw new InvalidOperationException("Test storage has not been initialized.");
        public static string DataFilePath => Path.Combine(DataDirectory, "application-data.txt");
    }
}
