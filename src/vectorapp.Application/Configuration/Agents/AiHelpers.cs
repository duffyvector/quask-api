namespace vectorapp.Configuration.Agents;

/// <summary>
/// Shared helper classes for AI API responses
/// </summary>
public class AnthropicApiResponse
{
    public AnthropicMessageContent[] content { get; set; }
}

public class AnthropicMessageContent
{
    public string text { get; set; }
}

public class OpenAiApiResponse
{
    public OpenAiChoice[] choices { get; set; }
}

public class OpenAiChoice
{
    public OpenAiMessage message { get; set; }
}

public class OpenAiMessage
{
    public string content { get; set; }
}
