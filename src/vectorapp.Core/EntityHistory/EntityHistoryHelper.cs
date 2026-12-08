using vectorapp.crm;
using vectorapp.Configuration;
using System;
using System.Linq;
using Abp.Organizations;
using vectorapp.Authorization.Roles;
using vectorapp.MultiTenancy;

namespace vectorapp.EntityHistory;

public static class EntityHistoryHelper
{
    public const string EntityHistoryConfigurationName = "EntityHistory";

    public static readonly System.Type[] HostSideTrackedTypes =
    {
            typeof(ContactAttachment),
            typeof(CampaignAction),
            typeof(CampaignSubscriber),
            typeof(Campaign),
            typeof(Appointment),
            typeof(Opportunity),
            typeof(OpportunitySource),
            typeof(MessagingEndpoint),
            typeof(LookupList),
            typeof(MessageTemplate),
            typeof(ContactInformation),
            typeof(Contact),
            typeof(HTMLTemplate),
            typeof(AgentTopicVersion),
            typeof(AgentTopic),
            typeof(EmailTemplate),
            typeof(ImportJob),
            typeof(TemplateColumnDefinition),
            typeof(Dataset),
            typeof(OrganizationUnit), typeof(Role), typeof(Tenant)
        };

    public static readonly System.Type[] TenantSideTrackedTypes =
    {
            typeof(ContactAttachment),
            typeof(CampaignAction),
            typeof(CampaignSubscriber),
            typeof(Campaign),
            typeof(Appointment),
            typeof(Opportunity),
            typeof(OpportunitySource),
            typeof(MessagingEndpoint),
            typeof(LookupList),
            typeof(MessageTemplate),
            typeof(ContactInformation),
            typeof(Contact),
            typeof(HTMLTemplate),
            typeof(AgentTopicVersion),
            typeof(AgentTopic),
            typeof(EmailTemplate),
            typeof(ImportJob),
            typeof(TemplateColumnDefinition),
            typeof(Dataset),
            typeof(OrganizationUnit), typeof(Role)
        };

    public static readonly System.Type[] TrackedTypes =
        HostSideTrackedTypes
            .Concat(TenantSideTrackedTypes)
            .GroupBy(type => type.FullName)
            .Select(types => types.First())
            .ToArray();
}