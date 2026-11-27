
namespace XrmFileMigration.Models
{
    public class ClassicDocumentsData
    {
        public int Id { get; set; }

        public string FileName { get; set; }

        public string FileExt { get; set; }

        public string FileNameWithoutExtension { get; set; }

        public string DocumentName { get; set; }

        public int SectorId { get; set; }

        public int DmsId { get; set; }

        public int WorkFlowId { get; set; }

        public DateTime UploadedOn { get; set; }

        public int UploadedBy { get; set; }

        public int IsUploaded { get; set; }

        public string remark { get; set; }

        public int CommonDmsID { get; set; }

        public int RowId { get; set; }



    }
}
