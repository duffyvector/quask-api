using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Diagnostic utility for testing Azure Foundry FLUX.2 Pro endpoint connectivity
/// Add this to ImageEditAgentExecutor or create as a separate service
/// </summary>
public class AzureFoundryDiagnostics
{
    /// <summary>
    /// Test Azure Foundry FLUX.2 Pro endpoint connectivity
    /// Call this method to debug 404 or other API errors
    /// </summary>
    public static async Task<DiagnosticResult> TestEndpointAsync(string endpoint, string apiKey)
    {
        var result = new DiagnosticResult
        {
            Endpoint = endpoint,
            Timestamp = DateTime.UtcNow
        };

        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            httpClient.Timeout = TimeSpan.FromSeconds(10);

            // Test 1: Simple ping with minimal request
            result.Test1_MinimalRequest = await TestMinimalRequest(httpClient, endpoint);

            // Test 2: Try without /v1/flux-2-pro suffix
            if (endpoint.EndsWith("/v1/flux-2-pro"))
            {
                var altEndpoint = endpoint.Substring(0, endpoint.Length - "/v1/flux-2-pro".Length);
                result.Test2_AltEndpoint1 = await TestMinimalRequest(httpClient, altEndpoint);
            }

            // Test 3: Try with /infer suffix
            var inferEndpoint = endpoint.TrimEnd('/') + "/infer";
            result.Test3_InferEndpoint = await TestMinimalRequest(httpClient, inferEndpoint);

            // Test 4: Try /completions
            var completionsEndpoint = endpoint.TrimEnd('/') + "/completions";
            result.Test4_CompletionsEndpoint = await TestMinimalRequest(httpClient, completionsEndpoint);

            // Test 5: Check if endpoint is reachable (HEAD request)
            result.Test5_HeadRequest = await TestHeadRequest(httpClient, endpoint);

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ErrorDetails = ex.ToString();
        }

        return result;
    }

    private static async Task<TestResult> TestMinimalRequest(HttpClient httpClient, string endpoint)
    {
        var testResult = new TestResult
        {
            Endpoint = endpoint,
            RequestType = "Minimal JSON POST",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var requestBody = new
            {
                prompt = "test"
            };

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestBody),
                System.Text.Encoding.UTF8,
                "application/json");

            var response = await httpClient.PostAsync(endpoint.TrimEnd('/'), jsonContent);

            testResult.StatusCode = (int)response.StatusCode;
            testResult.StatusCodeName = response.StatusCode.ToString();
            testResult.ResponseContent = await response.Content.ReadAsStringAsync();
            testResult.Success = response.IsSuccessStatusCode;

            // Try to parse response
            if (!string.IsNullOrEmpty(testResult.ResponseContent))
            {
                try
                {
                    var jsonDoc = JsonDocument.Parse(testResult.ResponseContent);
                    testResult.ResponseParsedSuccessfully = true;
                }
                catch
                {
                    testResult.ResponseParsedSuccessfully = false;
                }
            }
        }
        catch (Exception ex)
        {
            testResult.Success = false;
            testResult.ErrorMessage = ex.Message;
        }

        return testResult;
    }

    private static async Task<TestResult> TestHeadRequest(HttpClient httpClient, string endpoint)
    {
        var testResult = new TestResult
        {
            Endpoint = endpoint,
            RequestType = "HEAD Request",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Head, endpoint.TrimEnd('/'));
            var response = await httpClient.SendAsync(request);

            testResult.StatusCode = (int)response.StatusCode;
            testResult.StatusCodeName = response.StatusCode.ToString();
            testResult.Success = response.IsSuccessStatusCode || (int)response.StatusCode < 500;
        }
        catch (Exception ex)
        {
            testResult.Success = false;
            testResult.ErrorMessage = ex.Message;
        }

        return testResult;
    }
}

/// <summary>
/// Results from diagnostic test
/// </summary>
public class DiagnosticResult
{
    public string Endpoint { get; set; }
    public DateTime Timestamp { get; set; }
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }
    public string ErrorDetails { get; set; }

    public TestResult Test1_MinimalRequest { get; set; }
    public TestResult Test2_AltEndpoint1 { get; set; }
    public TestResult Test3_InferEndpoint { get; set; }
    public TestResult Test4_CompletionsEndpoint { get; set; }
    public TestResult Test5_HeadRequest { get; set; }

    public override string ToString()
    {
        return $@"
=== Azure Foundry FLUX.2 Pro Diagnostic Results ===
Endpoint: {Endpoint}
Timestamp: {Timestamp:yyyy-MM-dd HH:mm:ss}
Overall Success: {Success}

Test 1 - Minimal Request:
  Status: {Test1_MinimalRequest?.StatusCode} {Test1_MinimalRequest?.StatusCodeName}
  Success: {Test1_MinimalRequest?.Success}
  Response Length: {Test1_MinimalRequest?.ResponseContent?.Length ?? 0} bytes
  Error: {Test1_MinimalRequest?.ErrorMessage}

Test 2 - Alt Endpoint (without /v1/flux-2-pro):
  Status: {Test2_AltEndpoint1?.StatusCode} {Test2_AltEndpoint1?.StatusCodeName}
  Success: {Test2_AltEndpoint1?.Success}
  Endpoint: {Test2_AltEndpoint1?.Endpoint}
  Error: {Test2_AltEndpoint1?.ErrorMessage}

Test 3 - With /infer suffix:
  Status: {Test3_InferEndpoint?.StatusCode} {Test3_InferEndpoint?.StatusCodeName}
  Success: {Test3_InferEndpoint?.Success}
  Endpoint: {Test3_InferEndpoint?.Endpoint}
  Error: {Test3_InferEndpoint?.ErrorMessage}

Test 4 - With /completions suffix:
  Status: {Test4_CompletionsEndpoint?.StatusCode} {Test4_CompletionsEndpoint?.StatusCodeName}
  Success: {Test4_CompletionsEndpoint?.Success}
  Endpoint: {Test4_CompletionsEndpoint?.Endpoint}
  Error: {Test4_CompletionsEndpoint?.ErrorMessage}

Test 5 - HEAD Request:
  Status: {Test5_HeadRequest?.StatusCode} {Test5_HeadRequest?.StatusCodeName}
  Success: {Test5_HeadRequest?.Success}
  Error: {Test5_HeadRequest?.ErrorMessage}

Error Details: {ErrorDetails}
";
    }
}

/// <summary>
/// Individual test result
/// </summary>
public class TestResult
{
    public string Endpoint { get; set; }
    public string RequestType { get; set; }
    public DateTime Timestamp { get; set; }
    public bool Success { get; set; }
    public int? StatusCode { get; set; }
    public string StatusCodeName { get; set; }
    public string ResponseContent { get; set; }
    public bool ResponseParsedSuccessfully { get; set; }
    public string ErrorMessage { get; set; }
}
