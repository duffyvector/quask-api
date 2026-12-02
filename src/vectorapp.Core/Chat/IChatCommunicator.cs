using System.Collections.Generic;
using System.Threading.Tasks;
using Abp;
using Abp.RealTime;

namespace vectorapp.Chat;

public interface IChatCommunicator
{
    Task SendMessageToClient(IReadOnlyList<IOnlineClient> clients, ChatMessage message);

    Task SendUserConnectionChangeToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user, bool isConnected);

    Task SendAllUnreadMessagesOfUserReadToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user);

    Task SendReadStateChangeToClients(IReadOnlyList<IOnlineClient> onlineFriendClients, UserIdentifier user);

    Task SendUserDeletedToClients(IReadOnlyList<IOnlineClient> clients, UserIdentifier user);
}

