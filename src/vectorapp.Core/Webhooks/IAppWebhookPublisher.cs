using System.Threading.Tasks;
using vectorapp.Authorization.Users;

namespace vectorapp.WebHooks;

public interface IAppWebhookPublisher
{
    Task PublishTestWebhook();
}

