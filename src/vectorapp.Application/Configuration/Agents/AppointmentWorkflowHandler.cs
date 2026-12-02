using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Dtos;
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Appointment workflow handler for declarative logic system.
/// Manages multi-step appointment collection: contact info ? postal code ? county ? date/time ? CRM submission.
/// </summary>
public interface IAppointmentWorkflowHandler : ITransientDependency
{
    /// <summary>
    /// Initiates appointment collection workflow.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> StartAppointmentCollectionAsync(string userInput, AppointmentWorkflowStateDto currentState);

    /// <summary>
    /// Prompts for contact information (phone and/or email).
    /// </summary>
    Task<AppointmentWorkflowResponseDto> PromptForContactInfoAsync(AppointmentWorkflowStateDto state);

    /// <summary>
    /// Prompts for postal code selection.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> PromptForPostalCodeAsync(AppointmentWorkflowStateDto state);

    /// <summary>
    /// Processes postal code selection and gets counties.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> ProcessPostalCodeSelectionAsync(string postalCode, AppointmentWorkflowStateDto state);

    /// <summary>
    /// Prompts for county selection (if multiple).
    /// </summary>
    Task<AppointmentWorkflowResponseDto> PromptForCountyAsync(List<CountyDto> counties, AppointmentWorkflowStateDto state);

    /// <summary>
    /// Processes county selection.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> ProcessCountySelectionAsync(int countyId, AppointmentWorkflowStateDto state);

    /// <summary>
    /// Prompts for date and time preferences.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> PromptForDateTimeAsync(AppointmentWorkflowStateDto state);

    /// <summary>
    /// Processes date/time selection and submits to CRM.
    /// </summary>
    Task<AppointmentWorkflowResponseDto> SubmitWebLeadToCrmAsync(
        string dateTimePreference,
        AppointmentWorkflowStateDto state,
        string crmEndpoint);
}

/// <summary>
/// State container for tracking appointment collection progress.
/// </summary>
public class AppointmentWorkflowStateDto
{
    /// <summary>
    /// Current step in workflow: "start", "contact_info", "postal_code", "county", "date_time", "completed", "error"
    /// </summary>
    public string CurrentStep { get; set; } = "start";

    /// <summary>
    /// Customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; }

    /// <summary>
    /// Customer's email address.
    /// </summary>
    public string EmailAddress { get; set; }

    /// <summary>
    /// Selected postal code.
    /// </summary>
    public string PostalCode { get; set; }

    /// <summary>
    /// Selected county ID.
    /// </summary>
    public int? CountyId { get; set; }

    /// <summary>
    /// Selected county name.
    /// </summary>
    public string CountyName { get; set; }

    /// <summary>
    /// Selected store ID.
    /// </summary>
    public Guid? StoreId { get; set; }

    /// <summary>
    /// Date/time preference (e.g., "Monday 2:00 PM", "Next Tuesday morning", etc.).
    /// </summary>
    public string DateTimePreference { get; set; }

    /// <summary>
    /// Available counties for current postal code.
    /// </summary>
    public List<CountyDto> AvailableCounties { get; set; } = new();

    /// <summary>
    /// Available stores for selected county.
    /// </summary>
    public List<StoreDto> AvailableStores { get; set; } = new();

    /// <summary>
    /// Error message if any step fails.
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Whether state is complete.
    /// </summary>
    public bool IsComplete => CurrentStep == "completed";
}

/// <summary>
/// Response from appointment workflow handler.
/// </summary>
public class AppointmentWorkflowResponseDto
{
    /// <summary>
    /// Whether operation succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Message to display to user.
    /// </summary>
    public string MessageText { get; set; }

    /// <summary>
    /// Updated workflow state.
    /// </summary>
    public AppointmentWorkflowStateDto UpdatedState { get; set; }

    /// <summary>
    /// Next step in workflow.
    /// </summary>
    public string NextStep { get; set; }

    /// <summary>
    /// Available options for user selection (postal codes, counties, etc.).
    /// </summary>
    public List<dynamic> AvailableOptions { get; set; } = new();

    /// <summary>
    /// For CRM submission, the confirmation ID.
    /// </summary>
    public string ConfirmationId { get; set; }
}

/// <summary>
/// Implementation of appointment workflow handler.
/// </summary>
public class AppointmentWorkflowHandler : vectorappAppServiceBase, IAppointmentWorkflowHandler
{
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly IRepository<Store, int> _storeRepository;
    private readonly IRepository<County, int> _countyRepository;

    public AppointmentWorkflowHandler(
        IAppointmentLocationService appointmentLocationService,
        IRepository<Store, int> storeRepository,
        IRepository<County, int> countyRepository)
    {
        _appointmentLocationService = appointmentLocationService;
        _storeRepository = storeRepository;
        _countyRepository = countyRepository;
    }

    public async Task<AppointmentWorkflowResponseDto> StartAppointmentCollectionAsync(string userInput, AppointmentWorkflowStateDto currentState)
    {
        var state = currentState ?? new AppointmentWorkflowStateDto();
        state.CurrentStep = "contact_info";

        return await PromptForContactInfoAsync(state);
    }

    public async Task<AppointmentWorkflowResponseDto> PromptForContactInfoAsync(AppointmentWorkflowStateDto state)
    {
        var response = new AppointmentWorkflowResponseDto
        {
            Success = true,
            NextStep = "collect_contact_info",
            UpdatedState = state,
            MessageText = BuildContactInfoPrompt()
        };

        return await Task.FromResult(response);
    }

    public async Task<AppointmentWorkflowResponseDto> PromptForPostalCodeAsync(AppointmentWorkflowStateDto state)
    {
        try
        {
            var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();

            if (postalCodes == null || postalCodes.Count == 0)
            {
                return new AppointmentWorkflowResponseDto
                {
                    Success = false,
                    MessageText = "I'm sorry, but we don't currently have any locations available.",
                    UpdatedState = state
                };
            }

            state.CurrentStep = "postal_code";

            return new AppointmentWorkflowResponseDto
            {
                Success = true,
                NextStep = "collect_postal_code",
                UpdatedState = state,
                MessageText = BuildPostalCodePrompt(postalCodes),
                AvailableOptions = new List<dynamic>(postalCodes)
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error prompting for postal code: {ex.Message}", ex);
            return new AppointmentWorkflowResponseDto
            {
                Success = false,
                MessageText = $"An error occurred: {ex.Message}",
                UpdatedState = state
            };
        }
    }

    public async Task<AppointmentWorkflowResponseDto> ProcessPostalCodeSelectionAsync(string postalCode, AppointmentWorkflowStateDto state)
    {
        try
        {
            state.PostalCode = postalCode;

            var counties = await _appointmentLocationService.GetCountiesForPostalCodeAsync(postalCode);

            if (counties == null || counties.Count == 0)
            {
                return new AppointmentWorkflowResponseDto
                {
                    Success = false,
                    MessageText = $"No counties found for postal code {postalCode}. Please try another.",
                    UpdatedState = state
                };
            }

            state.AvailableCounties = counties;

            // If only one county, skip to date/time
            if (counties.Count == 1)
            {
                state.CountyId = counties[0].Id;
                state.CountyName = counties[0].Name;
                state.CurrentStep = "date_time";

                return new AppointmentWorkflowResponseDto
                {
                    Success = true,
                    NextStep = "collect_date_time",
                    UpdatedState = state,
                    MessageText = BuildDateTimePrompt(counties[0].Name),
                    AvailableOptions = new List<dynamic> { counties[0] }
                };
            }

            // Multiple counties - ask for selection
            state.CurrentStep = "county";
            return await PromptForCountyAsync(counties, state);
        }
        catch (Exception ex)
        {
            Logger.Error($"Error processing postal code: {ex.Message}", ex);
            return new AppointmentWorkflowResponseDto
            {
                Success = false,
                MessageText = $"An error occurred: {ex.Message}",
                UpdatedState = state
            };
        }
    }

    public async Task<AppointmentWorkflowResponseDto> PromptForCountyAsync(List<CountyDto> counties, AppointmentWorkflowStateDto state)
    {
        state.CurrentStep = "county";

        return await Task.FromResult(new AppointmentWorkflowResponseDto
        {
            Success = true,
            NextStep = "collect_county",
            UpdatedState = state,
            MessageText = BuildCountySelectionPrompt(counties),
            AvailableOptions = new List<dynamic>(counties)
        });
    }

    public async Task<AppointmentWorkflowResponseDto> ProcessCountySelectionAsync(int countyId, AppointmentWorkflowStateDto state)
    {
        try
        {
            var county = await _countyRepository.GetAsync(countyId);

            state.CountyId = countyId;
            state.CountyName = county.Name;
            state.CurrentStep = "date_time";

            return new AppointmentWorkflowResponseDto
            {
                Success = true,
                NextStep = "collect_date_time",
                UpdatedState = state,
                MessageText = BuildDateTimePrompt(county.Name),
                AvailableOptions = new List<dynamic> { county }
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error processing county selection: {ex.Message}", ex);
            return new AppointmentWorkflowResponseDto
            {
                Success = false,
                MessageText = $"An error occurred: {ex.Message}",
                UpdatedState = state
            };
        }
    }

    public async Task<AppointmentWorkflowResponseDto> PromptForDateTimeAsync(AppointmentWorkflowStateDto state)
    {
        return await Task.FromResult(new AppointmentWorkflowResponseDto
        {
            Success = true,
            NextStep = "collect_date_time",
            UpdatedState = state,
            MessageText = BuildDateTimePrompt(state.CountyName)
        });
    }

    public async Task<AppointmentWorkflowResponseDto> SubmitWebLeadToCrmAsync(
        string dateTimePreference,
        AppointmentWorkflowStateDto state,
        string crmEndpoint)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(state.PhoneNumber) && string.IsNullOrWhiteSpace(state.EmailAddress))
            {
                return new AppointmentWorkflowResponseDto
                {
                    Success = false,
                    MessageText = "Please provide at least a phone number or email address.",
                    UpdatedState = state
                };
            }

            if (string.IsNullOrWhiteSpace(state.PostalCode))
            {
                return new AppointmentWorkflowResponseDto
                {
                    Success = false,
                    MessageText = "Postal code is required.",
                    UpdatedState = state
                };
            }

            if (!state.CountyId.HasValue)
            {
                return new AppointmentWorkflowResponseDto
                {
                    Success = false,
                    MessageText = "County selection is required.",
                    UpdatedState = state
                };
            }

            state.DateTimePreference = dateTimePreference;
            state.CurrentStep = "completed";

            // Build web lead payload
            var webLeadPayload = new
            {
                phoneNumber = state.PhoneNumber,
                email = state.EmailAddress,
                postalCode = state.PostalCode,
                countyId = state.CountyId,
                countyName = state.CountyName,
                dateTimePreference = dateTimePreference,
                storeId = state.StoreId,
                submittedAt = DateTime.UtcNow,
                source = "WebChat"
            };

            // Submit to CRM endpoint
            var confirmationId = await SubmitToCrmAsync(crmEndpoint, webLeadPayload);

            return new AppointmentWorkflowResponseDto
            {
                Success = true,
                NextStep = "completed",
                UpdatedState = state,
                ConfirmationId = confirmationId,
                MessageText = BuildConfirmationMessage(confirmationId, state)
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error submitting web lead to CRM: {ex.Message}", ex);
            return new AppointmentWorkflowResponseDto
            {
                Success = false,
                MessageText = $"An error occurred while submitting your appointment: {ex.Message}",
                UpdatedState = state
            };
        }
    }

    private string BuildContactInfoPrompt()
    {
        return @"?? **Contact Information**

To help us schedule your appointment, I'll need some contact information.

Please provide:
• **Phone number** (required)
• **Email address** (or just phone if you prefer)

Go ahead and share your phone number and/or email whenever you're ready!";
    }

    private string BuildPostalCodePrompt(List<PostalCodeDto> postalCodes)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("?? **Select Your Service Area**");
        sb.AppendLine();
        sb.AppendLine("Great! Now, which area do you want service in?");
        sb.AppendLine();
        sb.AppendLine("**Available Postal Codes:**");
        sb.AppendLine();

        foreach (var pc in postalCodes)
        {
            sb.AppendLine($"• **{pc.Code}** - {pc.Description}");
        }

        sb.AppendLine();
        sb.AppendLine("Just type the postal code you'd like!");

        return sb.ToString();
    }

    private string BuildCountySelectionPrompt(List<CountyDto> counties)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("??? **Select Your County**");
        sb.AppendLine();
        sb.AppendLine("We have multiple service areas in that postal code. Which county is yours?");
        sb.AppendLine();

        foreach (var county in counties)
        {
            sb.AppendLine($"• **{county.Name}**");
        }

        sb.AppendLine();
        sb.AppendLine("Type the county name or number from the list.");

        return sb.ToString();
    }

    private string BuildDateTimePrompt(string countyName)
    {
        return $@"?? **Schedule Your Appointment**

Perfect! I have you down for **{countyName}**.

Now, when would you like to schedule your appointment?

Please share your preferred:
• **Date** (e.g., ""Next Tuesday"", ""March 15"")
• **Time** (e.g., ""10:00 AM"", ""afternoon"", ""morning"")

Just let me know what works best for you!";
    }

    private string BuildConfirmationMessage(string confirmationId, AppointmentWorkflowStateDto state)
    {
        return $@"? **Appointment Request Confirmed!**

Thank you for scheduling an appointment with us!

**Confirmation Details:**
• **Confirmation #:** {confirmationId}
• **Contact:** {(string.IsNullOrEmpty(state.PhoneNumber) ? state.EmailAddress : state.PhoneNumber)}
• **Service Area:** {state.CountyName} ({state.PostalCode})
• **Preferred Time:** {state.DateTimePreference}

We'll contact you shortly to confirm your appointment details.";
    }

    private async Task<string> SubmitToCrmAsync(string endpoint, object payload)
    {
        try
        {
            using var httpClient = new System.Net.Http.HttpClient();
            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(endpoint, content);
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var responseObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(responseBody);

            return responseObj?.TryGetValue("confirmationId", out var id) == true
                ? id?.ToString() ?? Guid.NewGuid().ToString()
                : Guid.NewGuid().ToString();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to submit to CRM: {ex.Message}", ex);
            throw;
        }
    }
}
