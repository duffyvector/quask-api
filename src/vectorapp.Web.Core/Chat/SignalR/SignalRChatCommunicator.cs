using System.Collections.Generic;
using System.Threading.Tasks;
using Abp;
using Abp.Dependency;
using Abp.ObjectMapping;
using Abp.RealTime;
using Castle.Core.Logging;
using Microsoft.AspNetCore.SignalR;
using vectorapp.Chat;
using vectorapp.Chat.Dto;

namespace vectorapp.Web.Chat.SignalR;

public class SignalRChatCommunicator : IChatCommunicator, ITransientDependency
{
    /// <summary>
    /// Reference to the logger.
    /// </summary>
    public ILogger Logger { get; set; }

    private readonly IObjectMapper _objectMapper;

    private readonly IHubContext<ChatHub> _chatHub;

    public SignalRChatCommunicator(
        IObjectMapper objectMapper,
        IHubContext<ChatHub> chatHub)
    {
        _objectMapper = objectMapper;
        _chatHub = chatHub;
        Logger = NullLogger.Instance;
    }

    public async Task SendMessageToClient(IReadOnlyList<IOnlineClient> clients, ChatMessage message)
    {
    }
    public async Task SendUserConnectionChangeToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user,
        bool isConnected)
    {
        foreach (var client in clients)
        {
            var signalRClient = GetSignalRClientOrNull(client);
            if (signalRClient == null)
            {
                continue;
            }

            await signalRClient.SendAsync("getUserConnectNotification", user, isConnected);
        }
    }

    public async Task SendAllUnreadMessagesOfUserReadToClients(IReadOnlyList<IOnlineClient> clients,
        UserIdentifier user)
    {
        foreach (var client in clients)
        {
            var signalRClient = GetSignalRClientOrNull(client);
            if (signalRClient == null)
            {
                continue;
            }

            await signalRClient.SendAsync("getallUnreadMessagesOfUserRead", user);
        }
    }

    public async Task SendReadStateChangeToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user)
    {
        foreach (var client in clients)
        {
            var signalRClient = GetSignalRClientOrNull(client);
            if (signalRClient == null)
            {
                continue;
            }

            await signalRClient.SendAsync("getReadStateChange", user);
        }
    }

    public async Task SendUserDeletedToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user)
    {
        foreach (var client in clients)
        {
            var signalRClient = GetSignalRClientOrNull(client);
            if (signalRClient == null)
            {
                continue;
            }

            await signalRClient.SendAsync("getUserDeleted", user);
        }
    }

    private IClientProxy GetSignalRClientOrNull(IOnlineClient client)
    {
        var signalRClient = _chatHub.Clients.Client(client.ConnectionId);
        if (signalRClient == null)
        {
            Logger.Debug("Can not get chat user " + client.UserId + " from SignalR hub!");
            return null;
        }

        return signalRClient;
    }
}

