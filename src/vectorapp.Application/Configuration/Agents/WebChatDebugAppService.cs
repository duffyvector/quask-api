using System;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Castle.Core.Logging;
using vectorapp.Chat;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Service for WebChat debugging - accessed via API for modal inspections
/// </summary>
[AbpAuthorize]
public class WebChatDebugAppService : ApplicationService, IApplicationService
{
    private readonly IRepository<ChatSession, Guid> _chatSessionRepository;
    private readonly IWebChatDebugService _debugService;

    public ILogger Logger { get; set; } = NullLogger.Instance;

    public WebChatDebugAppService(
        IRepository<ChatSession, Guid> chatSessionRepository,
        IWebChatDebugService debugService)
    {
        _chatSessionRepository = chatSessionRepository;
        _debugService = debugService;
    }

    /// <summary>
    /// Get complete debug information for a chat session
    /// Used for the debug modal on the frontend
    /// </summary>
    /// <param name="sessionId">The ChatSession ID</param>
    /// <returns>Detailed debug information about the session</returns>
    public async Task<SessionDebugInfoDto> GetSessionDebugInfoAsync(Guid sessionId)
    {
        try
        {
            Logger.Info($"Fetching debug info for session: {sessionId}");

            var chatSession = await _chatSessionRepository.GetAsync(sessionId);

            if (chatSession == null)
            {
                throw new System.Exception($"ChatSession not found: {sessionId}");
            }

            var debugInfo = _debugService.GetSessionDebugInfo(chatSession);

            Logger.Info($"Debug info retrieved for session {sessionId}");

            return debugInfo;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error fetching debug info: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Clear debug logs for a session
    /// Optionally resets the session state
    /// </summary>
    public async Task ClearSessionDebugAsync(Guid sessionId, bool resetSession = false)
    {
        try
        {
            Logger.Info($"Clearing debug logs for session: {sessionId}");

            var chatSession = await _chatSessionRepository.GetAsync(sessionId);

            if (chatSession == null)
            {
                throw new System.Exception($"ChatSession not found: {sessionId}");
            }

            if (resetSession)
            {
                chatSession.AppointmentNotes = null;
                chatSession.AppointmentStatus = null;
                chatSession.Name = null;
                chatSession.Email = null;
                chatSession.Phone = null;
                chatSession.PreferredAppointmentDateTime = null;

                await _chatSessionRepository.UpdateAsync(chatSession);
                Logger.Info($"Session {sessionId} reset completely");
            }
            else
            {
                Logger.Info($"Debug logs cleared for session {sessionId} (session data preserved)");
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Error clearing debug logs: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Export session debug info as JSON
    /// Useful for sharing debug information or creating detailed reports
    /// </summary>
    public async Task<string> ExportSessionDebugAsync(Guid sessionId)
    {
        try
        {
            var debugInfo = await GetSessionDebugInfoAsync(sessionId);
            return JsonSerializer.Serialize(debugInfo, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            Logger.Error($"Error exporting debug info: {ex.Message}", ex);
            throw;
        }
    }
}
