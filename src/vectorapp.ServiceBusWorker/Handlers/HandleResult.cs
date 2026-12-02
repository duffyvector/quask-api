namespace vectorapp.ServiceBusWorker.Handlers;

public class HandleResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? ProviderMessageSid { get; private set; }
    public string? ProviderFromNumber { get; private set; }
    public string? ProviderToNumber { get; private set; }

    private HandleResult(
        bool success,
        string? error,
        string? providerMessageSid,
        string? providerFromNumber,
        string? providerToNumber)
    {
        Success = success;
        Error = error;
        ProviderMessageSid = providerMessageSid;
        ProviderFromNumber = providerFromNumber;
        ProviderToNumber = providerToNumber;
    }

    public static HandleResult Ok(
        string? providerMessageSid = null,
        string? providerFromNumber = null,
        string? providerToNumber = null) =>
        new(true, null, providerMessageSid, providerFromNumber, providerToNumber);

    public static HandleResult Fail(string error) => new(false, error, null, null, null);
    public static HandleResult Fail(Exception ex) => new(false, ex.Message, null, null, null);
}
