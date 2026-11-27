using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XrmFileMigration.Models
{
    public class DocumentManagementSystem
    {
        public int DocumentConfigurationId { get; set; }

        ///<summary>
        ///It holds the string value for  DocumentFile
        ///</summary>
        public string DocumentFile { get; set; }

        /// <summary>
        /// It hols the string value for DocumentName
        /// </summary>
        public string DocumentName { get; set; }

        ///<summary>
        ///It holds the integer value for DocumentType
        ///</summary>
        public string DocumentType { get; set; }

        ///<summary>
        /// It Holds a string value for DocumentSize
        ///</summary>
        public double? DocumentSize { get; set; }

        ///<summary>
        ///It holds the boolean value for Disabled(Recod Active or not)
        ///</summary>
        public bool Disabled { get; set; }

        ///<summary>
        ///It Holds an integer value for UploadedBy
        ///</summary>
        public int UploadedBy { get; set; }

        ///<summary>
        ///It holds the DateTime for UploadedOn record
        ///</summary>
        public DateTime UploadedOn { get; set; }

        /// <summary>
        /// It holds the boolean value for added Document for Draft or main submission.
        /// </summary>
        public bool IsDraft { get; set; }

        ///It holds the integer value for DocumentManagementSystemId
        ///</summary>
        public int DocumentManagementSystemId { get; set; }

        ///<summary>
        ///It holds an integer value for XrmEntityId as WorkflowId
        ///</summary>
        public int WorkflowId { get; set; }

        ///<summary>
        ///It holds the integer value for RecordId
        ///</summary>
        public int RecordId { get; set; }

        ///<summary>
        ///It holds the string value for VisibleTo
        ///</summary>
        public string VisibleTo { get; set; }

        public string ClassicDocumentName { get; set; } = string.Empty;

        public int RowId { get; set; }

    }
}
