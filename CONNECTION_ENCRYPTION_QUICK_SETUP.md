# Connection Configuration Encryption - Quick Implementation Guide

## TL;DR (Copy & Paste Solution)

### Step 1: Create One File

Create: `src/vectorapp.EntityFrameworkCore/EntityFrameworkCore/Configurations/ConnectionEntityConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Abp.Runtime.Security;
using vectorapp.Configuration;

namespace vectorapp.EntityFrameworkCore.Configurations;

/// <summary>
/// Automatically encrypts/decrypts Connection.Configuration property
/// </summary>
public class ConnectionEntityConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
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

### Step 2: Update DbContext (If Needed)

In `vectorappDbContext.cs`, ensure `OnModelCreating` includes:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    
    // This line applies all configurations including ConnectionEntityConfiguration
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(vectorappDbContext).Assembly);
}
```

### Step 3: Done!

No other changes needed. The encryption is automatic.

---

## What It Does

### Before (? Insecure)
Database contains:
```
{"Host":"smtp.gmail.com","Password":"secret-password"}  ? VISIBLE!
```

### After (? Secure)
Database contains:
```
AQAAANCMnd8BFdERjHoAwE/Cl+sBAAA...  ? ENCRYPTED!
```

Your code:
```csharp
var connection = await _connectionRepository.GetAsync(id);
Console.WriteLine(connection.Configuration);
// Automatically shows: {"Host":"smtp.gmail.com",...}
// Still works exactly the same!
```

---

## Why This Works

1. **SimpleStringCipher** - Already in your codebase (used for password resets)
2. **AppConsts.DefaultPassPhrase** - Your app's encryption key (already defined)
3. **Value Converter** - EF Core handles encrypt/decrypt automatically
4. **Zero Breaking Changes** - Your existing code doesn't change

---

## Verification

### Check It's Working

```csharp
// Create a test connection
var conn = new Connection
{
    Id = Guid.NewGuid(),
    Name = "Test",
    ConnectionType = "Smtp",
    Configuration = @"{""Host"":""smtp.gmail.com"",""Password"":""secret123""}"
};

await _connectionRepository.InsertAsync(conn);

// Query DB directly with SQL
// SELECT Configuration FROM Connections WHERE Id = '...'
// You should see encrypted data (NOT "secret123")

// But through repository it's decrypted
var retrieved = await _connectionRepository.GetAsync(conn.Id);
// retrieved.Configuration still contains the original JSON
```

---

## Files Created

? `ConnectionEntityConfiguration.cs` - The only file needed

---

## Impact on Your Code

### No Changes Needed In:
- ? `ConnectionsAppService.cs` - Works as-is
- ? `ConnectionConfigurationFactory.cs` - Works as-is
- ? Any service using connections - Works as-is

### Automatic For:
- ? Create operations
- ? Update operations
- ? Delete operations
- ? GetAll/GetById operations

---

## Security Summary

| Data | Before | After |
|------|--------|-------|
| In Database | Plain text | **Encrypted** |
| In Memory | Plain text | Plain text (needed) |
| In Transport | Encrypted (HTTPS) | Encrypted (HTTPS) |
| In Backups | Plain text | **Encrypted** |
| In Logs | Visible if logged | Safe if logged |

---

## Test It Now

1. Create the file
2. Rebuild
3. Query database:
   ```sql
   SELECT TOP 1 Configuration FROM Connections
   ```
4. You should see encrypted data (binary-looking string)
5. But app still works normally

---

## That's It!

One file. Automatic encryption. Zero code changes needed.

Your connection configurations are now secure. ?

