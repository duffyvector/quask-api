# Connection Configuration Implementation

This document describes the new connection configuration system that has been implemented for the vectorapp application.

## Overview

A flexible connection configuration system has been created to support multiple connection types (SMTP, Email, SQL) with JSON-based configuration storage and deserialization.

## New Files Created

### 1. **ConnectionTypeEnum.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/ConnectionTypeEnum.cs`
- **Purpose:** Enum defining supported connection types
- **Supported Types:**
  - `Smtp` - SMTP server connections for sending emails
  - `Email` - Email service connections (e.g., SendGrid, Office 365)
  - `Sql` - SQL database connections

### 2. **IConnectionConfig.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/Connections/IConnectionConfig.cs`
- **Purpose:** Interface that all connection configuration classes must implement
- **Methods:**
  - `Validate()` - Returns a list of validation error messages (empty if valid)

### 3. **SmtpConnectionConfig.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/Connections/SmtpConnectionConfig.cs`
- **Purpose:** Configuration class for SMTP server connections
- **Properties:**
  - `Host` - SMTP server hostname or IP
  - `Port` - SMTP server port
  - `Username` - Authentication username
  - `Password` - Authentication password
  - `FromEmail` - Sender email address
  - `FromName` - Sender display name
  - `UseTls` - Enable TLS encryption
  - `UseSsl` - Enable SSL encryption
  - `ValidateSslCertificate` - SSL certificate validation flag
- **Validation:** Ensures all required fields are populated

### 4. **EmailConnectionConfig.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/Connections/EmailConnectionConfig.cs`
- **Purpose:** Configuration class for email service connections (SendGrid, Office 365, AWS SES, etc.)
- **Properties:**
  - `ServiceProvider` - Email service provider name
  - `ApiKey` - API key/token for authentication
  - `ApiEndpoint` - API endpoint URL
  - `FromEmail` - Sender email address
  - `FromName` - Sender display name
  - `AdditionalSettings` - JSON string for provider-specific settings
- **Validation:** Ensures required fields are present

### 5. **SqlConnectionConfig.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/Connections/SqlConnectionConfig.cs`
- **Purpose:** Configuration class for SQL database connections
- **Properties:**
  - `Server` - Database server hostname or IP
  - `Port` - Database port (default: 1433)
  - `Database` - Database name
  - `Username` - Database user
  - `Password` - Database password
  - `Provider` - Database provider (SqlServer, MySQL, PostgreSQL, Oracle)
  - `UseIntegratedSecurity` - Windows authentication flag
  - `Encrypt` - Connection encryption flag
  - `TrustServerCertificate` - SSL certificate trust flag
  - `ConnectionTimeout` - Connection timeout in seconds
- **Validation:** Ensures required fields are present based on authentication method

### 6. **ConnectionConfigurationFactory.cs**
- **Location:** `src/vectorapp.Core.Shared/Configuration/Connections/ConnectionConfigurationFactory.cs`
- **Purpose:** Factory for creating and deserializing connection configurations
- **Key Methods:**
  - `CreateFromJson(string jsonConfiguration, string connectionType)` - Deserializes JSON to appropriate config class
  - `CreateFromJson(string jsonConfiguration, ConnectionType connectionType)` - Overload using enum
  - `ToJson(IConnectionConfig config)` - Serializes config object to JSON
  - `GetConfigurationType(string connectionType)` - Gets the config class Type
  - `ValidateConfiguration(string jsonConfiguration, string connectionType)` - Validates JSON configuration
  - `GetJsonOptions()` - Provides consistent JSON serialization options

## Modified Files

### Connection.cs
- **Location:** `src/vectorapp.Core/Configuration/Connection.cs`
- **Changes:**
  - Added import for `ConnectionConfigurationFactory`
  - Added `GetParsedConfiguration()` method - Returns parsed IConnectionConfig from JSON
  - Added `SetConfiguration(IConnectionConfig config)` method - Stores config as JSON

## Usage Examples

### Creating a Configuration from JSON

```csharp
// SMTP Configuration
var smtpJson = @"{
  ""Host"": ""smtp.gmail.com"",
  ""Port"": 587,
  ""Username"": ""user@example.com"",
  ""Password"": ""password"",
  ""FromEmail"": ""sender@example.com"",
  ""FromName"": ""My App"",
  ""UseTls"": true
}";

var smtpConfig = ConnectionConfigurationFactory.CreateFromJson(smtpJson, "Smtp");
// or
var smtpConfig = ConnectionConfigurationFactory.CreateFromJson(smtpJson, ConnectionType.Smtp);
```

### Validating Configuration

```csharp
var (isValid, errors) = ConnectionConfigurationFactory.ValidateConfiguration(jsonString, "Smtp");
if (!isValid)
{
    foreach (var error in errors)
    {
        Console.WriteLine(error);
    }
}
```

### Using with Connection Entity

```csharp
// Store configuration
var connection = new Connection
{
    Name = "Gmail SMTP",
    ConnectionType = "Smtp"
};

var config = new SmtpConnectionConfig { /* ... */ };
connection.SetConfiguration(config);
// connection.Configuration now contains JSON

// Retrieve configuration
var retrievedConfig = connection.GetParsedConfiguration() as SmtpConnectionConfig;
```

### Serializing Configuration to JSON

```csharp
var config = new SqlConnectionConfig
{
    Server = "localhost",
    Port = 1433,
    Database = "mydb",
    Provider = "SqlServer"
};

var json = ConnectionConfigurationFactory.ToJson(config);
// json contains properly formatted JSON
```

## Architecture Benefits

1. **Type Safety** - Specific config classes for each connection type
2. **Validation** - Built-in validation for each config type
3. **Flexibility** - JSON storage allows easy persistence and modification
4. **Extensibility** - New connection types can be added by creating new config classes
5. **Factory Pattern** - Centralized deserialization logic
6. **Null Safety** - Graceful handling of invalid JSON
7. **Case-Insensitive JSON** - Connection type strings are case-insensitive

## Extension Guide

To add a new connection type:

1. Create a new enum value in `ConnectionTypeEnum.cs`:
   ```csharp
   MyCustomConnection
   ```

2. Create a new config class implementing `IConnectionConfig`:
   ```csharp
   public class MyCustomConnectionConfig : IConnectionConfig
   {
       public string Property1 { get; set; }
       public int Property2 { get; set; }
       
       public List<string> Validate()
       {
           var errors = new List<string>();
           if (string.IsNullOrWhiteSpace(Property1))
               errors.Add("Property1 is required");
           return errors;
       }
   }
   ```

3. Add the new type to `ConnectionConfigurationFactory`:
   ```csharp
   public static IConnectionConfig CreateFromJson(string jsonConfiguration, string connectionType)
   {
       return connectionType?.ToLower() switch
       {
           // ... existing cases ...
           "mycustomconnection" => JsonSerializer.Deserialize<MyCustomConnectionConfig>(...),
           _ => null
       };
   }
   ```

## Testing Recommendations

- Test JSON serialization/deserialization for each config type
- Test validation with missing required fields
- Test with invalid JSON strings
- Test case-insensitivity of connection type strings
- Test round-trip (object ? JSON ? object) conversions
