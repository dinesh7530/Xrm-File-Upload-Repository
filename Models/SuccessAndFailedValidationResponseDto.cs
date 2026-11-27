using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XrmFileMigration.Models
{
    public class SuccessAndFailedValidationResponseDto
    {
        public List<ClassicDocumentsData> SuccessFiles { get; set; } = new List<ClassicDocumentsData>();
        public List<ClassicDocumentsData> FailedFiles { get; set; } = new List<ClassicDocumentsData>();
    }
}
