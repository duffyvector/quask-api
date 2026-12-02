# Connection Configuration - Quick Reference

## Files Created

| File | Path |
|------|------|
| **ConnectionTypeEnum.cs** | `src/vectorapp.Core.Shared/Configuration/ConnectionTypeEnum.cs` |
| **IConnectionConfig.cs** | `src/vectorapp.Core.Shared/Configuration/Connections/IConnectionConfig.cs` |
| **SmtpConnectionConfig.cs** | `src/vectorapp.Core.Shared/Configuration/Connections/SmtpConnectionConfig.cs` |
| **EmailConnectionConfig.cs** | `src/vectorapp.Core.Shared/Configuration/Connections/EmailConnectionConfig.cs` |
| **SqlConnectionConfig.cs** | `src/vectorapp.Core.Shared/Configuration/Connections/SqlConnectionConfig.cs` |
| **ConnectionConfigurationFactory.cs** | `src/vectorapp.Core.Shared/Configuration/Connections/ConnectionConfigurationFactory.cs` |

## Modified Files

| File | Path | Changes |
|------|------|---------|
| **Connection.cs** | `src/vectorapp.Core/Configuration/Connection.cs` | Added `GetParsedConfiguration()` and `SetConfiguration()` methods |

## Quick Examples

### SMTP Configuration
```csharp
var smtpConfig = new SmtpConnectionConfig
{
    Host = "smtp.gmail.com",
    Port = 587,
    Username = "user@gmail.com",
    Password = "app-password",
    FromEmail = "noreply@myapp.com",
    FromName = "My App",
    UseTls = true,
    ValidateSslCertificate = true
};

// Store in connection
var connection = new Connection
{
    Name = "Gmail",
    ConnectionType = "Smtp"
};
connection.SetConfiguration(smtpConfig);

// Retrieve from connection
var retrieved = connection.GetParsedConfiguration() as SmtpConnectionConfig;
```

### Email Service Configuration
```csharp
var emailConfig = new EmailConnectionConfig
{
    ServiceProvider = "SendGrid",
    ApiKey = "SG.xxx_your_api_key_xxx",
    ApiEndpoint = "https://api.sendgrid.com/v3/mail/send",
    FromEmail = "noreply@myapp.com",
    FromName = "My App",
    AdditionalSettings = "{}"
};

var connection = new Connection
{
    Name = "SendGrid",
    ConnectionType = "Email"
};
connection.SetConfiguration(emailConfig);
```

### SQL Database Configuration
```csharp
var sqlConfig = new SqlConnectionConfig
{
    Server = "db.example.com",
    Port = 1433,
    Database = "myappdb",
    Username = "dbuser",
    Password = "dbpassword",
    Provider = "SqlServer",
    UseIntegratedSecurity = false,
    Encrypt = true,
    TrustServerCertificate = false,
    ConnectionTimeout = 30
};

var connection = new Connection
{
    Name = "Production DB",
    ConnectionType = "Sql"
};
connection.SetConfiguration(sqlConfig);
```

### JSON Serialization
```csharp
var json = ConnectionConfigurationFactory.ToJson(smtpConfig);
// Result:
// {
//   "Host": "smtp.gmail.com",
//   "Port": 587,
//   "Username": "user@gmail.com",
//   ...
// }
```

### JSON Deserialization
```csharp
var jsonStr = @"{
  ""Host"": ""smtp.gmail.com"",
  ""Port"": 587,
  ""Username"": ""user@gmail.com"",
  ""Password"": ""password"",
  ""FromEmail"": ""sender@example.com"",
  ""FromName"": ""My App"",
  ""UseTls"": true
}";

var config = ConnectionConfigurationFactory.CreateFromJson(jsonStr, ConnectionType.Smtp);
// or
var config = ConnectionConfigurationFactory.CreateFromJson(jsonStr, "Smtp");
```

### Validation
```csharp
var (isValid, errors) = ConnectionConfigurationFactory.ValidateConfiguration(jsonStr, "Smtp");

if (!isValid)
{
    foreach (var error in errors)
    {
        Console.WriteLine($"Error: {error}");
    }
}
```

### Getting Configuration Type
```csharp
var configType = ConnectionConfigurationFactory.GetConfigurationType("Smtp");
// Returns: typeof(SmtpConnectionConfig)

var configType = ConnectionConfigurationFactory.GetConfigurationType(ConnectionType.Email);
// Returns: typeof(EmailConnectionConfig)
```

## Configuration Properties by Type

### SMTP
- Host ?
- Port ?
- Username ?
- Password ?
- FromEmail ?
- FromName
- UseTls
- UseSsl
- ValidateSslCertificate

### Email Service
- ServiceProvider ?
- ApiKey ?
- ApiEndpoint
- FromEmail ?
- FromName
- AdditionalSettings

### SQL
- Server ?
- Port
- Database ?
- Username (when not using integrated security) ?
- Password (when not using integrated security) ?
- Provider ?
- UseIntegratedSecurity
- Encrypt
- TrustServerCertificate
- ConnectionTimeout

*? = Required field*

## Validation Rules

### SMTP
- Host is required
- Port > 0
- Username is required
- Password is required
- FromEmail is required

### Email Service
- ServiceProvider is required
- ApiKey is required
- FromEmail is required

### SQL
- Server is required
- Port > 0
- Database is required
- Provider is required
- If UseIntegratedSecurity = false:
  - Username is required
  - Password is required

## Enum Values

```csharp
ConnectionType.Smtp      // "Smtp"
ConnectionType.Email     // "Email"
ConnectionType.Sql       // "Sql"
```

## Common Issues & Solutions

| Issue | Solution |
|-------|----------|
| "Failed to parse configuration JSON" | Ensure JSON is valid and uses correct property names |
| Config object is null | Check if JSON format matches the expected type |
| Validation errors | Ensure all required fields are populated |
| Case sensitivity | ConnectionType strings are case-insensitive |
| Password not stored | Store as plaintext in JSON (consider encryption in production) |

## Best Practices

1. **Always validate** before storing configuration
2. **Encrypt sensitive fields** (passwords, API keys) in production
3. **Use the factory** for consistent JSON handling
4. **Handle null** returns from CreateFromJson()
5. **Log validation errors** for debugging
6. **Test round-trip** conversions (object ? JSON ? object)
7. **Use enums** instead of strings when possible
8. **Provide defaults** for optional properties

## Integration Checklist

- [ ] Create database migration for Connection table (if needed)
- [ ] Add API endpoints for CRUD operations
- [ ] Create UI forms for each connection type
- [ ] Add service classes that use configurations
- [ ] Implement encryption for sensitive data
- [ ] Add comprehensive error handling
- [ ] Write unit tests for each config type
- [ ] Add Swagger documentation
- [ ] Update API documentation
- [ ] Test with actual external services
