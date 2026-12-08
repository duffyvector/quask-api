using System.Collections.Generic;
using vectorapp.Dto;

namespace vectorapp.Chat.Dtos;

public class GetChatSessionForViewDto
{
    public ChatSessionDto ChatSession { get; set; }

    public string DatasetName { get; set; }

    public string ContactDisplayName { get; set; }

    public List<ProvidedImageDto> Images { get; set; } = new();

}