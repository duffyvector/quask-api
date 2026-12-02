using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Dependency;
using vectorapp.Dto;

namespace vectorapp.DataImporting.Excel;

public interface IExcelInvalidEntityExporter<TEntityDto> : ITransientDependency
{
    Task<FileDto> ExportToFile(List<TEntityDto> entities);
}