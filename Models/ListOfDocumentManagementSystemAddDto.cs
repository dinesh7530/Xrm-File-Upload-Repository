using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XrmFileMigration.Models
{
    public class DocumentManagementSystemAddDto
    {
        public int Id  { get; init; }

        public int StatusId { get; init; }

        public int DocumentConfigurationId { get; init; }

        public string FileName { get; init; }

        public string FileExtension { get; init; }

        public string FileNameWithExtension { get; init; }

        public string EncryptedFileName { get; init; }

        public long FileSize { get; init; }

        public int WorkFlowId { get; init; }

        public int RecordId { get; init; }

        public int SectorId { get; init; }

        public int UploadedBy { get; init; }

        public DateTime UploadedOn { get; init; }

        public string DocumentName { get; init; } = string.Empty;

        public int RowId { get; init; }




    }
}
