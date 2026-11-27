namespace XrmFileMigration.Logger
{
    public static class ErrorLogger
    {
        private static readonly string FolderPath =
            Path.Combine(AppContext.BaseDirectory, "ExecutionLogs");

        private static readonly string FilePath =
            Path.Combine(FolderPath, $"ErrorLog_{DateTime.Now:yyyyMMdd}.txt");

        private static readonly object SyncRoot = new();

        static ErrorLogger()
        {
            Directory.CreateDirectory(FolderPath);
        }

        public static void LogError(string context, Exception ex)
        {
            var entry =
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}{Environment.NewLine}" +
                $"{ex}{Environment.NewLine}" +
                new string('-', 80) + Environment.NewLine;

            lock (SyncRoot)
            {
                File.AppendAllText(FilePath, entry);
            }
        }
    }
}
