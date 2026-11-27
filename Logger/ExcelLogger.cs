using ClosedXML.Excel;
namespace XrmFileMigration.Logger
{
    public static class ExcelLogger
    {
        private static readonly string FolderPath =
            Path.Combine(AppContext.BaseDirectory, "ExecutionLogs");

        private static readonly string FilePath;

        static ExcelLogger()
        {
            Directory.CreateDirectory(FolderPath);

            FilePath = Path.Combine(
                FolderPath,
                $"WorkflowExecution_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            if (!File.Exists(FilePath))
            {
                using var workbook = new XLWorkbook();
                var ws = workbook.Worksheets.Add("Execution");

                ws.Cell(1, 1).Value = "Execution Time";
                ws.Cell(1, 2).Value = "Workflow Id";
                ws.Cell(1, 3).Value = "DMS Id";
                ws.Cell(1, 4).Value = "Total Files";
                ws.Cell(1, 5).Value = "Uploaded Files";
                ws.Cell(1, 6).Value = "Failed Files";
                ws.Cell(1, 7).Value = "Time Taken";
                ws.Cell(1, 8).Value = "Total Seconds";

                workbook.SaveAs(FilePath);
            }
        }

        public static void Log(
            int workflowId,
            int dmsId,
            int totalFiles,
            int uploadedFiles,
            int failedFiles,
            TimeSpan elapsed)
        {
            using var workbook = new XLWorkbook(FilePath);
            var ws = workbook.Worksheet(1);

            int row = ws.LastRowUsed().RowNumber() + 1;

            ws.Cell(row, 1).Value = DateTime.Now;
            ws.Cell(row, 2).Value = workflowId;
            ws.Cell(row, 3).Value = dmsId;
            ws.Cell(row, 4).Value = totalFiles;
            ws.Cell(row, 5).Value = uploadedFiles;
            ws.Cell(row, 6).Value = failedFiles;
            ws.Cell(row, 7).Value = elapsed.ToString();
            ws.Cell(row, 8).Value = elapsed.TotalSeconds;

            workbook.Save();
        }
    }
}
