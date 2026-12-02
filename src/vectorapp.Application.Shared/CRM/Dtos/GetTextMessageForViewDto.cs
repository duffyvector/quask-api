namespace vectorapp.crm.Dtos;

public class GetTextMessageForViewDto
{
    public TextMessageDto TextMessage { get; set; }

    public string CommunicationThreadContactPhoneNumber { get; set; }

    public string UserName { get; set; }

    public string MessageTemplateName { get; set; }

}