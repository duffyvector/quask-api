using System.Collections.Generic;
using System.Linq;
using vectorapp.Authorization;
using vectorapp.Dynamic.Dtos;

namespace vectorapp.Dynamic;

/// <summary>
/// Holds the per-entity registration for every entity queryable via IDynamicQueryAppService.
/// Drives both security enforcement (RequiredPermission) and schema discovery (Fields).
/// Sensitive fields are excluded entirely — they cannot be queried or searched.
/// </summary>
public class EntityRegistration
{
    public string RequiredPermission { get; init; }
    public List<EntityFieldDto> Fields { get; init; }
    public List<EntityCollectionRegistration> Collections { get; init; } = new();

    public EntityCollectionRegistration FindCollection(string fieldName) =>
        Collections.FirstOrDefault(collection =>
            collection.FieldName.Equals(fieldName, System.StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Backend-only query metadata for a registered one-to-many field.
/// SQL identifiers are static registry values and are never accepted from clients.
/// </summary>
public class EntityCollectionRegistration
{
    public string FieldName { get; init; }
    public string RequiredPermission { get; init; }
    public string NavigationProperty { get; init; }
    public string TableName { get; init; }
    public string ForeignKeyColumn { get; init; }
    public string DiscriminatorColumn { get; init; }
    public string DiscriminatorValue { get; init; }
    public string ValueColumn { get; init; } = "Value";
    public string NormalizedValueColumn { get; init; } = "NormalizedValue";
    public string LabelColumn { get; init; } = "Label";
    public string ActiveColumn { get; init; } = "IsActive";
    public string PrimaryColumn { get; init; } = "IsPrimary";
}

/// <summary>
/// Static registry of all entities available to the dynamic query system.
/// Single source of truth for permissions, allowed fields, data types,
/// and which fields participate in generic search (IsSearchable).
/// </summary>
public static class EntityRegistry
{
    private static readonly Dictionary<string, EntityRegistration> _registry =
        new(System.StringComparer.OrdinalIgnoreCase)
    {
        ["ExportJob"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ExportJobs,
            Fields = new List<EntityFieldDto>
            {
                F("id",                  "Id",                   "guid",     sortable: true),
                F("name",                "Name",                 "string",   filterable: true, sortable: true,  searchable: true),
                F("query",               "Query",                "string",   filterable: true, sortable: false, searchable: true),
                F("queryParams",         "Query Params",         "string",   filterable: true),
                F("schedule",            "Schedule",             "string",   filterable: true, sortable: true,  searchable: true),
                F("isActive",            "Is Active",            "boolean",  filterable: true, sortable: true),
                F("jobGroup",            "Job Group",            "string",   filterable: true, sortable: true,  searchable: true),
                F("exportFileFormat",    "Export Format",        "string",   filterable: true, sortable: true),
                F("exportFilename",      "Export Filename",      "string",   filterable: true, sortable: true),
                F("exportPath",          "Export Path",          "string",   filterable: true),
                F("dateRangeSchedule",   "Date Range Schedule",  "string",   filterable: true, sortable: true),
                F("startDate",           "Start Date",           "datetime", filterable: true, sortable: true),
                F("endDate",             "End Date",             "datetime", filterable: true, sortable: true),
                F("lastExecutionTime",   "Last Execution",       "datetime", filterable: true, sortable: true),
                F("emailRecipients",     "Email Recipients",     "string",   filterable: true),
                F("importConnectionId",  "Import Connection Id", "guid",     filterable: true),
                F("exportConnectionId",  "Export Connection Id", "guid",     filterable: true),
                F("exportDatasetId",     "Export Dataset Id",    "guid",     filterable: true),
                F("emailTemplateId",     "Email Template Id",    "guid",     filterable: true),
            }
        },

        ["Connection"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Connections,
            Fields = new List<EntityFieldDto>
            {
                // Configuration, TwilioAuthToken, TwilioAccountSid intentionally excluded
                F("id",              "Id",               "guid",   sortable: true),
                F("name",            "Name",             "string", filterable: true, sortable: true, searchable: true),
                F("connectionType",  "Connection Type",  "string", filterable: true, sortable: true, searchable: true),
                F("twilioFromNumber","From Number",      "string", filterable: true, sortable: true),
                F("twilioMessageService","Message Service","string",filterable: true),
            }
        },

        ["ImportJob"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ImportJobs,
            Fields = new List<EntityFieldDto>
            {
                F("id",               "Id",               "guid",   sortable: true),
                F("filename",         "Filename",         "string", filterable: true, sortable: true, searchable: true),
                F("fileType",         "File Type",        "string", filterable: true, sortable: true, searchable: true),
                F("targetTableName",  "Target Table",     "string", filterable: true, sortable: true, searchable: true),
                F("status",           "Status",           "string", filterable: true, sortable: true),
                F("totalRows",        "Total Rows",       "number", filterable: true, sortable: true),
                F("insertedRows",     "Inserted Rows",    "number", filterable: true, sortable: true),
                F("updatedRows",      "Updated Rows",     "number", filterable: true, sortable: true),
                F("failedRows",       "Failed Rows",      "number", filterable: true, sortable: true),
                F("startedDate",      "Started",          "datetime", filterable: true, sortable: true),
                F("completedDate",    "Completed",        "datetime", filterable: true, sortable: true),
                F("versionNumber",    "Version",          "number", filterable: true, sortable: true),
                F("period",           "Period",           "string", filterable: true, sortable: true),
                F("importTemplateId", "Import Template",  "guid",   filterable: true),
            }
        },

        ["ImportTemplate"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ImportTemplates,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("description",  "Description",  "string", filterable: true, searchable: true),
                F("tableName",    "Table Name",   "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["ExportJobExecution"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ExportJobExecutions,
            Fields = new List<EntityFieldDto>
            {
                F("id",            "Id",             "guid",     sortable: true),
                F("exportJobId",   "Export Job Id",  "guid",     filterable: true),
                F("status",        "Status",         "string",   filterable: true, sortable: true, searchable: true),
                F("startedAt",     "Started At",     "datetime", filterable: true, sortable: true),
                F("completedAt",   "Completed At",   "datetime", filterable: true, sortable: true),
                F("rowsExported",  "Rows Exported",  "number",   filterable: true, sortable: true),
                F("errorMessage",  "Error Message",  "string",   filterable: true),
            }
        },

        ["EmailTemplate"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_EmailTemplates,
            Fields = new List<EntityFieldDto>
            {
                F("id",       "Id",       "guid",   sortable: true),
                F("name",     "Name",     "string", filterable: true, sortable: true, searchable: true),
                F("subject",  "Subject",  "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["EmailQueue"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_EmailQueues,
            Fields = new List<EntityFieldDto>
            {
                F("id",            "Id",            "guid",     sortable: true),
                F("toAddress",     "To",            "string",   filterable: true, sortable: true, searchable: true),
                F("subject",       "Subject",       "string",   filterable: true, sortable: true, searchable: true),
                F("status",        "Status",        "string",   filterable: true, sortable: true),
                F("sentAt",        "Sent At",       "datetime", filterable: true, sortable: true),
                F("creationTime",  "Created",       "datetime", filterable: true, sortable: true),
            }
        },

        ["Dataset"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Datasets,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("description",  "Description",  "string", filterable: true, searchable: true),
                F("connectionId", "Connection Id","guid",   filterable: true),
            }
        },

        ["Contact"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Contacts,
            Fields = new List<EntityFieldDto>
            {
                F("id",          "Id",           "guid",   sortable: true),
                F("firstName",   "First Name",   "string", filterable: true, sortable: true, searchable: true),
                F("lastName",    "Last Name",    "string", filterable: true, sortable: true, searchable: true),
                F("address1",    "Address 1",    "string", filterable: true, sortable: true, searchable: true),
                F("address2",    "Address 2",    "string", filterable: true, sortable: true),
                F("country",     "Country",      "string", filterable: true, sortable: true, searchable: true),
                F("city",        "City",         "string", filterable: true, sortable: true, searchable: true),
                F("state",       "State",        "string", filterable: true, sortable: true, searchable: true),
                F("postalCode",  "Postal Code",  "string", filterable: true, sortable: true, searchable: true),
                F("isProvisional","Is Provisional","boolean",filterable: true, sortable: true),
                F("source",      "Source",       "string", filterable: true, sortable: true, searchable: true),
                F("provisionDate","Provision Date","datetime", filterable: true, sortable: true),
                F("provisionUserId","Provision User Id","number", filterable: true, sortable: true),
                F("defaultOwnerId","Default Owner Id","number", filterable: true, sortable: true),
                F("externalId",  "External Id",  "string", filterable: true, sortable: true, searchable: true),
                F("commercial",  "Commercial",   "boolean", filterable: true, sortable: true),
                F("companyName", "Company Name", "string", filterable: true, sortable: true, searchable: true),
                F("customerType", "Customer Type", "string", filterable: true, sortable: true, searchable: true),
                F("fullName",    "Full Name",    "string", filterable: true, sortable: true, searchable: true),
                F("sortName",    "Sort Name",    "string", filterable: true, sortable: true, searchable: true),
                F("doNotSellPersonalInfo", "Do Not Sell Personal Info", "boolean", filterable: true, sortable: true),
                F("doNotCall",   "Do Not Call",   "boolean", filterable: true, sortable: true),
                F("doNotText",   "Do Not Text",   "boolean", filterable: true, sortable: true),
                F("doNotMail",   "Do Not Mail",   "boolean", filterable: true, sortable: true),
                F("doNotEmail",  "Do Not Email",  "boolean", filterable: true, sortable: true),
                F("doNotSellToCustomer", "Do Not Sell To Customer", "boolean", filterable: true, sortable: true),
                F("flagged",     "Flagged",       "boolean", filterable: true, sortable: true),
                F("flaggedDetails", "Flagged Details", "string", filterable: true, sortable: true, searchable: true),
                F("flaggedNotes", "Flagged Notes", "string", filterable: true, sortable: true, searchable: true),
                F("yearHomeBuilt", "Year Home Built", "number", filterable: true, sortable: true),
                F("homeValue", "Home Value", "string", filterable: true, sortable: true, searchable: true),
                F("householdIncome", "Household Income", "string", filterable: true, sortable: true, searchable: true),
                F("yearHomePurchased", "Year Home Purchased", "number", filterable: true, sortable: true),
                F("accountingId", "Accounting Id", "string", filterable: true, sortable: true, searchable: true),
                F("utmCampaign", "UTM Campaign", "string", filterable: true, sortable: true, searchable: true),
                F("utmSource", "UTM Source", "string", filterable: true, sortable: true, searchable: true),
                F("utmMedium", "UTM Medium", "string", filterable: true, sortable: true, searchable: true),
                F("webId", "Web Id", "string", filterable: true, sortable: true, searchable: true),
                F("timeZoneId",  "Time Zone",    "string", filterable: true, sortable: true, searchable: true),
                F("dataSourceSystem", "Data Source System", "string", filterable: true, sortable: true, searchable: true),
                F("secondaryFirstName", "Secondary First Name", "string", filterable: true, sortable: true, searchable: true),
                F("secondaryLastName", "Secondary Last Name", "string", filterable: true, sortable: true, searchable: true),
                F("lastContactDtm", "Last Contact", "datetime", filterable: true, sortable: true),
                F("firstOpportunityDtm", "First Opportunity", "datetime", filterable: true, sortable: true),
                F("firstApptSetDtm", "First Appt Set", "datetime", filterable: true, sortable: true),
                F("firstContractDtm", "First Contract", "datetime", filterable: true, sortable: true),
                CF("phones",      "Phones"),
                CF("emails",      "Emails"),
            },
            Collections = new List<EntityCollectionRegistration>
            {
                ContactInformationCollection("phones", "Phone"),
                ContactInformationCollection("emails", "Email"),
            },
        },

        ["ContactInformation"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ContactInformations,
            Fields = new List<EntityFieldDto>
            {
                F("id",        "Id",        "guid",   sortable: true),
                F("type",      "Type",      "string", filterable: true, sortable: true, searchable: true),
                F("value",     "Value",     "string", filterable: true, sortable: true, searchable: true),
                F("contactId", "Contact",   "guid",   filterable: true),
            }
        },

        ["MessageTemplate"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_MessageTemplates,
            Fields = new List<EntityFieldDto>
            {
                F("id",       "Id",       "guid",   sortable: true),
                F("name",     "Name",     "string", filterable: true, sortable: true, searchable: true),
                F("body",     "Body",     "string", filterable: true, searchable: true),
                F("type",     "Type",     "string", filterable: true, sortable: true),
            }
        },

        ["MessagingEndpoint"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_MessagingEndpoints,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("endpointType", "Type",         "string", filterable: true, sortable: true, searchable: true),
                F("isActive",     "Is Active",    "boolean",filterable: true, sortable: true),
            }
        },

        ["CommunicationThread"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_CommunicationThreads,
            Fields = new List<EntityFieldDto>
            {
                F("id",          "Id",         "guid",     sortable: true),
                F("subject",     "Subject",    "string",   filterable: true, sortable: true, searchable: true),
                F("status",      "Status",     "string",   filterable: true, sortable: true),
                F("contactId",   "Contact",    "guid",     filterable: true),
                F("creationTime","Created",    "datetime", filterable: true, sortable: true),
            }
        },

        ["LookupList"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_LookupLists,
            Fields = new List<EntityFieldDto>
            {
                F("id",       "Id",       "guid",   sortable: true),
                F("name",     "Name",     "string", filterable: true, sortable: true, searchable: true),
                F("listKey",  "List Key", "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["Asset"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Assets,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("assetType",    "Asset Type",   "string", filterable: true, sortable: true, searchable: true),
                F("url",          "URL",          "string", filterable: true),
                F("creationTime", "Created",      "datetime", filterable: true, sortable: true),
            }
        },

        ["AssetRepo"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Administration_AssetRepos,
            Fields = new List<EntityFieldDto>
            {
                F("id",       "Id",       "guid",   sortable: true),
                F("name",     "Name",     "string", filterable: true, sortable: true, searchable: true),
                F("repoType", "Repo Type","string", filterable: true, sortable: true, searchable: true),
                F("isActive", "Is Active","boolean",filterable: true, sortable: true),
            }
        },

        ["HTMLTemplate"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_HTMLTemplates,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("description",  "Description",  "string", filterable: true, searchable: true),
                F("creationTime", "Created",      "datetime", filterable: true, sortable: true),
            }
        },

        ["AgentTopic"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_AgentTopics,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("name",         "Name",         "string", filterable: true, sortable: true, searchable: true),
                F("description",  "Description",  "string", filterable: true, searchable: true),
                F("isActive",     "Is Active",    "boolean",filterable: true, sortable: true),
            }
        },

        ["AgentTopicVersion"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_AgentTopicVersions,
            Fields = new List<EntityFieldDto>
            {
                F("id",            "Id",             "guid",   sortable: true),
                F("versionNumber", "Version",        "number", filterable: true, sortable: true),
                F("isActive",      "Is Active",      "boolean",filterable: true, sortable: true),
                F("agentTopicId",  "Agent Topic",    "guid",   filterable: true),
                F("creationTime",  "Created",        "datetime",filterable: true, sortable: true),
            }
        },

        ["Prompt"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Prompts,
            Fields = new List<EntityFieldDto>
            {
                F("id",          "Id",          "guid",   sortable: true),
                F("name",        "Name",        "string", filterable: true, sortable: true, searchable: true),
                F("description", "Description", "string", filterable: true, searchable: true),
                F("promptType",  "Type",        "string", filterable: true, sortable: true),
                F("datasetId",   "Dataset",     "guid",   filterable: true),
            }
        },

        ["PanelPrompt"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_PanelPrompts,
            Fields = new List<EntityFieldDto>
            {
                F("id",        "Id",       "guid",   sortable: true),
                F("panelId",   "Panel",    "guid",   filterable: true),
                F("promptId",  "Prompt",   "guid",   filterable: true),
                F("sortOrder", "Order",    "number", filterable: true, sortable: true),
            }
        },

        ["Panel"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Panels,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("title",        "Title",        "string", filterable: true, sortable: true, searchable: true),
                F("subheading",   "Subheading",   "string", filterable: true, searchable: true),
                F("dashboardId",  "Dashboard",    "guid",   filterable: true),
            }
        },

        ["Dashboard"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Dashboards,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("title",        "Title",        "string", filterable: true, sortable: true, searchable: true),
                F("subheading",   "Subheading",   "string", filterable: true, searchable: true),
            }
        },

        ["KnowledgeChunk"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_KnowledgeChunks,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("content",      "Content",      "string", filterable: true, searchable: true),
                F("source",       "Source",       "string", filterable: true, sortable: true, searchable: true),
                F("datasetId",    "Dataset",      "guid",   filterable: true),
                F("creationTime", "Created",      "datetime",filterable: true, sortable: true),
            }
        },

        ["ChatSession"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ChatSessions,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("title",        "Title",        "string", filterable: true, sortable: true, searchable: true),
                F("status",       "Status",       "string", filterable: true, sortable: true),
                F("creationTime", "Created",      "datetime",filterable: true, sortable: true),
            }
        },

        ["ChatMessage"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ChatMessages,
            Fields = new List<EntityFieldDto>
            {
                F("id",            "Id",         "guid",     sortable: true),
                F("chatSessionId", "Session",    "guid",     filterable: true),
                F("role",          "Role",       "string",   filterable: true, sortable: true),
                F("content",       "Content",    "string",   filterable: true, searchable: true),
                F("creationTime",  "Created",    "datetime", filterable: true, sortable: true),
            }
        },

        ["ImportError"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ImportErrors,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",   sortable: true),
                F("importJobId",  "Import Job",   "guid",   filterable: true),
                F("rowNumber",    "Row Number",   "number", filterable: true, sortable: true),
                F("fieldName",    "Field",        "string", filterable: true, sortable: true, searchable: true),
                F("errorMessage", "Error",        "string", filterable: true, searchable: true),
            }
        },

        ["ImportColumnMapping"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_ImportColumnMappings,
            Fields = new List<EntityFieldDto>
            {
                F("id",               "Id",             "guid",   sortable: true),
                F("sourceColumn",     "Source Column",  "string", filterable: true, sortable: true, searchable: true),
                F("targetColumn",     "Target Column",  "string", filterable: true, sortable: true, searchable: true),
                F("importTemplateId", "Import Template","guid",   filterable: true),
            }
        },

        ["TemplateColumnDefinition"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_TemplateColumnDefinitions,
            Fields = new List<EntityFieldDto>
            {
                F("id",               "Id",             "guid",   sortable: true),
                F("columnName",       "Column Name",    "string", filterable: true, sortable: true, searchable: true),
                F("dataType",         "Data Type",      "string", filterable: true, sortable: true),
                F("isRequired",       "Is Required",    "boolean",filterable: true),
                F("importTemplateId", "Import Template","guid",   filterable: true),
            }
        },

        ["TemplateRecordType"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Administration_TemplateRecordTypes,
            Fields = new List<EntityFieldDto>
            {
                F("id",   "Id",   "guid",   sortable: true),
                F("name", "Name", "string", filterable: true, sortable: true, searchable: true),
                F("code", "Code", "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["TextMessage"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_TextMessages,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",     sortable: true),
                F("toNumber",     "To",           "string",   filterable: true, sortable: true, searchable: true),
                F("fromNumber",   "From",         "string",   filterable: true, sortable: true),
                F("body",         "Body",         "string",   filterable: true, searchable: true),
                F("status",       "Status",       "string",   filterable: true, sortable: true),
                F("creationTime", "Created",      "datetime", filterable: true, sortable: true),
            }
        },

        ["TextMessageOutbox"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Administration_TextMessageOutboxes,
            Fields = new List<EntityFieldDto>
            {
                F("id",           "Id",           "guid",     sortable: true),
                F("toNumber",     "To",           "string",   filterable: true, sortable: true, searchable: true),
                F("body",         "Body",         "string",   filterable: true, searchable: true),
                F("status",       "Status",       "string",   filterable: true, sortable: true),
                F("scheduledAt",  "Scheduled At", "datetime", filterable: true, sortable: true),
                F("sentAt",       "Sent At",      "datetime", filterable: true, sortable: true),
            }
        },

        ["PostalCode"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Scheduling_PostalCodes,
            Fields = new List<EntityFieldDto>
            {
                F("id",         "Id",         "guid",   sortable: true),
                F("postalCode", "Postal Code","string", filterable: true, sortable: true, searchable: true),
                F("city",       "City",       "string", filterable: true, sortable: true, searchable: true),
                F("state",      "State",      "string", filterable: true, sortable: true, searchable: true),
                F("county",     "County",     "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["County"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Scheduling_Counties,
            Fields = new List<EntityFieldDto>
            {
                F("id",         "Id",          "guid",   sortable: true),
                F("name",       "Name",        "string", filterable: true, sortable: true, searchable: true),
                F("postalCode", "Postal Code", "string", filterable: true, sortable: true, searchable: true),
                F("state",      "State",       "string", filterable: true, sortable: true, searchable: true),
            }
        },

        ["Store"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Scheduling_Stores,
            Fields = new List<EntityFieldDto>
            {
                F("id",       "Id",       "guid",   sortable: true),
                F("name",     "Name",     "string", filterable: true, sortable: true, searchable: true),
                F("address",  "Address",  "string", filterable: true, sortable: true, searchable: true),
                F("phone",    "Phone",    "string", filterable: true, sortable: true),
                F("email",    "Email",    "string", filterable: true, sortable: true, searchable: true),
                F("countyId", "County",   "guid",   filterable: true),
            }
        },

        ["Appointment"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Administration_Appointments,
            Fields = new List<EntityFieldDto>
            {
                F("id",                   "Id",                    "guid",     sortable: true),
                F("comments",             "Comments",              "string",   filterable: true, searchable: true),
                F("type",                 "Type",                  "number",   filterable: true, sortable: true),
                F("subType",              "Sub Type",              "string",   filterable: true, sortable: true, searchable: true),
                F("result",               "Result",                "string",   filterable: true, sortable: true, searchable: true),
                F("setDtm",               "Set Dtm",               "datetime", filterable: true, sortable: true),
                F("firstContractDtm",     "First Contract Dtm",    "datetime", filterable: true, sortable: true),
                F("firstQuoteDtm",        "First Quote Dtm",       "datetime", filterable: true, sortable: true),
                F("lostDtm",              "Lost Dtm",              "datetime", filterable: true, sortable: true),
                F("cancelDtm",            "Cancel Dtm",            "datetime", filterable: true, sortable: true),
                F("cancelReason",         "Cancel Reason",         "string",   filterable: true, searchable: true),
                F("resultDtm",            "Result Dtm",            "datetime", filterable: true, sortable: true),
                F("confirmedDtm",         "Confirmed Dtm",         "datetime", filterable: true, sortable: true),
                F("externalId",           "External Id",           "string",   filterable: true, sortable: true, searchable: true),
                F("address1",             "Address 1",             "string",   filterable: true, sortable: true, searchable: true),
                F("address2",             "Address 2",             "string",   filterable: true, sortable: true, searchable: true),
                F("city",                 "City",                  "string",   filterable: true, sortable: true, searchable: true),
                F("state",                "State",                 "string",   filterable: true, sortable: true, searchable: true),
                F("postalCode",           "Postal Code",           "string",   filterable: true, sortable: true, searchable: true),
                F("dataSourceSystem",     "Data Source System",    "string",   filterable: true, sortable: true, searchable: true),
                F("customerSortName",     "Customer Sort Name",    "string",   filterable: true, sortable: true, searchable: true),
                F("customerFullName",     "Customer Full Name",    "string",   filterable: true, sortable: true, searchable: true),
                F("county",               "County",                "string",   filterable: true, sortable: true, searchable: true),
                F("country",              "Country",               "string",   filterable: true, sortable: true, searchable: true),
                F("yearHomeBuilt",        "Year Home Built",       "number",   filterable: true, sortable: true),
                F("name",                 "Name",                  "string",   filterable: true, sortable: true, searchable: true),
                F("apppointmentDate",     "Appointment Date",      "datetime", filterable: true, sortable: true),
                F("appointmentTime",      "Appointment Time",      "string",   filterable: true, sortable: true, searchable: true),
                F("duration",             "Duration",              "number",   filterable: true, sortable: true),
                F("computedStartDtm",     "Computed Start Dtm",    "datetime", filterable: true, sortable: true),
                F("computedEndDtm",       "Computed End Dtm",      "datetime", filterable: true, sortable: true),
                F("confirmationComments", "Confirmation Comments", "string",   filterable: true, searchable: true),
                F("confirmedWith",        "Confirmed With",        "string",   filterable: true, sortable: true, searchable: true),
                F("commission1",          "Commission 1",          "number",   filterable: true, sortable: true),
                F("commission2",          "Commission 2",          "number",   filterable: true, sortable: true),
                F("emailCustomer",        "Email Customer",        "boolean",  filterable: true, sortable: true),
                F("emailUser1",           "Email User 1",          "boolean",  filterable: true, sortable: true),
                F("emailUser2",           "Email User 2",          "boolean",  filterable: true, sortable: true),
                F("textCustomer",         "Text Customer",         "boolean",  filterable: true, sortable: true),
                F("emailCustomerSentDtm", "Email Customer Sent Dtm","datetime", filterable: true, sortable: true),
                F("emailSentUser1Dtm",    "Email Sent User 1 Dtm", "datetime", filterable: true, sortable: true),
                F("emailSentUser2Dtm",    "Email Sent User 2 Dtm", "datetime", filterable: true, sortable: true),
                F("textSentCustomerDtm",  "Text Sent Customer Dtm", "datetime", filterable: true, sortable: true),
                F("flagged",              "Flagged",               "boolean",  filterable: true, sortable: true),
                F("flaggedReason",        "Flagged Reason",        "string",   filterable: true, searchable: true),
                F("flaggedDueDtm",        "Flagged Due Dtm",       "datetime", filterable: true, sortable: true),
                F("resultType",           "Result Type",           "number",   filterable: true, sortable: true),
                F("resultSubType",        "Result Sub Type",       "string",   filterable: true, sortable: true, searchable: true),
                F("setterId",             "Setter",                "number",   filterable: true),
                F("assingedToUser1Id",    "Assigned To User 1",    "number",   filterable: true),
                F("assingedToUser2Id",    "Assigned To User 2",    "number",   filterable: true),
                F("contactId",            "Contact",               "guid",     filterable: true),
                F("opportunityId",        "Opportunity",           "guid",     filterable: true),
                F("creationTime",         "Created",               "datetime", filterable: true, sortable: true),
            }
        },

        ["Opportunity"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Opportunities,
            Fields = new List<EntityFieldDto>
            {
                F("id",                  "Id",                    "guid",     sortable: true),
                F("name",                "Name",                  "string",   filterable: true, sortable: true, searchable: true),
                F("comments",            "Comments",              "string",   filterable: true, searchable: true),
                F("takenOnDtm",          "Taken On",              "datetime", filterable: true, sortable: true),
                F("status",              "Status",                "string",   filterable: true, sortable: true, searchable: true),
                F("lastContactDtm",      "Last Contact",          "datetime", filterable: true, sortable: true),
                F("firstAppointmentDtm", "First Appointment",     "datetime", filterable: true, sortable: true),
                F("firstQuoteDtm",       "First Quote",           "datetime", filterable: true, sortable: true),
                F("firstContractDtm",    "First Contract",        "datetime", filterable: true, sortable: true),
                F("canceledDtm",         "Canceled",              "datetime", filterable: true, sortable: true),
                F("followUpDtm",         "Follow Up",             "datetime", filterable: true, sortable: true),
                F("rehash",              "Rehash",                "boolean",  filterable: true, sortable: true),
                F("lost",                "Lost",                  "boolean",  filterable: true, sortable: true),
                F("channel",             "Channel",               "string",   filterable: true, sortable: true, searchable: true),
                F("interest1",           "Interest 1",            "string",   filterable: true, sortable: true, searchable: true),
                F("interest2",           "Interest 2",            "string",   filterable: true, sortable: true, searchable: true),
                F("interest3",           "Interest 3",            "string",   filterable: true, sortable: true, searchable: true),
                F("interest4",           "Interest 4",            "string",   filterable: true, sortable: true, searchable: true),
                F("interest5",           "Interest 5",            "string",   filterable: true, sortable: true, searchable: true),
                F("quantity1",           "Quantity 1",            "number",   filterable: true, sortable: true),
                F("quantity2",           "Quantity 2",            "number",   filterable: true, sortable: true),
                F("quantity3",           "Quantity 3",            "number",   filterable: true, sortable: true),
                F("quantity4",           "Quantity 4",            "number",   filterable: true, sortable: true),
                F("quantity5",           "Quantity 5",            "number",   filterable: true, sortable: true),
                F("utmCampaign",         "UTM Campaign",          "string",   filterable: true, sortable: true, searchable: true),
                F("utmSource",           "UTM Source",            "string",   filterable: true, sortable: true, searchable: true),
                F("utmMedium",           "UTM Medium",            "string",   filterable: true, sortable: true, searchable: true),
                F("externalId",          "External Id",           "string",   filterable: true, sortable: true, searchable: true),
                F("lostReason",          "Lost Reason",           "string",   filterable: true, sortable: true, searchable: true),
                F("productCategory1Id",  "Product Category 1",    "number",   filterable: true),
                F("productCategory2Id",  "Product Category 2",    "number",   filterable: true),
                F("productCategory3Id",  "Product Category 3",    "number",   filterable: true),
                F("productCategory4Id",  "Product Category 4",    "number",   filterable: true),
                F("productCategory5Id",  "Product Category 5",    "number",   filterable: true),
                F("takerId",             "Taker",                 "number",   filterable: true),
                F("opportunitySourceId", "Opportunity Source",    "guid",     filterable: true),
                F("ownerId",             "Owner",                 "number",   filterable: true),
                F("contactId",           "Contact",               "guid",     filterable: true),
                F("creationTime",        "Created",               "datetime", filterable: true, sortable: true),
                F("lastModificationTime", "Last Modified",        "datetime", filterable: true, sortable: true),
            }
        },

        ["OpportunitySource"] = new EntityRegistration
        {
            RequiredPermission = AppPermissions.Pages_Administration_OpportunitySources,
            Fields = new List<EntityFieldDto>
            {
                F("id",        "Id",         "guid",     sortable: true),
                F("name",      "Name",       "string",   filterable: true, sortable: true, searchable: true),
                F("category",  "Category",   "string",   filterable: true, sortable: true, searchable: true),
                F("startDtm",  "Start Dtm",  "datetime", filterable: true, sortable: true, uiHint: "date", format: "MM-dd-yyyy"),
                F("endDtm",    "End Dtm",    "datetime", filterable: true, sortable: true, uiHint: "date", format: "MM-dd-yyyy"),
            }
        },
    };

    public static bool TryGetRegistration(string entityName, out EntityRegistration registration)
    {
        return _registry.TryGetValue(entityName, out registration);
    }

    public static IEnumerable<string> GetAllEntityNames() => _registry.Keys;

    /// <summary>
    /// Convenience factory for EntityFieldDto with common defaults.
    /// </summary>
    private static EntityFieldDto F(
        string name,
        string displayName,
        string dataType,
        bool filterable = false,
        bool sortable = false,
        bool searchable = false,
        string uiHint = null,
        string format = null)
    {
        var normalizedDataType = dataType?.ToLowerInvariant();

        return new EntityFieldDto
        {
            Name = name,
            DisplayName = displayName,
            DataType = dataType,
            UiHint = uiHint ?? normalizedDataType switch
            {
                "datetime" => "datetime",
                "number" => "number",
                _ => null,
            },
            Format = format,
            IsFilterable = filterable,
            IsSortable = sortable,
            IsSearchable = searchable && dataType == "string",
        };
    }

    private static EntityFieldDto CF(string name, string displayName)
    {
        return new EntityFieldDto
        {
            Name = name,
            DisplayName = displayName,
            DataType = "collection",
            IsFilterable = true,
            IsSortable = false,
            IsSearchable = true,
            Collection = new EntityCollectionFieldDto(),
        };
    }

    private static EntityCollectionRegistration ContactInformationCollection(
        string fieldName,
        string discriminatorValue)
    {
        return new EntityCollectionRegistration
        {
            FieldName = fieldName,
            RequiredPermission = AppPermissions.Pages_ContactInformations,
            NavigationProperty = "ContactInformations",
            TableName = "ContactInformations",
            ForeignKeyColumn = "ContactId",
            DiscriminatorColumn = "Type",
            DiscriminatorValue = discriminatorValue,
        };
    }
}
