namespace XrmFileMigration.Models
{
    public class DocumentUploadConfiguration
    {
        public int Id { get; set; }

        public int WorkflowId { get; set; }

        public int DmsId { get; set; }

        public string DocumentPath { get; set; } = string.Empty;

        public bool Disabled { get; set; }

        public bool IsProcessed { get; set; }

        public int TotalFiles { get; set; }

        public int SuccessFiles { get; set; }

        public int FailedFiles { get; set; }
    }
}
