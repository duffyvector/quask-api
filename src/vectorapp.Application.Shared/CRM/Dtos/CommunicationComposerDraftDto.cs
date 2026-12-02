namespace vectorapp.crm.Dtos;

public class CommunicationComposerDraftDto
{
    public string TemplateMessage { get; set; }

    public string HydratedMessage { get; set; }

    public CreateOrEditTextMessageOutboxDto TextMessageOutbox { get; set; }
}
