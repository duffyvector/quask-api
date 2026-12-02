namespace vectorapp.Configuration.Dtos;

public class GetPanelPromptForViewDto
{
    public PanelPromptDto PanelPrompt { get; set; }

    public string PromptUserPrompt { get; set; }

    public string PromptCommand { get; set; }

    public string PanelHeader { get; set; }

}