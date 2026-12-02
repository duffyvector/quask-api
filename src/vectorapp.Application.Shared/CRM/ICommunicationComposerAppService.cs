using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.crm.Dtos;

namespace vectorapp.crm;

public interface ICommunicationComposerAppService : IApplicationService
{
    Task<CommunicationComposerContextDto> GetContext(GetCommunicationComposerContextInput input);

    Task<CommunicationComposerDraftDto> CreateDraft(CreateCommunicationComposerDraftInput input);
}
