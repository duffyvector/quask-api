# ?? Database Migration: Add ArchivePathTemplate Field

## Summary

Add a new optional column `ArchivePathTemplate` to the `Datasets` table to support dynamic archive path configuration.

---

## Migration Steps

### Step 1: Create Migration File

```bash
dotnet ef migrations add AddArchivePathTemplateToDataset
```

### Step 2: Update Generated Migration

The auto-generated migration should add:

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AddColumn<string>(
        name: "ArchivePathTemplate",
        table: "Datasets",
        type: "nvarchar(500)",
        maxLength: 500,
        nullable: true);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropColumn(
        name: "ArchivePathTemplate",
        table: "Datasets");
}
```

### Step 3: Apply Migration

```bash
dotnet ef database update
```

---

## Column Details

| Property | Value | Notes |
|----------|-------|-------|
| Column Name | `ArchivePathTemplate` | - |
| Data Type | `nvarchar(500)` | Supports path templates with substitutions |
| Nullable | `true` | Optional; defaults in code if not set |
| Max Length | 500 | Reasonable limit for path templates |
| Default Value | `NULL` | Falls back to hardcoded default if empty |

---

## SQL Script (If Manual)

```sql
ALTER TABLE [Datasets]
ADD [ArchivePathTemplate] NVARCHAR(500) NULL;
```

---

## Verify Migration

### Check Column Exists
```sql
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Datasets' AND COLUMN_NAME = 'ArchivePathTemplate';
```

### Expected Result
```
ArchivePathTemplate | nvarchar | 500 | YES
```

---

## Backward Compatibility

? **Fully Backward Compatible**

- Column is **nullable**
- Code defaults to standard structure if empty
- No existing data affected
- Existing reports continue working as before

---

## Rollback (If Needed)

```bash
dotnet ef migrations remove
```

Or manually:
```sql
ALTER TABLE [Datasets]
DROP COLUMN [ArchivePathTemplate];
```

---

## Configuration Integration

Once migration is applied, you can:

1. **Set via UI**: Add `ArchivePathTemplate` field to Dataset creation/edit form
2. **Set via API**: Include in DatasetDto and mapping
3. **Set via SQL**: 
   ```sql
   UPDATE [Datasets] 
   SET [ArchivePathTemplate] = 'archives/{{year}}/{{month}}/{{franchiseNumber}}'
   WHERE [Name] = 'Sales Report';
   ```

---

## Testing

### Test 1: New Dataset with Custom Path
```sql
INSERT INTO [Datasets] (
    [Name],
    [AgentType],
    [ReportFilename],
    [ArchivePathTemplate]
)
VALUES (
    'Sales Report',
    'Report',
    'SalesReport',
    'reports/{{year}}/{{month}}/{{franchiseNumber}}'
);
```

### Test 2: Existing Dataset (No Path Set)
```sql
SELECT [Id], [Name], [ArchivePathTemplate], [ReportFilename]
FROM [Datasets]
WHERE [ArchivePathTemplate] IS NULL;
```

Expected: Should still work using code defaults

---

## Entity Framework Configuration

The column is already configured in `Dataset.cs`:

```csharp
[StringLength(500)]
public virtual string ArchivePathTemplate { get; set; }
```

No additional `DbContext` configuration needed.

---

## Complete Checklist

- [ ] Run `dotnet ef migrations add AddArchivePathTemplateToDataset`
- [ ] Review generated migration file
- [ ] Run `dotnet ef database update`
- [ ] Verify column exists in database
- [ ] Test creating new dataset with custom path
- [ ] Test existing datasets (should use defaults)
- [ ] Update UI to include `ArchivePathTemplate` field
- [ ] Update API documentation
- [ ] Deploy to staging/production

---

**Migration Ready!** ?
