using System;
using System.Collections.Generic;

namespace vectorapp.Configuration.Dtos;

/// <summary>
/// Encapsulates arbitrary, extensible prompt attributes passed by the frontend.
/// This allows multiple use cases to provide context-specific metadata to the RAG agent
/// without modifying ChatSession for each new use case.
/// </summary>
public class PromptAttributesDto
{
    /// <summary>
    /// Dictionary of string key-value pairs for simple attributes.
    /// Example: { "location": "New York", "department": "Sales" }
    /// </summary>
    public Dictionary<string, string> StringAttributes { get; set; } = new();

    /// <summary>
    /// Dictionary of numeric attributes (integer or decimal).
    /// Example: { "temperature": 72.5, "budget": 50000 }
    /// </summary>
    public Dictionary<string, decimal> NumericAttributes { get; set; } = new();

    /// <summary>
    /// Dictionary of date/time attributes.
    /// Example: { "preferredDate": "2025-06-15", "eventTime": "2025-06-15T14:00:00Z" }
    /// </summary>
    public Dictionary<string, DateTime> DateTimeAttributes { get; set; } = new();

    /// <summary>
    /// Dictionary of boolean flags.
    /// Example: { "isUrgent": true, "preferEmail": false }
    /// </summary>
    public Dictionary<string, bool> BooleanAttributes { get; set; } = new();

    /// <summary>
    /// Nested objects for complex structures (stored as JSON string).
    /// Example: { "location": { "latitude": 40.7128, "longitude": -74.0060, "address": "..." } }
    /// </summary>
    public Dictionary<string, string> ComplexAttributes { get; set; } = new();

    /// <summary>
    /// Array/List attributes for multi-value data (stored as JSON string).
    /// Example: { "tags": ["urgent", "vip"], "products": ["Product A", "Product B"] }
    /// </summary>
    public Dictionary<string, string> ArrayAttributes { get; set; } = new();

    /// <summary>
    /// Use-case category to help route different types of queries (e.g., "appointment", "support", "sales").
    /// This can help the agent logic determine which handlers to apply.
    /// </summary>
    public string UseCase { get; set; }

    /// <summary>
    /// Optional tenant-specific context key for multi-tenant scenarios.
    /// </summary>
    public string TenantContext { get; set; }

    /// <summary>
    /// Timestamp when attributes were created (useful for time-sensitive logic).
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optional request ID for tracing attribute lifecycle across the system.
    /// </summary>
    public string RequestId { get; set; }
}

/// <summary>
/// Input DTO for sending a chat message with prompt attributes.
/// Allows frontend to pass context-specific data alongside the user message.
/// </summary>
public class SendChatMessageWithAttributesInput
{
    /// <summary>
    /// The chat session ID this message belongs to.
    /// </summary>
    public Guid ChatSessionId { get; set; }

    /// <summary>
    /// The dataset/agent configuration to use for this request.
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// The user's message/prompt.
    /// </summary>
    public string UserMessage { get; set; }

    /// <summary>
    /// Context-specific attributes to be made available to the agent logic.
    /// </summary>
    public PromptAttributesDto PromptAttributes { get; set; } = new();

    /// <summary>
    /// Optional conversation history to provide context.
    /// If not provided, the system will load the last N messages from the database.
    /// </summary>
    public List<ChatMessageContextDto> ConversationHistory { get; set; } = new();

    /// <summary>
    /// Optional metadata for analytics/tracking purposes.
    /// </summary>
    public Dictionary<string, string> RequestMetadata { get; set; } = new();
}

/// <summary>
/// Simplified chat message for conversation history in prompts.
/// </summary>
public class ChatMessageContextDto
{
    public string Role { get; set; } // "user" or "assistant"
    public string Content { get; set; }
    public DateTime Timestamp { get; set; }
}
