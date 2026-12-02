using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Messaging.Dtos;

namespace vectorapp.Messaging;

public interface IMessagingComposerAppService : IApplicationService
{
    Task<TextMessagePreviewDto> PreviewTextMessage(PreviewTextMessageInput input);

    Task<QueueMessageResultDto> QueueTextMessage(QueueTextMessageInput input);

    Task<EmailMessagePreviewDto> PreviewEmailMessage(PreviewEmailMessageInput input);

    Task<QueueMessageResultDto> QueueEmailMessage(QueueEmailMessageInput input);
}
