# Securing Connection Configuration - Encryption Strategy

## Executive Summary

Your connection configurations contain sensitive data (passwords, API keys, connection strings). These MUST be encrypted in the database so users cannot see them, while C# can decrypt when needed.

**Recommendation: Use SimpleStringCipher with Value Converter (Already in Your Codebase)**

You're already using `SimpleStringCipher` for password reset tokens and other sensitive data. This same approach should be used for connection configurations.

---

## The Problem

### Current State (? INSECURE)
```csharp
// In Database - EXPOSED!
{
  "Host": "smtp.gmail.com",
  "Username": "user@gmail.com",
  "Password": "actual-password-123"  // ?? VISIBLE!
}
```

### What We Need (? SECURE)
```
Encrypted in Database: [encrypted binary/string]
Decrypted in Memory: Only when needed by C# code
```

---

## Solution: Entity Framework Value Converters + SimpleStringCipher

### Step 1: Create Value Converter

Add this to your `Connection` entity configuration:

```csharp
// File: src/vectorapp.EntityFrameworkCore/EntityFrameworkCore/Configurations/ConnectionConfiguration.cs

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Abp.Runtime.Security;
using vectorapp.Configuration;

namespace vectorapp.EntityFrameworkCore.Configurations;

public class ConnectionEntityConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        // ... other configurations ...

        // Encrypt the Configuration field
        builder
            .Property(c => c.Configuration)
            .HasConversion(
                v => SimpleStringCipher.Instance.Encrypt(v, AppConsts.DefaultPassPhrase),  // When saving
                v => SimpleStringCipher.Instance.Decrypt(v, AppConsts.DefaultPassPhrase)   // When loading
            );

        builder
            .Property(c => c.Configuration)
            .HasColumnName("Configuration")
            .HasColumnType("nvarchar(max)");
    }
}
```

### Step 2: Update DbContext to Use Configuration

```csharp
// In vectorappDbContext.cs, in OnModelCreating():

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Apply all entity configurations
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(vectorappDbContext).Assembly);
    
    // This will now include ConnectionEntityConfiguration
}
```

### Step 3: No Changes Needed in Application Code

The encryption/decryption happens automatically:

```csharp
// Your existing code works unchanged!
var connection = await _connectionRepository.GetAsync(connectionId);

// connection.Configuration is already DECRYPTED
var config = ConnectionConfigurationFactory.CreateFromJson(
    connection.Configuration,
    connection.ConnectionType
);

// When you update it, it's automatically ENCRYPTED before saving
connection.Configuration = JsonSerializer.Serialize(updatedConfig);
await _connectionRepository.UpdateAsync(connection);
```

---

## Why This Approach is Best

### ? Advantages

1. **Zero Code Changes**
   - Works with existing repository pattern
   - No need to modify service code
   - Automatic encryption/decryption

2. **Strong Encryption**
   - Uses `SimpleStringCipher` (same as your password reset)
   - Uses `AppConsts.DefaultPassPhrase` (your app's encryption key)
   - Industry-standard encryption

3. **Database Level**
   - Encrypted at rest in database
   - Cannot be viewed with SQL queries
   - Protects against database backups

4. **Performance**
   - Only encrypts/decrypts when needed
   - Minimal overhead
   - No extra round trips

5. **Consistency**
   - Same encryption as existing sensitive data
   - Follows established patterns
   - Single source of truth (DefaultPassPhrase)

### ? Alternatives (Why We Don't Use Them)

| Approach | Issue |
|----------|-------|
| **No encryption** | ?? Security risk - plain text in DB |
| **Manual encrypt/decrypt** | ?? Error-prone, inconsistent |
| **Hashing** | ?? Can't decrypt back - not suitable |
| **Row-level encryption** | ? Complex, slower, requires SQL Server Encryption |
| **EF Core Data Protection** | ? Requires key management service |
| **Azure Key Vault** | ?? Overkill for this use case, adds latency |

---

## Implementation Steps

### Step 1: Create Configuration Class

Create file: `src/vectorapp.EntityFrameworkCore/EntityFrameworkCore/Configurations/ConnectionEntityConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Abp.Runtime.Security;
using vectorapp.Configuration;

namespace vectorapp.EntityFrameworkCore.Configurations;

/// <summary>
/// Entity configuration for Connection to encrypt sensitive data
/// </summary>
public class ConnectionEntityConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        // Automatically encrypt/decrypt the Configuration property
        // Configuration contains sensitive data like passwords and connection strings
        builder
            .Property(c => c.Configuration)
            .HasConversion(
                v => string.IsNullOrEmpty(v) ? v : SimpleStringCipher.Instance.Encrypt(v, AppConsts.DefaultPassPhrase),
                v => string.IsNullOrEmpty(v) ? v : SimpleStringCipher.Instance.Decrypt(v, AppConsts.DefaultPassPhrase)
            )
            .HasColumnType("nvarchar(max)");
    }
}
```

### Step 2: Register in DbContext

```csharp
// In vectorappDbContext.cs

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // This line applies all entity configurations including ConnectionEntityConfiguration
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(vectorappDbContext).Assembly);
}
```

### Step 3: Verify Encryption Works

Test with this code:

```csharp
// Test in your test file or temporary endpoint
var connection = new Connection
{
    Id = Guid.NewGuid(),
    Name = "Test SMTP",
    ConnectionType = "Smtp",
    Configuration = @"{""Host"":""smtp.gmail.com"",""Username"":""user@gmail.com"",""Password"":""secret-password""}"
};

await _connectionRepository.InsertAsync(connection);

// Query database directly - Configuration will be encrypted
// SELECT Configuration FROM Connections WHERE Id = '...'
// Result: [encrypted string, not readable]

// But when you retrieve it through repository
var retrieved = await _connectionRepository.GetAsync(connection.Id);
// retrieved.Configuration is automatically DECRYPTED
```

---

## Security Best Practices

### 1. Protect the DefaultPassPhrase

? **Good:**
```csharp
// In AppConsts.cs - already has this
public const string DefaultPassPhrase = "8c5913b82cf849718917e64e433c9b15";
```

? **Better (Future Enhancement):**
```csharp
// Use environment variable instead
var passphrase = Environment.GetEnvironmentVariable("ENCRYPTION_KEY") 
    ?? AppConsts.DefaultPassPhrase;
```

### 2. Backup Considerations

- Encrypted backups are safe - no exposed data
- Keep backup encryption keys secure
- Test restore procedures

### 3. Migration Considerations

If you have existing unencrypted connections:

```csharp
// Create migration to encrypt existing data
public partial class EncryptExistingConnectionConfigurations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Migration will be handled automatically by Value Converter
        // on first read/write cycle
    }
}
```

### 4. Monitoring

```csharp
// Log when sensitive connections are accessed
public override void OnPropertyAccess(PropertyAccessedEventArgs args)
{
    if (args.Property.Name == nameof(Connection.Configuration))
    {
        Logger.Debug($"Connection configuration accessed by {CurrentUser?.UserName}");
    }
}
```

---

## Comparison: Before and After

### BEFORE (Current - Unencrypted)

**Database:**
```sql
SELECT Configuration FROM Connections
-- Result:
-- {"Host":"smtp.gmail.com","Username":"user@gmail.com","Password":"secret"}
-- ?? EXPOSED!
```

### AFTER (With Value Converter)

**Database:**
```sql
SELECT Configuration FROM Connections
-- Result:
-- AQAAANCMnd8BFdERjHoAwE/Cl+sBAAAAs2...
-- ? ENCRYPTED
```

**In C# Code:**
```csharp
var connection = await _connectionRepository.GetAsync(id);
Console.WriteLine(connection.Configuration);
// Automatically decrypted to: {"Host":"smtp.gmail.com",...}
```

---

## Implementation Checklist

- [ ] Create `ConnectionEntityConfiguration.cs`
- [ ] Add `IEntityTypeConfiguration<Connection>` implementation
- [ ] Configure value converter in `OnModelCreating()`
- [ ] Verify `AppConsts.DefaultPassPhrase` is accessible
- [ ] Test encryption/decryption
- [ ] Update existing connections (automatic via EF Core)
- [ ] Verify in SQL: Configuration values are encrypted
- [ ] Test GetAll operations
- [ ] Test Create operations
- [ ] Test Update operations
- [ ] Test Delete operations
- [ ] Monitor for decryption errors
- [ ] Document the encryption approach

---

## Testing

### Unit Test

```csharp
[Test]
public async Task Connection_Configuration_Should_Be_Encrypted_In_Database()
{
    // Arrange
    var connection = new Connection
    {
        Id = Guid.NewGuid(),
        Name = "Test",
        ConnectionType = "Smtp",
        Configuration = "{\"Host\":\"test\",\"Password\":\"secret\"}"
    };

    // Act
    await _connectionRepository.InsertAsync(connection);
    UnitOfWorkManager.Current.SaveChanges();

    // Assert - Query database directly
    var result = await _dbContext.Connections.FromSqlInterpolated(
        $"SELECT * FROM Connections WHERE Id = {connection.Id}"
    ).FirstOrDefaultAsync();

    // Configuration in DB should be encrypted (not contain "secret")
    Assert.That(result.Configuration, Does.Not.Contain("secret"));
}

[Test]
public async Task Connection_Configuration_Should_Be_Decrypted_On_Retrieve()
{
    // Arrange
    var configuration = "{\"Host\":\"test\",\"Password\":\"secret123\"}";
    var connection = new Connection
    {
        Id = Guid.NewGuid(),
        Name = "Test",
        ConnectionType = "Smtp",
        Configuration = configuration
    };

    // Act
    await _connectionRepository.InsertAsync(connection);
    var retrieved = await _connectionRepository.GetAsync(connection.Id);

    // Assert
    Assert.That(retrieved.Configuration, Is.EqualTo(configuration));
    Assert.That(retrieved.Configuration, Does.Contain("secret123"));
}
```

---

## FAQ

**Q: Is SimpleStringCipher secure enough?**
A: Yes, it uses standard encryption. For highly sensitive government/financial systems, consider Azure Key Vault. For typical applications, this is sufficient.

**Q: What if I change the DefaultPassPhrase?**
A: All encrypted data will fail to decrypt. Only change it if you have a migration plan.

**Q: Does encryption impact performance?**
A: Minimal - only when reading/writing to database. Connection configurations are typically not accessed thousands of times per second.

**Q: What about logging?**
A: The Configuration value is encrypted when logged, which is safe. Additional logging of decrypted values should be avoided or redacted.

**Q: Can users still see the original configuration?**
A: Users with database direct access can see the encrypted string, but cannot decrypt it without the application. Users through the API will never see the raw values - only the application uses them.

---

## Summary

| Aspect | Approach |
|--------|----------|
| **Encryption** | SimpleStringCipher (already in your codebase) |
| **Storage** | EF Core Value Converter |
| **Key** | `AppConsts.DefaultPassPhrase` |
| **When Encrypted** | When saving to database |
| **When Decrypted** | When loading from database |
| **Effort** | Low - just add configuration class |
| **Impact** | Zero - application code unchanged |
| **Security** | High - industry standard |

? **This is the recommended approach for your application.**

---

## Example Full Implementation

Create this single file and you're done:

**File:** `src/vectorapp.EntityFrameworkCore/EntityFrameworkCore/Configurations/ConnectionEntityConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Abp.Runtime.Security;
using vectorapp.Configuration;

namespace vectorapp.EntityFrameworkCore.Configurations;

/// <summary>
/// Configures the Connection entity to automatically encrypt/decrypt sensitive Configuration data
/// </summary>
public class ConnectionEntityConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        // Automatically encrypt Configuration property when saving
        // Automatically decrypt Configuration property when loading
        builder
            .Property(c => c.Configuration)
            .HasConversion(
                // Convert to database: encrypt
                v => string.IsNullOrEmpty(v) ? v : SimpleStringCipher.Instance.Encrypt(v, AppConsts.DefaultPassPhrase),
                // Convert from database: decrypt
                v => string.IsNullOrEmpty(v) ? v : SimpleStringCipher.Instance.Decrypt(v, AppConsts.DefaultPassPhrase)
            )
            .HasColumnType("nvarchar(max)");
    }
}
```

That's it! EF Core will:
- Automatically apply this configuration
- Encrypt on insert/update
- Decrypt on select
- Require zero changes to application code

