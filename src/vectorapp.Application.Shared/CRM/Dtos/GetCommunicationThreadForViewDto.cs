namespace vectorapp.crm.Dtos;

public class GetCommunicationThreadForViewDto
{
    public CommunicationThreadDto CommunicationThread { get; set; }

    public string MessageTemplateName { get; set; }

    public string ContactFirstName { get; set; }

    public string ContactInformationDisplayProperty { get; set; }

}