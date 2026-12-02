using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

namespace vectorapp.Configuration.Exporting;

public interface IPromptsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetPromptForViewDto> prompts, List<string> selectedColumns);
}