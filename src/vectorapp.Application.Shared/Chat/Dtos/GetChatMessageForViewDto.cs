namespace vectorapp.Chat.Dtos;

public class GetChatMessageForViewDto
{
    public ChatMessageDto ChatMessage { get; set; }

    public string ChatSessionName { get; set; }

    public string DatasetName { get; set; }

}