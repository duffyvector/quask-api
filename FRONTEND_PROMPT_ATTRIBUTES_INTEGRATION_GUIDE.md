# Frontend Integration Guide: Passing Prompt Attributes to WebChat Agent

## Overview

Your frontend can now pass use-case-specific attributes to the WebChat agent through the `PromptAttributesDto` object. This enables intelligent routing, personalization, and context-aware responses without modifying the database schema.

## API Endpoint

### Razor Pages Backend Route

```csharp
// In your ChatController or WebChat handler
[HttpPost]
[Route("api/chat/send-message")]
public async Task<IActionResult> SendMessage(
    Guid datasetId,
    string message,
    Guid? chatSessionId,
    [FromBody] SendChatMessageWithAttributesInput input)
{
    try
    {
        var dataset = await _datasetRepository.GetAsync(datasetId);
        
        ChatSession chatSession = null;
        if (chatSessionId.HasValue)
        {
            chatSession = await _chatSessionRepository.GetAsync(chatSessionId.Value);
        }
        
        // Execute with attributes
        var response = await _webChatExecutorV2.ExecuteAsync(
            dataset,
            input.UserMessage,
            chatSession,
            input.PromptAttributes  // ? Frontend attributes
        );
        
        return Json(response);
    }
    catch (Exception ex)
    {
        Logger.Error($"WebChat error: {ex.Message}", ex);
        return Json(new { success = false, error = ex.Message });
    }
}
```

## Request Format

### Basic Structure

```typescript
interface SendChatMessageWithAttributesInput {
    chatSessionId?: string;
    datasetId: string;
    userMessage: string;
    promptAttributes?: PromptAttributesDto;
    conversationHistory?: ChatMessageContextDto[];
    requestMetadata?: Record<string, string>;
}

interface PromptAttributesDto {
    useCase?: string;
    stringAttributes?: Record<string, string>;
    numericAttributes?: Record<string, number>;
    dateTimeAttributes?: Record<string, string>; // ISO 8601
    booleanAttributes?: Record<string, boolean>;
    complexAttributes?: Record<string, string>; // JSON string
    arrayAttributes?: Record<string, string>;  // JSON array string
    tenantContext?: string;
    requestId?: string;
    createdAt?: string; // ISO 8601
}
```

## Frontend Implementation Examples

### Example 1: Sales Inquiry

```javascript
// User is asking about enterprise solutions
const promptAttributes = {
    useCase: "sales",
    stringAttributes: {
        industry: "manufacturing",
        productInterest: "enterprise-package",
        currentSolution: "legacy-system"
    },
    numericAttributes: {
        budget: 250000,
        teamSize: 150
    },
    booleanAttributes: {
        isNewCustomer: true,
        hasExistingLicense: false
    }
};

const response = await fetch('/api/chat/send-message', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
        datasetId: "550e8400-e29b-41d4-a716-446655440001",
        chatSessionId: "550e8400-e29b-41d4-a716-446655440000",
        userMessage: "What solutions do you have for large enterprises?",
        promptAttributes: promptAttributes
    })
});

const result = await response.json();
console.log(result.messageText); // Enterprise-specific response
```

### Example 2: Technical Support

```javascript
// User has a billing issue and is an existing customer
const promptAttributes = {
    useCase: "support",
    stringAttributes: {
        issueCategory: "billing",
        productVersion: "2.5.1",
        customerTier: "premium"
    },
    booleanAttributes: {
        existingCustomer: true,
        hasActiveContract: true,
        requiresEscalation: false
    },
    dateTimeAttributes: {
        accountCreatedDate: "2023-01-15T00:00:00Z"
    }
};

const response = await fetch('/api/chat/send-message', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
        datasetId: "550e8400-e29b-41d4-a716-446655440001",
        chatSessionId: currentSessionId,
        userMessage: "I was charged twice this month",
        promptAttributes: promptAttributes
    })
});
```

### Example 3: Appointment Scheduling

```javascript
// User wants to schedule an appointment
const promptAttributes = {
    useCase: "appointment",
    stringAttributes: {
        serviceType: "consultation",
        preferredLocation: "Boston",
        appointmentReason: "product-demo"
    },
    dateTimeAttributes: {
        preferredDate: "2025-06-15T14:00:00Z",
        earliestAvailable: "2025-06-10T09:00:00Z"
    },
    booleanAttributes: {
        isUrgent: false,
        preferVideo: true,
        needsTranslation: false
    }
};

const response = await fetch('/api/chat/send-message', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
        datasetId: "550e8400-e29b-41d4-a716-446655440001",
        chatSessionId: currentSessionId,
        userMessage: "I'd like to schedule a consultation",
        promptAttributes: promptAttributes
    })
});
```

### Example 4: HR Onboarding

```javascript
// New hire requesting onboarding information
const promptAttributes = {
    useCase: "onboarding",
    stringAttributes: {
        department: "Engineering",
        role: "Senior Developer",
        officeLocation: "San Francisco",
        reportingManager: "Jane Smith"
    },
    dateTimeAttributes: {
        startDate: "2025-03-01T00:00:00Z",
        orientationDate: "2025-03-01T09:00:00Z"
    },
    booleanAttributes: {
        isRemote: false,
        needsEquipment: true,
        hasSecurityClearance: false
    }
};

const response = await fetch('/api/chat/send-message', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
        datasetId: "550e8400-e29b-41d4-a716-446655440001",
        chatSessionId: currentSessionId,
        userMessage: "I'm starting next week, what do I need to know?",
        promptAttributes: promptAttributes
    })
});
```

## React Component Example

```typescript
import React, { useState } from 'react';

interface ChatMessage {
    role: 'user' | 'assistant';
    content: string;
    timestamp: Date;
}

interface WebChatProps {
    datasetId: string;
    chatSessionId?: string;
}

export const WebChatComponent: React.FC<WebChatProps> = ({
    datasetId,
    chatSessionId
}) => {
    const [messages, setMessages] = useState<ChatMessage[]>([]);
    const [loading, setLoading] = useState(false);
    const [userMessage, setUserMessage] = useState('');

    // Dynamic attributes based on conversation context
    const [attributes, setAttributes] = useState<PromptAttributesDto>({
        useCase: 'sales'
    });

    const sendMessage = async () => {
        if (!userMessage.trim()) return;

        try {
            setLoading(true);

            // Add user message to local state
            const newMessage: ChatMessage = {
                role: 'user',
                content: userMessage,
                timestamp: new Date()
            };

            setMessages(prev => [...prev, newMessage]);

            // Call backend with attributes
            const response = await fetch('/api/chat/send-message', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    datasetId,
                    chatSessionId,
                    userMessage,
                    promptAttributes: attributes,
                    requestMetadata: {
                        source: 'react-component',
                        version: '1.0'
                    }
                })
            });

            const result = await response.json();

            if (result.success) {
                // Add AI response
                const aiMessage: ChatMessage = {
                    role: 'assistant',
                    content: result.messageText,
                    timestamp: new Date()
                };

                setMessages(prev => [...prev, aiMessage]);

                // Update attributes based on conversation progress
                if (result.suggestedFollowUps) {
                    console.log('Suggested follow-ups:', result.suggestedFollowUps);
                }
            } else {
                console.error('Chat error:', result.error);
            }
        } catch (error) {
            console.error('Failed to send message:', error);
        } finally {
            setLoading(false);
            setUserMessage('');
        }
    };

    const updateUseCase = (useCase: string) => {
        setAttributes(prev => ({
            ...prev,
            useCase,
            stringAttributes: {}
        }));
    };

    const addStringAttribute = (key: string, value: string) => {
        setAttributes(prev => ({
            ...prev,
            stringAttributes: {
                ...(prev.stringAttributes || {}),
                [key]: value
            }
        }));
    };

    return (
        <div className="webchat-container">
            <div className="chat-settings">
                <label>Use Case:</label>
                <select onChange={(e) => updateUseCase(e.target.value)}>
                    <option value="sales">Sales Inquiry</option>
                    <option value="support">Technical Support</option>
                    <option value="appointment">Appointment</option>
                    <option value="onboarding">Onboarding</option>
                </select>
            </div>

            <div className="chat-messages">
                {messages.map((msg, idx) => (
                    <div key={idx} className={`message ${msg.role}`}>
                        <p>{msg.content}</p>
                        <small>{msg.timestamp.toLocaleTimeString()}</small>
                    </div>
                ))}
            </div>

            <div className="chat-input">
                <input
                    type="text"
                    value={userMessage}
                    onChange={(e) => setUserMessage(e.target.value)}
                    onKeyPress={(e) => e.key === 'Enter' && sendMessage()}
                    placeholder="Type your message..."
                    disabled={loading}
                />
                <button onClick={sendMessage} disabled={loading}>
                    {loading ? 'Sending...' : 'Send'}
                </button>
            </div>
        </div>
    );
};
```

## Vue.js Example

```vue
<template>
    <div class="webchat-container">
        <div class="settings">
            <select v-model="selectedUseCase">
                <option value="sales">Sales</option>
                <option value="support">Support</option>
                <option value="appointment">Appointment</option>
            </select>
        </div>

        <div class="messages">
            <div v-for="(msg, idx) in messages" :key="idx" :class="msg.role">
                <p>{{ msg.content }}</p>
            </div>
        </div>

        <div class="input-area">
            <input
                v-model="userMessage"
                @keyup.enter="sendMessage"
                placeholder="Ask a question..."
            />
            <button @click="sendMessage" :disabled="loading">
                {{ loading ? 'Sending...' : 'Send' }}
            </button>
        </div>
    </div>
</template>

<script>
export default {
    data() {
        return {
            messages: [],
            userMessage: '',
            loading: false,
            selectedUseCase: 'sales',
            promptAttributes: {
                useCase: 'sales',
                stringAttributes: {},
                numericAttributes: {},
                booleanAttributes: {}
            }
        };
    },
    methods: {
        async sendMessage() {
            if (!this.userMessage.trim()) return;

            this.loading = true;
            this.messages.push({
                role: 'user',
                content: this.userMessage
            });

            try {
                this.promptAttributes.useCase = this.selectedUseCase;

                const response = await fetch('/api/chat/send-message', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({
                        datasetId: this.$route.params.datasetId,
                        chatSessionId: this.$route.params.sessionId,
                        userMessage: this.userMessage,
                        promptAttributes: this.promptAttributes
                    })
                });

                const result = await response.json();
                if (result.success) {
                    this.messages.push({
                        role: 'assistant',
                        content: result.messageText
                    });
                }
            } catch (error) {
                console.error('Chat failed:', error);
            } finally {
                this.loading = false;
                this.userMessage = '';
            }
        }
    }
};
</script>
```

## Best Practices

### 1. **Detect Use Case Automatically**

```javascript
function detectUseCase(userMessage) {
    const message = userMessage.toLowerCase();
    
    if (message.includes('price') || message.includes('quote'))
        return 'sales';
    if (message.includes('error') || message.includes('broken'))
        return 'support';
    if (message.includes('appointment') || message.includes('schedule'))
        return 'appointment';
    
    return 'general';
}

const useCase = detectUseCase(userMessage);
promptAttributes.useCase = useCase;
```

### 2. **Build Attributes Progressively**

```javascript
// Start minimal
const attributes = { useCase: 'appointment' };

// Add attributes as you gather information
if (customerInfo.location) {
    attributes.stringAttributes = {
        ...attributes.stringAttributes,
        location: customerInfo.location
    };
}

if (customerInfo.budget) {
    attributes.numericAttributes = {
        ...attributes.numericAttributes,
        budget: customerInfo.budget
    };
}
```

### 3. **Include RequestId for Tracing**

```javascript
const promptAttributes = {
    useCase: 'support',
    requestId: `req-${Date.now()}-${Math.random()}`,
    // ... other attributes
};
```

### 4. **Don't Repeat ChatSession Data**

```javascript
// ? DON'T - this is already in ChatSession
const attributes = {
    stringAttributes: {
        customerName: "John", // Already in chatSession.Name
        email: "john@example.com" // Already in chatSession.Email
    }
};

// ? DO - use ChatSession for persistent data, attributes for request context
const attributes = {
    useCase: "sales",
    stringAttributes: {
        industry: "tech", // Not in ChatSession - specific to THIS request
        productInterest: "enterprise"
    }
};
```

## Error Handling

```javascript
try {
    const response = await fetch('/api/chat/send-message', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
    });

    if (!response.ok) {
        throw new Error(`HTTP ${response.status}`);
    }

    const result = await response.json();

    if (!result.success) {
        throw new Error(result.errorMessage || 'Chat failed');
    }

    return result.messageText;
} catch (error) {
    console.error('WebChat error:', error);
    return 'Sorry, I encountered an error. Please try again.';
}
```

## Testing Attributes Integration

```javascript
// Test different use cases and attributes
const testCases = [
    {
        useCase: 'sales',
        message: 'Tell me about enterprise solutions',
        attributes: {
            industry: 'manufacturing',
            budget: 100000
        }
    },
    {
        useCase: 'support',
        message: 'My invoice is wrong',
        attributes: {
            issueCategory: 'billing'
        }
    }
];

for (const test of testCases) {
    const response = await sendChatMessage(test.message, test.attributes);
    console.log(`[${test.useCase}] ${response}`);
}
```

## Summary

? Your API fully supports passing attributes from the frontend
? Use `PromptAttributesDto` to add context without database changes
? Keep `ChatSession` for persistent data
? Use attributes for ephemeral request-level context
? Support unlimited use cases with zero schema evolution

Start with simple attributes and gradually enhance based on your use cases!
