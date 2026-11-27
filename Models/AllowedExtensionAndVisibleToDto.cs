using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XrmFileMigration.Models
{
    public class AllowedExtensionAndVisibleToDto
    {
        public string Extension { get; set; } = string.Empty;

        public string VisibleTos { get; set; } = string.Empty;

        public bool  Status { get; set; } = false;

        public string Message {  get; set; } = string.Empty;
    }
}
