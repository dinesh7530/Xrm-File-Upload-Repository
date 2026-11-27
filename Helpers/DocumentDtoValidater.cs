using FluentValidation;
using XrmFileMigration.Models;

namespace XrmFileMigration.Helpers
{
    public class DocumentDtoValidater : AbstractValidator<ClassicDocumentsData>
    {
        public DocumentDtoValidater() {
            RuleFor(x => x.DmsId).NotNull().NotEmpty().WithMessage("SelectDocumentConfig");
            RuleFor(x => x.FileName).NotNull().NotEmpty().WithMessage("PleaseSelectFileName");
            RuleFor(x => x.FileExt).NotNull().NotEmpty().WithMessage("PleaseSelectFileExtension");
        }
    }
}
