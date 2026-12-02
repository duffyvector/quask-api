# WebChat Declarative Logic - Complete Examples

## Introduction

This document provides production-ready examples for the WebChat Declarative Logic System.

---

## Example 1: Customer Service Agent

A typical customer service agent that handles product inquiries and appointment scheduling.

```json
{
  "version": "1.0",
  "name": "Customer Service Agent",
  "description": "Handles product inquiries, appointment scheduling, and general questions",
  
  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5,
    "temperature": 0.7,
    "maxTokens": 2048,
    "expandQueries": true,
    "includeSourceReferences": true
  },
  
  "paths": [
    {
      "id": "appointment-path",
      "name": "Appointment Scheduling",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": [
            "schedule", "appointment", "book", "reserve",
            "meeting", "consultation", "visit", "when can you"
          ]
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start",
            "message": "Great! I'd love to help you schedule an appointment."
          }
        }
      ]
    },
    
    {
      "id": "pricing-path",
      "name": "Pricing Inquiries",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["price", "cost", "how much", "pricing", "quote", "estimate"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "pricing cost estimate quote payment",
            "topK": 5,
            "similarityThreshold": 0.6,
            "promptTemplate": "Answer this pricing question: {userInput}"
          }
        }
      ]
    },
    
    {
      "id": "warranty-path",
      "name": "Warranty Questions",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["warranty", "guarantee", "protection", "coverage"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "warranty guarantee protection coverage limited lifetime",
            "topK": 5,
            "similarityThreshold": 0.65
          }
        }
      ]
    },
    
    {
      "id": "installation-path",
      "name": "Installation Inquiries",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["installation", "install", "setup", "how to install", "installation process"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "installation process professional installer setup service",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "product-path",
      "name": "Product Inquiries",
      "conditions": [
        {
          "type": "contains",
          "target": "userInputLower",
          "value": "product"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "{userInput}",
            "topK": 5,
            "similarityThreshold": 0.5
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "general-fallback",
    "name": "General Knowledge Search",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.4
        }
      }
    ]
  }
}
```

---

## Example 2: Real Estate Agent

A real estate agent that handles property inquiries, scheduling tours, and providing neighborhood information.

```json
{
  "version": "1.0",
  "name": "Real Estate Agent",
  "description": "Handles property inquiries, tour scheduling, and neighborhood information",
  
  "paths": [
    {
      "id": "tour-scheduling",
      "name": "Schedule Property Tour",
      "conditions": [
        {
          "type": "matches",
          "target": "userInput",
          "value": "^(can i|can we|schedule|book).*(tour|viewing|visit|see).*(property|home|house)"
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start",
            "message": "Perfect! Let's schedule a tour of the property."
          }
        }
      ]
    },
    
    {
      "id": "property-price",
      "name": "Property Pricing",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["price", "listing price", "how much", "cost", "what's the price"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "property price listing cost valuation market value",
            "topK": 3,
            "similarityThreshold": 0.7
          }
        }
      ]
    },
    
    {
      "id": "neighborhood-info",
      "name": "Neighborhood Information",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["neighborhood", "area", "schools", "amenities", "location"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "neighborhood schools amenities transportation shopping dining",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "mortgage-info",
      "name": "Financing Information",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["mortgage", "financing", "loan", "interest rate", "down payment"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "mortgage financing loan interest rate down payment FHA",
            "topK": 5
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "real-estate-fallback",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.45
        }
      }
    ]
  }
}
```

---

## Example 3: Technical Support Agent

A technical support agent with escalation paths and different support tiers.

```json
{
  "version": "1.0",
  "name": "Technical Support Agent",
  "description": "Handles technical issues with tiered support and escalation",
  
  "paths": [
    {
      "id": "critical-issue",
      "name": "Critical System Down",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["down", "crash", "broken", "not working", "error", "urgent", "critical"]
        },
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["system", "server", "application", "database", "network"],
          "operator": "or"
        }
      ],
      "actions": [
        {
          "type": "redirect",
          "config": {
            "target": "escalation",
            "parameters": {
              "priority": "high",
              "department": "critical-support"
            }
          }
        }
      ]
    },
    
    {
      "id": "login-issue",
      "name": "Login Problems",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["login", "sign in", "password", "can't login", "forgot password"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "login password reset authentication 2FA security",
            "topK": 5,
            "similarityThreshold": 0.7
          }
        }
      ]
    },
    
    {
      "id": "performance-issue",
      "name": "Performance Problems",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["slow", "lag", "performance", "speed", "response time", "takes forever"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "performance optimization troubleshooting slow response cache memory",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "feature-question",
      "name": "Feature Questions",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["how do i", "how to", "where is", "what's the", "feature", "button"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "documentation tutorial guide help feature",
            "topK": 5,
            "similarityThreshold": 0.5
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "support-fallback",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.4
        }
      }
    ]
  }
}
```

---

## Example 4: Multi-Query Aggregation

An agent that combines information from multiple knowledge base searches.

```json
{
  "version": "1.0",
  "name": "Comprehensive Product Agent",
  "description": "Provides comprehensive product information by aggregating multiple queries",
  
  "paths": [
    {
      "id": "comprehensive-info",
      "name": "Comprehensive Product Information",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["everything", "tell me all", "complete info", "full details", "everything about"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "features specifications capabilities",
            "topK": 3
          },
          "outputVar": "features"
        },
        {
          "type": "rag",
          "config": {
            "query": "pricing cost pricing options",
            "topK": 3
          },
          "outputVar": "pricing"
        },
        {
          "type": "rag",
          "config": {
            "query": "warranty guarantee protection coverage",
            "topK": 2
          },
          "outputVar": "warranty"
        },
        {
          "type": "rag",
          "config": {
            "query": "installation setup service professional",
            "topK": 2
          },
          "outputVar": "installation"
        },
        {
          "type": "aggregate",
          "config": {
            "sources": ["features", "pricing", "warranty", "installation"],
            "method": "priority",
            "priority": ["features", "pricing", "warranty", "installation"]
          },
          "outputVar": "comprehensiveInfo"
        }
      ]
    },
    
    {
      "id": "standard-query",
      "name": "Standard Query",
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "{userInput}",
            "topK": 5
          }
        }
      ]
    }
  ]
}
```

---

## Example 5: Smart Routing with Nested If/Else

An agent with intelligent routing based on query type and urgency.

```json
{
  "version": "1.0",
  "name": "Smart Routing Agent",
  "description": "Intelligently routes based on query type and urgency level",
  
  "paths": [
    {
      "id": "appointment-detection",
      "name": "Appointment Requests",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["appointment", "schedule", "book", "reserve"]
        }
      ],
      "actions": [
        {
          "type": "appointment",
          "config": {
            "step": "start"
          }
        }
      ],
      "nestedPaths": [
        {
          "id": "urgent-appointment",
          "name": "Urgent Appointment",
          "conditions": [
            {
              "type": "in",
              "target": "userInputLower",
              "value": ["urgent", "asap", "today", "emergency", "right now", "immediately"]
            }
          ],
          "actions": [
            {
              "type": "appointment",
              "config": {
                "step": "start",
                "message": "I see this is urgent! Let me find the fastest available slots for you."
              }
            }
          ]
        },
        {
          "id": "standard-appointment",
          "name": "Standard Appointment",
          "actions": [
            {
              "type": "appointment",
              "config": {
                "step": "start",
                "message": "I'd be happy to help you schedule an appointment."
              }
            }
          ]
        }
      ]
    },
    
    {
      "id": "urgent-issue",
      "name": "Urgent Issues",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["urgent", "emergency", "critical", "asap", "problem", "broken"]
        }
      ],
      "actions": [
        {
          "type": "redirect",
          "config": {
            "target": "escalation",
            "parameters": {
              "priority": "high"
            }
          }
        }
      ],
      "nestedPaths": [
        {
          "id": "critical-issue",
          "name": "Critical System Issue",
          "conditions": [
            {
              "type": "in",
              "target": "userInputLower",
              "value": ["system down", "not working", "crash"]
            }
          ],
          "actions": [
            {
              "type": "redirect",
              "config": {
                "target": "escalation",
                "parameters": {
                  "priority": "critical",
                  "department": "systems"
                }
              }
            }
          ]
        },
        {
          "id": "general-urgent",
          "name": "General Urgent Issue",
          "actions": [
            {
              "type": "redirect",
              "config": {
                "target": "escalation",
                "parameters": {
                  "priority": "high"
                }
              }
            }
          ]
        }
      ]
    },
    
    {
      "id": "general-query",
      "name": "General Query",
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "{userInput}",
            "topK": 5
          }
        }
      ]
    }
  ]
}
```

---

## Example 6: E-Commerce Agent

An agent for an e-commerce platform with order tracking and product recommendations.

```json
{
  "version": "1.0",
  "name": "E-Commerce Support Agent",
  "description": "Handles product inquiries, orders, and recommendations",
  
  "paths": [
    {
      "id": "order-tracking",
      "name": "Order Tracking",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["order", "tracking", "where is", "when will", "delivery", "shipped", "status"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "order tracking delivery shipping status shipping address",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "returns",
      "name": "Returns and Refunds",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["return", "refund", "exchange", "broken", "defective", "wrong item"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "returns policy refund return shipping exchange damaged item",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "payment",
      "name": "Payment Issues",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["payment", "credit card", "declined", "charge", "billing", "invoice"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "payment methods credit card payment security billing invoice",
            "topK": 5
          }
        }
      ]
    },
    
    {
      "id": "product-recommendation",
      "name": "Product Search and Recommendations",
      "conditions": [
        {
          "type": "in",
          "target": "userInputLower",
          "value": ["looking for", "recommend", "suggest", "similar to", "alternative"]
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "product recommendation alternative similar features comparable",
            "topK": 5,
            "similarityThreshold": 0.5
          }
        }
      ]
    }
  ],
  
  "fallback": {
    "id": "ecommerce-fallback",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "{userInput}",
          "topK": 5,
          "similarityThreshold": 0.4
        }
      }
    ]
  }
}
```

---

## How to Use These Examples

### Step 1: Create Logic Configuration

```csharp
var logic = JsonSerializer.Deserialize<WebChatAgentLogicDto>(jsonString);
```

### Step 2: Update Dataset

```csharp
var dataset = await _datasetRepository.GetAsync(datasetId);
dataset.AgentLogic = JsonSerializer.Serialize(logic);
await _datasetRepository.UpdateAsync(dataset);
```

### Step 3: Use ExecutorV2

```csharp
var executor = new WebChatAgentExecutorV2(...);
var response = await executor.ExecuteAsync(dataset, userInput);
```

---

## Best Practices

1. **Order paths by specificity**: More specific conditions first
2. **Use consistent naming**: Keep IDs and names descriptive
3. **Test conditions**: Validate with sample user inputs
4. **Provide fallbacks**: Always have a fallback path
5. **Monitor performance**: Log condition evaluation
6. **Document complex logic**: Add descriptions to paths
7. **Version your configurations**: Use semantic versioning

---

## Summary

These examples demonstrate:
? Simple keyword-based routing  
? Multi-condition logic  
? Nested if/else paths  
? Multi-query aggregation  
? Smart escalation  
? Industry-specific use cases  

All without changing any C# code!

