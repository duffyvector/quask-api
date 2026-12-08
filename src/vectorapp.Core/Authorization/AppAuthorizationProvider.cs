using Abp.Authorization;
using Abp.Configuration.Startup;
using Abp.Localization;
using Abp.MultiTenancy;

namespace vectorapp.Authorization;

/// <summary>
/// Application's authorization provider.
/// Defines permissions for the application.
/// See <see cref="AppPermissions"/> for all permission names.
/// </summary>
public class AppAuthorizationProvider : AuthorizationProvider
{
    private readonly bool _isMultiTenancyEnabled;

    public AppAuthorizationProvider(bool isMultiTenancyEnabled)
    {
        _isMultiTenancyEnabled = isMultiTenancyEnabled;
    }

    public AppAuthorizationProvider(IMultiTenancyConfig multiTenancyConfig)
    {
        _isMultiTenancyEnabled = multiTenancyConfig.IsEnabled;
    }

    public override void SetPermissions(IPermissionDefinitionContext context)
    {
        //COMMON PERMISSIONS (FOR BOTH OF TENANTS AND HOST)

        var pages = context.GetPermissionOrNull(AppPermissions.Pages) ?? context.CreatePermission(AppPermissions.Pages, L("Pages"));

            var opportunities = pages.CreateChildPermission(AppPermissions.Pages_Opportunities, L("Opportunities"));
            opportunities.CreateChildPermission(AppPermissions.Pages_Opportunities_Create, L("CreateNewOpportunity"));
            opportunities.CreateChildPermission(AppPermissions.Pages_Opportunities_Edit, L("EditOpportunity"));
            opportunities.CreateChildPermission(AppPermissions.Pages_Opportunities_Delete, L("DeleteOpportunity"));
            opportunities.CreateChildPermission(AppPermissions.Pages_Opportunities_ManageViews, L("ManageViewsOpportunity"));

        var exportJobExecutions = pages.CreateChildPermission(AppPermissions.Pages_ExportJobExecutions, L("ExportJobExecutions"));
        exportJobExecutions.CreateChildPermission(AppPermissions.Pages_ExportJobExecutions_Create, L("CreateNewExportJobExecution"));
        exportJobExecutions.CreateChildPermission(AppPermissions.Pages_ExportJobExecutions_Edit, L("EditExportJobExecution"));
        exportJobExecutions.CreateChildPermission(AppPermissions.Pages_ExportJobExecutions_Delete, L("DeleteExportJobExecution"));

        var textMessages = pages.CreateChildPermission(AppPermissions.Pages_TextMessages, L("TextMessages"));
        textMessages.CreateChildPermission(AppPermissions.Pages_TextMessages_Create, L("CreateNewTextMessage"));
        textMessages.CreateChildPermission(AppPermissions.Pages_TextMessages_Edit, L("EditTextMessage"));
        textMessages.CreateChildPermission(AppPermissions.Pages_TextMessages_Delete, L("DeleteTextMessage"));

        var communicationThreads = pages.CreateChildPermission(AppPermissions.Pages_CommunicationThreads, L("CommunicationThreads"));
        communicationThreads.CreateChildPermission(AppPermissions.Pages_CommunicationThreads_Create, L("CreateNewCommunicationThread"));
        communicationThreads.CreateChildPermission(AppPermissions.Pages_CommunicationThreads_Edit, L("EditCommunicationThread"));
        communicationThreads.CreateChildPermission(AppPermissions.Pages_CommunicationThreads_Delete, L("DeleteCommunicationThread"));

        var messagingEndpoints = pages.CreateChildPermission(AppPermissions.Pages_MessagingEndpoints, L("MessagingEndpoints"));
        messagingEndpoints.CreateChildPermission(AppPermissions.Pages_MessagingEndpoints_Create, L("CreateNewMessagingEndpoint"));
        messagingEndpoints.CreateChildPermission(AppPermissions.Pages_MessagingEndpoints_Edit, L("EditMessagingEndpoint"));
        messagingEndpoints.CreateChildPermission(AppPermissions.Pages_MessagingEndpoints_Delete, L("DeleteMessagingEndpoint"));

        var entityFieldOverrides = pages.CreateChildPermission(AppPermissions.Pages_Administration_EntityFieldOverrides, L("EntityFieldOverrides"));
        entityFieldOverrides.CreateChildPermission(AppPermissions.Pages_Administration_EntityFieldOverrides_Create, L("CreateNewEntityFieldOverride"));
        entityFieldOverrides.CreateChildPermission(AppPermissions.Pages_Administration_EntityFieldOverrides_Edit, L("EditEntityFieldOverride"));
        entityFieldOverrides.CreateChildPermission(AppPermissions.Pages_Administration_EntityFieldOverrides_Delete, L("DeleteEntityFieldOverride"));

        var lookupLists = pages.CreateChildPermission(AppPermissions.Pages_LookupLists, L("LookupLists"));
        lookupLists.CreateChildPermission(AppPermissions.Pages_LookupLists_Create, L("CreateNewLookupList"));
        lookupLists.CreateChildPermission(AppPermissions.Pages_LookupLists_Edit, L("EditLookupList"));
        lookupLists.CreateChildPermission(AppPermissions.Pages_LookupLists_Delete, L("DeleteLookupList"));

        var assets = pages.CreateChildPermission(AppPermissions.Pages_Assets, L("Assets"));
        assets.CreateChildPermission(AppPermissions.Pages_Assets_Create, L("CreateNewAsset"));
        assets.CreateChildPermission(AppPermissions.Pages_Assets_Edit, L("EditAsset"));
        assets.CreateChildPermission(AppPermissions.Pages_Assets_Delete, L("DeleteAsset"));

        var messageTemplates = pages.CreateChildPermission(AppPermissions.Pages_MessageTemplates, L("MessageTemplates"));
        messageTemplates.CreateChildPermission(AppPermissions.Pages_MessageTemplates_Create, L("CreateNewMessageTemplate"));
        messageTemplates.CreateChildPermission(AppPermissions.Pages_MessageTemplates_Edit, L("EditMessageTemplate"));
        messageTemplates.CreateChildPermission(AppPermissions.Pages_MessageTemplates_Delete, L("DeleteMessageTemplate"));

        var contactInformations = pages.CreateChildPermission(AppPermissions.Pages_ContactInformations, L("ContactInformations"));
        contactInformations.CreateChildPermission(AppPermissions.Pages_ContactInformations_Create, L("CreateNewContactInformation"));
        contactInformations.CreateChildPermission(AppPermissions.Pages_ContactInformations_Edit, L("EditContactInformation"));
        contactInformations.CreateChildPermission(AppPermissions.Pages_ContactInformations_Delete, L("DeleteContactInformation"));

        var contacts = pages.CreateChildPermission(AppPermissions.Pages_Contacts, L("Contacts"));
        contacts.CreateChildPermission(AppPermissions.Pages_Contacts_Create, L("CreateNewContact"));
        contacts.CreateChildPermission(AppPermissions.Pages_Contacts_Edit, L("EditContact"));
        contacts.CreateChildPermission(AppPermissions.Pages_Contacts_Delete, L("DeleteContact"));
        contacts.CreateChildPermission(AppPermissions.Pages_Contacts_ManageViews, L("ManageViewsContact"));

        var htmlTemplates = pages.CreateChildPermission(AppPermissions.Pages_HTMLTemplates, L("HTMLTemplates"));
        htmlTemplates.CreateChildPermission(AppPermissions.Pages_HTMLTemplates_Create, L("CreateNewHTMLTemplate"));
        htmlTemplates.CreateChildPermission(AppPermissions.Pages_HTMLTemplates_Edit, L("EditHTMLTemplate"));
        htmlTemplates.CreateChildPermission(AppPermissions.Pages_HTMLTemplates_Delete, L("DeleteHTMLTemplate"));

        var agentTopicVersions = pages.CreateChildPermission(AppPermissions.Pages_AgentTopicVersions, L("AgentTopicVersions"));
        agentTopicVersions.CreateChildPermission(AppPermissions.Pages_AgentTopicVersions_Create, L("CreateNewAgentTopicVersion"));
        agentTopicVersions.CreateChildPermission(AppPermissions.Pages_AgentTopicVersions_Edit, L("EditAgentTopicVersion"));
        agentTopicVersions.CreateChildPermission(AppPermissions.Pages_AgentTopicVersions_Delete, L("DeleteAgentTopicVersion"));

        var agentTopics = pages.CreateChildPermission(AppPermissions.Pages_AgentTopics, L("AgentTopics"));
        agentTopics.CreateChildPermission(AppPermissions.Pages_AgentTopics_Create, L("CreateNewAgentTopic"));
        agentTopics.CreateChildPermission(AppPermissions.Pages_AgentTopics_Edit, L("EditAgentTopic"));
        agentTopics.CreateChildPermission(AppPermissions.Pages_AgentTopics_Delete, L("DeleteAgentTopic"));

        var emailQueues = pages.CreateChildPermission(AppPermissions.Pages_EmailQueues, L("EmailQueues"));
        emailQueues.CreateChildPermission(AppPermissions.Pages_EmailQueues_Create, L("CreateNewEmailQueue"));
        emailQueues.CreateChildPermission(AppPermissions.Pages_EmailQueues_Edit, L("EditEmailQueue"));
        emailQueues.CreateChildPermission(AppPermissions.Pages_EmailQueues_Delete, L("DeleteEmailQueue"));

        var emailTemplates = pages.CreateChildPermission(AppPermissions.Pages_EmailTemplates, L("EmailTemplates"));
        emailTemplates.CreateChildPermission(AppPermissions.Pages_EmailTemplates_Create, L("CreateNewEmailTemplate"));
        emailTemplates.CreateChildPermission(AppPermissions.Pages_EmailTemplates_Edit, L("EditEmailTemplate"));
        emailTemplates.CreateChildPermission(AppPermissions.Pages_EmailTemplates_Delete, L("DeleteEmailTemplate"));

        var exportJobs = pages.CreateChildPermission(AppPermissions.Pages_ExportJobs, L("ExportJobs"));
        exportJobs.CreateChildPermission(AppPermissions.Pages_ExportJobs_Create, L("CreateNewExportJob"));
        exportJobs.CreateChildPermission(AppPermissions.Pages_ExportJobs_Edit, L("EditExportJob"));
        exportJobs.CreateChildPermission(AppPermissions.Pages_ExportJobs_Delete, L("DeleteExportJob"));

        var connections = pages.CreateChildPermission(AppPermissions.Pages_Connections, L("Connections"));
        connections.CreateChildPermission(AppPermissions.Pages_Connections_Create, L("CreateNewConnection"));
        connections.CreateChildPermission(AppPermissions.Pages_Connections_Edit, L("EditConnection"));
        connections.CreateChildPermission(AppPermissions.Pages_Connections_Delete, L("DeleteConnection"));

        var knowledgeChunks = pages.CreateChildPermission(AppPermissions.Pages_KnowledgeChunks, L("KnowledgeChunks"));
        knowledgeChunks.CreateChildPermission(AppPermissions.Pages_KnowledgeChunks_Create, L("CreateNewKnowledgeChunk"));
        knowledgeChunks.CreateChildPermission(AppPermissions.Pages_KnowledgeChunks_Edit, L("EditKnowledgeChunk"));
        knowledgeChunks.CreateChildPermission(AppPermissions.Pages_KnowledgeChunks_Delete, L("DeleteKnowledgeChunk"));

        var chatSessions = pages.CreateChildPermission(AppPermissions.Pages_ChatSessions, L("ChatSessions"));
        chatSessions.CreateChildPermission(AppPermissions.Pages_ChatSessions_Create, L("CreateNewChatSession"));
        chatSessions.CreateChildPermission(AppPermissions.Pages_ChatSessions_Edit, L("EditChatSession"));
        chatSessions.CreateChildPermission(AppPermissions.Pages_ChatSessions_Delete, L("DeleteChatSession"));

        var chatMessages = pages.CreateChildPermission(AppPermissions.Pages_ChatMessages, L("ChatMessages"));
        chatMessages.CreateChildPermission(AppPermissions.Pages_ChatMessages_Create, L("CreateNewChatMessage"));
        chatMessages.CreateChildPermission(AppPermissions.Pages_ChatMessages_Edit, L("EditChatMessage"));
        chatMessages.CreateChildPermission(AppPermissions.Pages_ChatMessages_Delete, L("DeleteChatMessage"));

        var importErrors = pages.CreateChildPermission(AppPermissions.Pages_ImportErrors, L("ImportErrors"));
        importErrors.CreateChildPermission(AppPermissions.Pages_ImportErrors_Create, L("CreateNewImportError"));
        importErrors.CreateChildPermission(AppPermissions.Pages_ImportErrors_Edit, L("EditImportError"));
        importErrors.CreateChildPermission(AppPermissions.Pages_ImportErrors_Delete, L("DeleteImportError"));

        var importColumnMappings = pages.CreateChildPermission(AppPermissions.Pages_ImportColumnMappings, L("ImportColumnMappings"));
        importColumnMappings.CreateChildPermission(AppPermissions.Pages_ImportColumnMappings_Create, L("CreateNewImportColumnMapping"));
        importColumnMappings.CreateChildPermission(AppPermissions.Pages_ImportColumnMappings_Edit, L("EditImportColumnMapping"));
        importColumnMappings.CreateChildPermission(AppPermissions.Pages_ImportColumnMappings_Delete, L("DeleteImportColumnMapping"));

        var importJobs = pages.CreateChildPermission(AppPermissions.Pages_ImportJobs, L("ImportJobs"));
        importJobs.CreateChildPermission(AppPermissions.Pages_ImportJobs_Create, L("CreateNewImportJob"));
        importJobs.CreateChildPermission(AppPermissions.Pages_ImportJobs_Edit, L("EditImportJob"));
        importJobs.CreateChildPermission(AppPermissions.Pages_ImportJobs_Delete, L("DeleteImportJob"));

        var templateColumnDefinitions = pages.CreateChildPermission(AppPermissions.Pages_TemplateColumnDefinitions, L("TemplateColumnDefinitions"));
        templateColumnDefinitions.CreateChildPermission(AppPermissions.Pages_TemplateColumnDefinitions_Create, L("CreateNewTemplateColumnDefinition"));
        templateColumnDefinitions.CreateChildPermission(AppPermissions.Pages_TemplateColumnDefinitions_Edit, L("EditTemplateColumnDefinition"));
        templateColumnDefinitions.CreateChildPermission(AppPermissions.Pages_TemplateColumnDefinitions_Delete, L("DeleteTemplateColumnDefinition"));

        var importTemplates = pages.CreateChildPermission(AppPermissions.Pages_ImportTemplates, L("ImportTemplates"));
        importTemplates.CreateChildPermission(AppPermissions.Pages_ImportTemplates_Create, L("CreateNewImportTemplate"));
        importTemplates.CreateChildPermission(AppPermissions.Pages_ImportTemplates_Edit, L("EditImportTemplate"));
        importTemplates.CreateChildPermission(AppPermissions.Pages_ImportTemplates_Delete, L("DeleteImportTemplate"));

        var panelPrompts = pages.CreateChildPermission(AppPermissions.Pages_PanelPrompts, L("PanelPrompts"));
        panelPrompts.CreateChildPermission(AppPermissions.Pages_PanelPrompts_Create, L("CreateNewPanelPrompt"));
        panelPrompts.CreateChildPermission(AppPermissions.Pages_PanelPrompts_Edit, L("EditPanelPrompt"));
        panelPrompts.CreateChildPermission(AppPermissions.Pages_PanelPrompts_Delete, L("DeletePanelPrompt"));

        var prompts = pages.CreateChildPermission(AppPermissions.Pages_Prompts, L("Prompts"));
        prompts.CreateChildPermission(AppPermissions.Pages_Prompts_Create, L("CreateNewPrompt"));
        prompts.CreateChildPermission(AppPermissions.Pages_Prompts_Edit, L("EditPrompt"));
        prompts.CreateChildPermission(AppPermissions.Pages_Prompts_Delete, L("DeletePrompt"));

        var panels = pages.CreateChildPermission(AppPermissions.Pages_Panels, L("Panels"));
        panels.CreateChildPermission(AppPermissions.Pages_Panels_Create, L("CreateNewPanel"));
        panels.CreateChildPermission(AppPermissions.Pages_Panels_Edit, L("EditPanel"));
        panels.CreateChildPermission(AppPermissions.Pages_Panels_Delete, L("DeletePanel"));

        var dashboards = pages.CreateChildPermission(AppPermissions.Pages_Dashboards, L("Dashboards"));
        dashboards.CreateChildPermission(AppPermissions.Pages_Dashboards_Create, L("CreateNewDashboard"));
        dashboards.CreateChildPermission(AppPermissions.Pages_Dashboards_Edit, L("EditDashboard"));
        dashboards.CreateChildPermission(AppPermissions.Pages_Dashboards_Delete, L("DeleteDashboard"));

        var datasets = pages.CreateChildPermission(AppPermissions.Pages_Datasets, L("Datasets"));
        datasets.CreateChildPermission(AppPermissions.Pages_Datasets_Create, L("CreateNewDataset"));
        datasets.CreateChildPermission(AppPermissions.Pages_Datasets_Edit, L("EditDataset"));
        datasets.CreateChildPermission(AppPermissions.Pages_Datasets_Delete, L("DeleteDataset"));

        pages.CreateChildPermission(AppPermissions.Pages_DemoUiComponents, L("DemoUiComponents"));

        var administration = pages.CreateChildPermission(AppPermissions.Pages_Administration, L("Administration"));

            var contactAttachments = administration.CreateChildPermission(AppPermissions.Pages_Administration_ContactAttachments, L("ContactAttachments"));
            contactAttachments.CreateChildPermission(AppPermissions.Pages_Administration_ContactAttachments_Create, L("CreateNewContactAttachment"));
            contactAttachments.CreateChildPermission(AppPermissions.Pages_Administration_ContactAttachments_Edit, L("EditContactAttachment"));
            contactAttachments.CreateChildPermission(AppPermissions.Pages_Administration_ContactAttachments_Delete, L("DeleteContactAttachment"));



            var campaignActions = administration.CreateChildPermission(AppPermissions.Pages_Administration_CampaignActions, L("CampaignActions"));
            campaignActions.CreateChildPermission(AppPermissions.Pages_Administration_CampaignActions_Create, L("CreateNewCampaignAction"));
            campaignActions.CreateChildPermission(AppPermissions.Pages_Administration_CampaignActions_Edit, L("EditCampaignAction"));
            campaignActions.CreateChildPermission(AppPermissions.Pages_Administration_CampaignActions_Delete, L("DeleteCampaignAction"));



            var groupMembers = administration.CreateChildPermission(AppPermissions.Pages_Administration_GroupMembers, L("GroupMembers"), multiTenancySides: MultiTenancySides.Tenant);
            groupMembers.CreateChildPermission(AppPermissions.Pages_Administration_GroupMembers_Create, L("CreateNewGroupMember"), multiTenancySides: MultiTenancySides.Tenant);
            groupMembers.CreateChildPermission(AppPermissions.Pages_Administration_GroupMembers_Edit, L("EditGroupMember"), multiTenancySides: MultiTenancySides.Tenant);
            groupMembers.CreateChildPermission(AppPermissions.Pages_Administration_GroupMembers_Delete, L("DeleteGroupMember"), multiTenancySides: MultiTenancySides.Tenant);

            var groups = administration.CreateChildPermission(AppPermissions.Pages_Administration_Groups, L("Groups"));
            groups.CreateChildPermission(AppPermissions.Pages_Administration_Groups_Create, L("CreateNewGroup"));
            groups.CreateChildPermission(AppPermissions.Pages_Administration_Groups_Edit, L("EditGroup"));
            groups.CreateChildPermission(AppPermissions.Pages_Administration_Groups_Delete, L("DeleteGroup"));

            var campaignSubscribers = administration.CreateChildPermission(AppPermissions.Pages_Administration_CampaignSubscribers, L("CampaignSubscribers"));
            campaignSubscribers.CreateChildPermission(AppPermissions.Pages_Administration_CampaignSubscribers_Create, L("CreateNewCampaignSubscriber"));
            campaignSubscribers.CreateChildPermission(AppPermissions.Pages_Administration_CampaignSubscribers_Edit, L("EditCampaignSubscriber"));
            campaignSubscribers.CreateChildPermission(AppPermissions.Pages_Administration_CampaignSubscribers_Delete, L("DeleteCampaignSubscriber"));

            var campaignAudiences = administration.CreateChildPermission(AppPermissions.Pages_Administration_CampaignAudiences, L("CampaignAudiences"));
            campaignAudiences.CreateChildPermission(AppPermissions.Pages_Administration_CampaignAudiences_Create, L("CreateNewCampaignAudience"));
            campaignAudiences.CreateChildPermission(AppPermissions.Pages_Administration_CampaignAudiences_Edit, L("EditCampaignAudience"));
            campaignAudiences.CreateChildPermission(AppPermissions.Pages_Administration_CampaignAudiences_Delete, L("DeleteCampaignAudience"));

            var campaigns = administration.CreateChildPermission(AppPermissions.Pages_Administration_Campaigns, L("Campaigns"));
            campaigns.CreateChildPermission(AppPermissions.Pages_Administration_Campaigns_Create, L("CreateNewCampaign"));
            campaigns.CreateChildPermission(AppPermissions.Pages_Administration_Campaigns_Edit, L("EditCampaign"));
            campaigns.CreateChildPermission(AppPermissions.Pages_Administration_Campaigns_Delete, L("DeleteCampaign"));

            var appointments = administration.CreateChildPermission(AppPermissions.Pages_Administration_Appointments, L("Appointments"));
            appointments.CreateChildPermission(AppPermissions.Pages_Administration_Appointments_Create, L("CreateNewAppointment"));
            appointments.CreateChildPermission(AppPermissions.Pages_Administration_Appointments_Edit, L("EditAppointment"));
            appointments.CreateChildPermission(AppPermissions.Pages_Administration_Appointments_Delete, L("DeleteAppointment"));

            var opportunitySources = administration.CreateChildPermission(AppPermissions.Pages_Administration_OpportunitySources, L("OpportunitySources"));
            opportunitySources.CreateChildPermission(AppPermissions.Pages_Administration_OpportunitySources_Create, L("CreateNewOpportunitySource"));
            opportunitySources.CreateChildPermission(AppPermissions.Pages_Administration_OpportunitySources_Edit, L("EditOpportunitySource"));
            opportunitySources.CreateChildPermission(AppPermissions.Pages_Administration_OpportunitySources_Delete, L("DeleteOpportunitySource"));
            opportunitySources.CreateChildPermission(AppPermissions.Pages_Administration_OpportunitySources_ManageViews, L("ManageViewOpportunitySource"));

            var productCategories = administration.CreateChildPermission(AppPermissions.Pages_Administration_ProductCategories, L("ProductCategories"));
            productCategories.CreateChildPermission(AppPermissions.Pages_Administration_ProductCategories_Create, L("CreateNewProductCategory"));
            productCategories.CreateChildPermission(AppPermissions.Pages_Administration_ProductCategories_Edit, L("EditProductCategory"));
            productCategories.CreateChildPermission(AppPermissions.Pages_Administration_ProductCategories_Delete, L("DeleteProductCategory"));

            var assetRepos = administration.CreateChildPermission(AppPermissions.Pages_Administration_AssetRepos, L("AssetRepos"));
            assetRepos.CreateChildPermission(AppPermissions.Pages_Administration_AssetRepos_Create, L("CreateNewAssetRepo"));
            assetRepos.CreateChildPermission(AppPermissions.Pages_Administration_AssetRepos_Edit, L("EditAssetRepo"));
            assetRepos.CreateChildPermission(AppPermissions.Pages_Administration_AssetRepos_Delete, L("DeleteAssetRepo"));

            var templateRecordTypes = administration.CreateChildPermission(AppPermissions.Pages_Administration_TemplateRecordTypes, L("TemplateRecordTypes"));
            templateRecordTypes.CreateChildPermission(AppPermissions.Pages_Administration_TemplateRecordTypes_Create, L("CreateNewTemplateRecordType"));
            templateRecordTypes.CreateChildPermission(AppPermissions.Pages_Administration_TemplateRecordTypes_Edit, L("EditTemplateRecordType"));
            templateRecordTypes.CreateChildPermission(AppPermissions.Pages_Administration_TemplateRecordTypes_Delete, L("DeleteTemplateRecordType"));

            var textMessageOutboxes = administration.CreateChildPermission(AppPermissions.Pages_Administration_TextMessageOutboxes, L("TextMessageOutboxes"));
            textMessageOutboxes.CreateChildPermission(AppPermissions.Pages_Administration_TextMessageOutboxes_Create, L("CreateNewTextMessageOutbox"));
            textMessageOutboxes.CreateChildPermission(AppPermissions.Pages_Administration_TextMessageOutboxes_Edit, L("EditTextMessageOutbox"));
            textMessageOutboxes.CreateChildPermission(AppPermissions.Pages_Administration_TextMessageOutboxes_Delete, L("DeleteTextMessageOutbox"));

        var roles = administration.CreateChildPermission(AppPermissions.Pages_Administration_Roles, L("Roles"));
        roles.CreateChildPermission(AppPermissions.Pages_Administration_Roles_Create, L("CreatingNewRole"));
        roles.CreateChildPermission(AppPermissions.Pages_Administration_Roles_Edit, L("EditingRole"));
        roles.CreateChildPermission(AppPermissions.Pages_Administration_Roles_Delete, L("DeletingRole"));

        var users = administration.CreateChildPermission(AppPermissions.Pages_Administration_Users, L("Users"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_Create, L("CreatingNewUser"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_Edit, L("EditingUser"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_Delete, L("DeletingUser"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_ChangePermissions, L("ChangingPermissions"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_Impersonation, L("LoginForUsers"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_Unlock, L("Unlock"));
        users.CreateChildPermission(AppPermissions.Pages_Administration_Users_ChangeProfilePicture, L("UpdateUsersProfilePicture"));

        var languages = administration.CreateChildPermission(AppPermissions.Pages_Administration_Languages, L("Languages"));
        languages.CreateChildPermission(AppPermissions.Pages_Administration_Languages_Create, L("CreatingNewLanguage"), multiTenancySides: _isMultiTenancyEnabled ? MultiTenancySides.Host : MultiTenancySides.Tenant);
        languages.CreateChildPermission(AppPermissions.Pages_Administration_Languages_Edit, L("EditingLanguage"), multiTenancySides: _isMultiTenancyEnabled ? MultiTenancySides.Host : MultiTenancySides.Tenant);
        languages.CreateChildPermission(AppPermissions.Pages_Administration_Languages_Delete, L("DeletingLanguages"), multiTenancySides: _isMultiTenancyEnabled ? MultiTenancySides.Host : MultiTenancySides.Tenant);
        languages.CreateChildPermission(AppPermissions.Pages_Administration_Languages_ChangeTexts, L("ChangingTexts"));
        languages.CreateChildPermission(AppPermissions.Pages_Administration_Languages_ChangeDefaultLanguage, L("ChangeDefaultLanguage"));

        administration.CreateChildPermission(AppPermissions.Pages_Administration_AuditLogs, L("AuditLogs"));

        var organizationUnits = administration.CreateChildPermission(AppPermissions.Pages_Administration_OrganizationUnits, L("OrganizationUnits"));
        organizationUnits.CreateChildPermission(AppPermissions.Pages_Administration_OrganizationUnits_ManageOrganizationTree, L("ManagingOrganizationTree"));
        organizationUnits.CreateChildPermission(AppPermissions.Pages_Administration_OrganizationUnits_ManageMembers, L("ManagingMembers"));
        organizationUnits.CreateChildPermission(AppPermissions.Pages_Administration_OrganizationUnits_ManageRoles, L("ManagingRoles"));

        administration.CreateChildPermission(AppPermissions.Pages_Administration_UiCustomization, L("VisualSettings"));

        var webhooks = administration.CreateChildPermission(AppPermissions.Pages_Administration_WebhookSubscription, L("Webhooks"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_WebhookSubscription_Create, L("CreatingWebhooks"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_WebhookSubscription_Edit, L("EditingWebhooks"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_WebhookSubscription_ChangeActivity, L("ChangingWebhookActivity"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_WebhookSubscription_Detail, L("DetailingSubscription"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_Webhook_ListSendAttempts, L("ListingSendAttempts"));
        webhooks.CreateChildPermission(AppPermissions.Pages_Administration_Webhook_ResendWebhook, L("ResendingWebhook"));

        var dynamicProperties = administration.CreateChildPermission(AppPermissions.Pages_Administration_DynamicProperties, L("DynamicProperties"));
        dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicProperties_Create, L("CreatingDynamicProperties"));
        dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicProperties_Edit, L("EditingDynamicProperties"));
        dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicProperties_Delete, L("DeletingDynamicProperties"));

        var dynamicPropertyValues = dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicPropertyValue, L("DynamicPropertyValue"));
        dynamicPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicPropertyValue_Create, L("CreatingDynamicPropertyValue"));
        dynamicPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicPropertyValue_Edit, L("EditingDynamicPropertyValue"));
        dynamicPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicPropertyValue_Delete, L("DeletingDynamicPropertyValue"));

        var dynamicEntityProperties = dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityProperties, L("DynamicEntityProperties"));
        dynamicEntityProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityProperties_Create, L("CreatingDynamicEntityProperties"));
        dynamicEntityProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityProperties_Edit, L("EditingDynamicEntityProperties"));
        dynamicEntityProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityProperties_Delete, L("DeletingDynamicEntityProperties"));

        var dynamicEntityPropertyValues = dynamicProperties.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityPropertyValue, L("EntityDynamicPropertyValue"));
        dynamicEntityPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityPropertyValue_Create, L("CreatingDynamicEntityPropertyValue"));
        dynamicEntityPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityPropertyValue_Edit, L("EditingDynamicEntityPropertyValue"));
        dynamicEntityPropertyValues.CreateChildPermission(AppPermissions.Pages_Administration_DynamicEntityPropertyValue_Delete, L("DeletingDynamicEntityPropertyValue"));

        var massNotification = administration.CreateChildPermission(AppPermissions.Pages_Administration_MassNotification, L("MassNotifications"));
        massNotification.CreateChildPermission(AppPermissions.Pages_Administration_MassNotification_Create, L("MassNotificationCreate"));

        administration.CreateChildPermission(AppPermissions.Pages_Administration_EntityChanges_FullHistory, L("EntityChanges_FullHistory"));

        //TENANT-SPECIFIC PERMISSIONS

        pages.CreateChildPermission(AppPermissions.Pages_Tenant_Dashboard, L("Dashboard"), multiTenancySides: MultiTenancySides.Tenant);

        administration.CreateChildPermission(AppPermissions.Pages_Administration_Tenant_Settings, L("Settings"), multiTenancySides: MultiTenancySides.Tenant);
        administration.CreateChildPermission(AppPermissions.Pages_Administration_Tenant_SubscriptionManagement, L("Subscription"), multiTenancySides: MultiTenancySides.Tenant);

        //HOST-SPECIFIC PERMISSIONS

        var editions = pages.CreateChildPermission(AppPermissions.Pages_Editions, L("Editions"), multiTenancySides: MultiTenancySides.Host);
        editions.CreateChildPermission(AppPermissions.Pages_Editions_Create, L("CreatingNewEdition"), multiTenancySides: MultiTenancySides.Host);
        editions.CreateChildPermission(AppPermissions.Pages_Editions_Edit, L("EditingEdition"), multiTenancySides: MultiTenancySides.Host);
        editions.CreateChildPermission(AppPermissions.Pages_Editions_Delete, L("DeletingEdition"), multiTenancySides: MultiTenancySides.Host);
        editions.CreateChildPermission(AppPermissions.Pages_Editions_MoveTenantsToAnotherEdition, L("MoveTenantsToAnotherEdition"), multiTenancySides: MultiTenancySides.Host);

        var tenants = pages.CreateChildPermission(AppPermissions.Pages_Tenants, L("Tenants"), multiTenancySides: MultiTenancySides.Host);
        tenants.CreateChildPermission(AppPermissions.Pages_Tenants_Create, L("CreatingNewTenant"), multiTenancySides: MultiTenancySides.Host);
        tenants.CreateChildPermission(AppPermissions.Pages_Tenants_Edit, L("EditingTenant"), multiTenancySides: MultiTenancySides.Host);
        tenants.CreateChildPermission(AppPermissions.Pages_Tenants_ChangeFeatures, L("ChangingFeatures"), multiTenancySides: MultiTenancySides.Host);
        tenants.CreateChildPermission(AppPermissions.Pages_Tenants_Delete, L("DeletingTenant"), multiTenancySides: MultiTenancySides.Host);
        tenants.CreateChildPermission(AppPermissions.Pages_Tenants_Impersonation, L("LoginForTenants"), multiTenancySides: MultiTenancySides.Host);

        administration.CreateChildPermission(AppPermissions.Pages_Administration_Host_Settings, L("Settings"), multiTenancySides: MultiTenancySides.Host);

        var maintenance = administration.CreateChildPermission(AppPermissions.Pages_Administration_Host_Maintenance, L("Maintenance"), multiTenancySides: _isMultiTenancyEnabled ? MultiTenancySides.Host : MultiTenancySides.Tenant);
        maintenance.CreateChildPermission(AppPermissions.Pages_Administration_NewVersion_Create, L("SendNewVersionNotification"));

        administration.CreateChildPermission(AppPermissions.Pages_Administration_HangfireDashboard, L("HangfireDashboard"), multiTenancySides: _isMultiTenancyEnabled ? MultiTenancySides.Host : MultiTenancySides.Tenant);
        administration.CreateChildPermission(AppPermissions.Pages_Administration_Host_Dashboard, L("Dashboard"), multiTenancySides: MultiTenancySides.Host);
    }

    private static ILocalizableString L(string name)
    {
        return new LocalizableString(name, vectorappConsts.LocalizationSourceName);
    }
}