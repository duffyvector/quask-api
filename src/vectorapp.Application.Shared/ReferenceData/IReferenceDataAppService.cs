using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.ReferenceData.Dtos;

namespace vectorapp.ReferenceData;

public interface IReferenceDataAppService : IApplicationService
{
    Task<ReferenceBootstrapDto> GetBootstrapData();

    Task<ReferenceTemplateMetadataDto> GetTemplateMetadata();

    Task<ReferenceDataVersionDto> GetVersion();
}
