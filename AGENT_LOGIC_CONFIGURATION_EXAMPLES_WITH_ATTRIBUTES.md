# Agent Logic Configuration Examples with Prompt Attributes

## Overview

This document shows complete, production-ready JSON configurations that route based on `PromptAttributesDto` attributes sent from the frontend.

## Example 1: Multi-Use-Case Sales Agent

```json
{
  "version": "1.0",
  "name": "Intelligent Sales Router",
  "description": "Routes sales inquiries based on company size, budget, and industry",
  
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
      "id": "enterprise-sales",
      "name": "Enterprise Sales Path",
      "description": "For large organizations with significant budgets",
      "conditions": [
        {
          "type": "greaterThan",
          "target": "attr_num_budget",
          "value": 100000
        },
        {
          "type": "greaterThan",
          "target": "attr_num_teamSize",
          "value": 50,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "enterprise solutions scalability security compliance {attr_str_industry}",
            "topK": 5,
            "similarityThreshold": 0.6,
            "promptTemplate": "Provide enterprise-grade solutions for {attr_str_industry} with {attr_num_teamSize} team members and ${attr_num_budget} budget"
          },
          "outputVar": "enterpriseResponse"
        }
      ]
    },

    {
      "id": "mid-market-sales",
      "name": "Mid-Market Sales Path",
      "conditions": [
        {
          "type": "greaterThan",
          "target": "attr_num_budget",
          "value": 25000
        },
        {
          "type": "lessThan",
          "target": "attr_num_budget",
          "value": 100000,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "mid-market solutions ROI flexibility {attr_str_industry}",
            "topK": 4,
            "promptTemplate": "Find balanced solutions for growing {attr_str_industry} companies"
          }
        }
      ]
    },

    {
      "id": "startup-sales",
      "name": "Startup/SMB Path",
      "conditions": [
        {
          "type": "lessThan",
          "target": "attr_num_budget",
          "value": 25000
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "affordable startup solutions cost-effective quick deployment",
            "topK": 3,
            "promptTemplate": "Recommend budget-friendly solutions for growing companies"
          }
        }
      ]
    },

    {
      "id": "industry-specific",
      "name": "Industry-Specific Information",
      "conditions": [
        {
          "type": "hasProperty",
          "target": "attr_str_industry",
          "value": "true"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "industry best practices {attr_str_industry} compliance regulations standards",
            "topK": 3,
            "promptTemplate": "Include {attr_str_industry}-specific considerations and best practices"
          }
        }
      ]
    }
  ],

  "fallback": {
    "id": "general-sales",
    "name": "General Sales Information",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "product overview features benefits pricing plans",
          "topK": 5
        }
      }
    ]
  }
}
```

## Example 2: Support Ticket Escalation Agent

```json
{
  "version": "1.0",
  "name": "Intelligent Support Router",
  "description": "Routes support requests based on severity, customer tier, and issue type",

  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.6,
    "temperature": 0.5,
    "maxTokens": 1024,
    "expandQueries": true
  },

  "paths": [
    {
      "id": "critical-escalate",
      "name": "Critical Issues - Immediate Escalation",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_str_severity",
          "value": "critical"
        },
        {
          "type": "equals",
          "target": "attr_bool_requiresEscalation",
          "value": true,
          "operator": "or"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "critical issue resolution {attr_str_issueCategory} emergency procedures",
            "topK": 3,
            "promptTemplate": "Provide immediate troubleshooting for CRITICAL {attr_str_issueCategory} issue. Escalation needed."
          },
          "stopOnError": false
        }
      ]
    },

    {
      "id": "premium-support",
      "name": "Premium Customer Support",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_str_customerTier",
          "value": "premium"
        },
        {
          "type": "equals",
          "target": "returningcustomer",
          "value": true,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "priority support {attr_str_issueCategory} VIP resolution SLA",
            "topK": 4,
            "promptTemplate": "Premium support response for valued returning customer with {attr_str_issueCategory} issue"
          }
        }
      ]
    },

    {
      "id": "billing-specialized",
      "name": "Billing Issue Specialist",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_str_issueCategory",
          "value": "billing"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "billing invoice refund payment troubleshooting credit {attr_str_issueCategory}",
            "topK": 5,
            "promptTemplate": "Help resolve billing issue: {attr_str_issueCategory}. Account status: {attr_bool_hasActiveContract}"
          }
        }
      ]
    },

    {
      "id": "technical-help",
      "name": "Technical Support",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_str_issueCategory",
          "value": "technical"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "technical troubleshooting error {attr_str_productVersion} debug configuration",
            "topK": 5,
            "promptTemplate": "Troubleshoot technical issue with version {attr_str_productVersion}. Provide step-by-step solution."
          }
        }
      ]
    }
  ],

  "fallback": {
    "id": "general-support",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "support help FAQ troubleshooting contact",
          "topK": 5
        }
      }
    ]
  }
}
```

## Example 3: Appointment Scheduling with Complex Logic

```json
{
  "version": "1.0",
  "name": "Appointment Scheduling System",
  "description": "Intelligently handles appointment scheduling based on preferences and availability",

  "settings": {
    "maxContextChunks": 3,
    "similarityThreshold": 0.7,
    "temperature": 0.5,
    "maxTokens": 512,
    "expandQueries": true
  },

  "paths": [
    {
      "id": "urgent-appointment",
      "name": "Urgent Appointment Scheduling",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_bool_isUrgent",
          "value": true
        }
      ],
      "nestedPaths": [
        {
          "id": "urgent-video",
          "name": "Urgent Video Consultation",
          "conditions": [
            {
              "type": "equals",
              "target": "attr_bool_preferVideo",
              "value": true
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "urgent video consultation scheduling same-day availability",
                "topK": 2,
                "promptTemplate": "Schedule urgent {attr_str_serviceType} video consultation ASAP for {customerName}"
              }
            }
          ]
        },
        {
          "id": "urgent-inperson",
          "name": "Urgent In-Person Appointment",
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "urgent appointment {attr_str_preferredLocation} emergency consultation availability",
                "topK": 2,
                "promptTemplate": "Schedule urgent {attr_str_serviceType} appointment near {attr_str_preferredLocation} today"
              }
            }
          ]
        }
      ]
    },

    {
      "id": "recurring-customer",
      "name": "Returning Customer Appointment",
      "conditions": [
        {
          "type": "equals",
          "target": "returningcustomer",
          "value": true
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "returning customer scheduling preferred time slots recurring {attr_str_serviceType}",
            "topK": 3,
            "promptTemplate": "Welcome back {customerName}! Schedule your {attr_str_serviceType} appointment with preferred {attr_str_preferredLocation} location"
          }
        }
      ]
    },

    {
      "id": "new-customer-video",
      "name": "New Customer - Video Option",
      "conditions": [
        {
          "type": "equals",
          "target": "returningcustomer",
          "value": false
        },
        {
          "type": "equals",
          "target": "attr_bool_preferVideo",
          "value": true,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "new customer video consultation remote appointment booking",
            "topK": 3,
            "promptTemplate": "Onboard new customer for video {attr_str_serviceType} consultation"
          }
        }
      ]
    },

    {
      "id": "location-specific",
      "name": "Location-Specific Scheduling",
      "conditions": [
        {
          "type": "hasProperty",
          "target": "attr_str_preferredLocation",
          "value": "true"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "scheduling {attr_str_preferredLocation} availability hours address directions",
            "topK": 3,
            "promptTemplate": "Show available times for {attr_str_preferredLocation} location for {attr_str_serviceType}"
          }
        }
      ]
    }
  ],

  "fallback": {
    "id": "general-scheduling",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "appointment scheduling availability booking options",
          "topK": 3,
          "promptTemplate": "Help customer schedule an appointment"
        }
      }
    ]
  }
}
```

## Example 4: HR Onboarding Assistant

```json
{
  "version": "1.0",
  "name": "HR Onboarding Assistant",
  "description": "Routes onboarding information based on role, department, and employment type",

  "settings": {
    "maxContextChunks": 5,
    "similarityThreshold": 0.5,
    "temperature": 0.6,
    "maxTokens": 2048,
    "expandQueries": true
  },

  "paths": [
    {
      "id": "remote-employee",
      "name": "Remote Employee Onboarding",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_bool_isRemote",
          "value": true
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "remote employee onboarding WFH setup equipment mailing address virtual orientation",
            "topK": 4,
            "promptTemplate": "Onboard remote employee {customerName} in {attr_str_department} role"
          }
        }
      ]
    },

    {
      "id": "equipment-needed",
      "name": "Equipment & Setup",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_bool_needsEquipment",
          "value": true
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "equipment procurement laptop monitor {attr_str_role} department supplies",
            "topK": 3,
            "promptTemplate": "Provide equipment order details for {attr_str_role} in {attr_str_department}"
          }
        }
      ]
    },

    {
      "id": "security-clearance",
      "name": "Security & Compliance",
      "conditions": [
        {
          "type": "equals",
          "target": "attr_bool_hasSecurityClearance",
          "value": false
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "security clearance background check compliance training NDA documentation",
            "topK": 3,
            "promptTemplate": "Guide {customerName} through security onboarding process for {attr_str_department}"
          }
        }
      ]
    },

    {
      "id": "department-specific",
      "name": "Department-Specific Onboarding",
      "conditions": [
        {
          "type": "hasProperty",
          "target": "attr_str_department",
          "value": "true"
        }
      ],
      "nestedPaths": [
        {
          "id": "engineering-onboarding",
          "name": "Engineering Team Onboarding",
          "conditions": [
            {
              "type": "equals",
              "target": "attr_str_department",
              "value": "Engineering"
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "engineering onboarding codebase repositories development environment setup git",
                "topK": 4,
                "promptTemplate": "Onboard {customerName} as {attr_str_role} in Engineering. Level: {attr_str_seniority}"
              }
            }
          ]
        },
        {
          "id": "sales-onboarding",
          "name": "Sales Team Onboarding",
          "conditions": [
            {
              "type": "equals",
              "target": "attr_str_department",
              "value": "Sales"
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "sales onboarding CRM training targets quota process pipeline management",
                "topK": 4,
                "promptTemplate": "Onboard {customerName} as {attr_str_role} in Sales"
              }
            }
          ]
        },
        {
          "id": "hr-onboarding",
          "name": "HR Team Onboarding",
          "conditions": [
            {
              "type": "equals",
              "target": "attr_str_department",
              "value": "HR"
            }
          ],
          "actions": [
            {
              "type": "rag",
              "config": {
                "query": "HR onboarding employee systems HRIS payroll benefits policies procedures",
                "topK": 4,
                "promptTemplate": "Onboard {customerName} as {attr_str_role} in Human Resources"
              }
            }
          ]
        }
      ]
    }
  ],

  "fallback": {
    "id": "general-onboarding",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "employee onboarding first day orientation benefits company culture",
          "topK": 5,
          "promptTemplate": "Welcome new employee {customerName}!"
        }
      }
    ]
  }
}
```

## Example 5: Customer Health Check Agent

```json
{
  "version": "1.0",
  "name": "Customer Health Check",
  "description": "Provides tailored health check recommendations based on usage and status",

  "paths": [
    {
      "id": "at-risk-customer",
      "name": "At-Risk Customer - Save Path",
      "conditions": [
        {
          "type": "lessThan",
          "target": "attr_num_lastActivityDays",
          "value": 30
        },
        {
          "type": "equals",
          "target": "attr_bool_hasActiveContract",
          "value": true,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "customer win-back re-engagement inactive account features benefits ROI",
            "topK": 4,
            "promptTemplate": "Develop re-engagement strategy for {customerName} (inactive {attr_num_lastActivityDays} days)"
          }
        }
      ]
    },

    {
      "id": "healthy-customer",
      "name": "Healthy Customer - Grow Path",
      "conditions": [
        {
          "type": "greaterThan",
          "target": "attr_num_lastActivityDays",
          "value": 7
        },
        {
          "type": "equals",
          "target": "attr_bool_hasActiveContract",
          "value": true,
          "operator": "and"
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "premium features upsell expansion opportunities advanced capabilities usage optimization",
            "topK": 3,
            "promptTemplate": "Recommend growth opportunities for active customer {customerName} using product {attr_str_product}"
          }
        }
      ]
    },

    {
      "id": "high-value-customer",
      "name": "VIP Customer - Retention Path",
      "conditions": [
        {
          "type": "greaterThan",
          "target": "attr_num_contractValue",
          "value": 100000
        }
      ],
      "actions": [
        {
          "type": "rag",
          "config": {
            "query": "VIP account management executive support concierge success strategy",
            "topK": 3,
            "promptTemplate": "VIP account strategy for {customerName} (Contract: ${attr_num_contractValue})"
          }
        }
      ]
    }
  ],

  "fallback": {
    "id": "standard-check",
    "actions": [
      {
        "type": "rag",
        "config": {
          "query": "customer health check usage metrics adoption satisfaction",
          "topK": 4
        }
      }
    ]
  }
}
```

## How to Load These Configurations

### In Your System

```csharp
public async Task SetupAgentLogic(Guid datasetId, string configJsonPath)
{
    var json = System.IO.File.ReadAllText(configJsonPath);
    
    var dataset = await _datasetRepository.GetAsync(datasetId);
    dataset.AgentLogic = json;
    
    await _datasetRepository.UpdateAsync(dataset);
}
```

### Testing the Configuration

```javascript
const config = {
    datasetId: "your-dataset-id",
    message: "I'm looking for enterprise solutions for our manufacturing business",
    promptAttributes: {
        useCase: "sales",
        stringAttributes: {
            industry: "manufacturing",
            productInterest: "enterprise-suite"
        },
        numericAttributes: {
            budget: 250000,
            teamSize: 150
        }
    }
};

const response = await fetch('/api/chat/send-message', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(config)
});
```

## Best Practices for Your Configurations

1. ? **Use meaningful attribute names** that match your business domain
2. ? **Group related conditions** with nested paths
3. ? **Always provide fallback** for unmatched scenarios
4. ? **Use similarity thresholds** appropriately (0.5-0.7 recommended)
5. ? **Include helpful promptTemplate** to guide the AI
6. ? **Test each path** independently
7. ? **Monitor which paths execute** most frequently

Ready to implement? Start with one configuration and expand from there!
