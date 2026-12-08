using vectorapp.crm.Dtos;
using vectorapp.crm;
using vectorapp.Product.Dtos;
using vectorapp.Product;
using vectorapp.crm.Dtos;
using vectorapp.Chat.Dtos;
using vectorapp.Configuration.Dtos;
using vectorapp.Configuration;
using vectorapp.Dynamic;
using vectorapp.Dynamic.Dtos;
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;
using Abp.Application.Editions;
using Abp.Application.Features;
using Abp.Auditing;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.DynamicEntityProperties;
using Abp.EntityHistory;
using Abp.Extensions;
using Abp.Localization;
using Abp.Notifications;
using Abp.Organizations;
using Abp.UI.Inputs;
using Abp.Webhooks;
using AutoMapper;
using vectorapp.Auditing.Dto;
using vectorapp.Authorization.Accounts.Dto;
using vectorapp.Authorization.Delegation;
using vectorapp.Authorization.Permissions.Dto;
using vectorapp.Authorization.Roles;
using vectorapp.Authorization.Roles.Dto;
using vectorapp.Authorization.Users;
using vectorapp.Authorization.Users.Delegation.Dto;
using vectorapp.Authorization.Users.Dto;
using vectorapp.Authorization.Users.Importing.Dto;
using vectorapp.Authorization.Users.Profile.Dto;
using vectorapp.Chat;
using vectorapp.Chat.Dto;
using vectorapp.Common.Dto;
using vectorapp.DynamicEntityProperties.Dto;
using vectorapp.Editions;
using vectorapp.Editions.Dto;
using vectorapp.EntityChanges;
using vectorapp.EntityChanges.Dto;
using vectorapp.Localization.Dto;
using vectorapp.MultiTenancy;
using vectorapp.MultiTenancy.Dto;
using vectorapp.MultiTenancy.HostDashboard.Dto;
using vectorapp.MultiTenancy.Payments;
using vectorapp.MultiTenancy.Payments.Dto;
using vectorapp.Notifications.Dto;
using vectorapp.Organizations.Dto;
using vectorapp.Sessions.Dto;
using vectorapp.WebHooks.Dto;
using vectorapp.Views.Dtos;
using vectorapp.crm;

namespace vectorapp;

internal static class CustomDtoMapper
{
    public static void CreateMappings(IMapperConfigurationExpression configuration)
    {
            configuration.CreateMap<CreateOrEditContactAttachmentDto, ContactAttachment>().ReverseMap();
            configuration.CreateMap<ContactAttachmentDto, ContactAttachment>().ReverseMap();
            configuration.CreateMap<CreateOrEditGroupMemberDto, GroupMember>().ReverseMap();
            configuration.CreateMap<GroupMemberDto, GroupMember>().ReverseMap();
            configuration.CreateMap<CreateGroupForLookupInput, Group>();
            configuration.CreateMap<CreateOrEditGroupDto, Group>().ReverseMap();
            configuration.CreateMap<GroupDto, Group>().ReverseMap();
            configuration.CreateMap<CreateOrEditCampaignActionDto, CampaignAction>().ReverseMap();
            configuration.CreateMap<CampaignActionDto, CampaignAction>().ReverseMap();
            configuration.CreateMap<CreateHTMLTemplateForLookupInput, HTMLTemplate>();
            configuration.CreateMap<CreateMessageTemplateForLookupInput, MessageTemplate>();
            configuration.CreateMap<CreateOrEditCampaignSubscriberDto, CampaignSubscriber>().ReverseMap();
            configuration.CreateMap<CampaignSubscriberDto, CampaignSubscriber>().ReverseMap();
            configuration.CreateMap<CreateOrEditCampaignAudienceDto, CampaignAudience>().ReverseMap();
            configuration.CreateMap<CampaignAudienceDto, CampaignAudience>().ReverseMap();
            configuration.CreateMap<CreateCampaignForLookupInput, Campaign>();
            configuration.CreateMap<CreateOrEditCampaignDto, Campaign>().ReverseMap();
            configuration.CreateMap<CampaignDto, Campaign>().ReverseMap();
            configuration.CreateMap<CreateOrEditAppointmentDto, Appointment>().ReverseMap();
            configuration.CreateMap<AppointmentDto, Appointment>().ReverseMap();
            configuration.CreateMap<CreateContactForLookupInput, Contact>();
            configuration.CreateMap<CreateOpportunityForLookupInput, Opportunity>();
            configuration.CreateMap<CreateOrEditOpportunityDto, Opportunity>().ReverseMap();
            configuration.CreateMap<OpportunityDto, Opportunity>().ReverseMap();
            configuration.CreateMap<CreateProductCategoryForLookupInput, ProductCategory>();
            configuration.CreateMap<CreateProductCategoryForLookupInput, ProductCategory>();
            configuration.CreateMap<CreateProductCategoryForLookupInput, ProductCategory>();
            configuration.CreateMap<CreateProductCategoryForLookupInput, ProductCategory>();
            configuration.CreateMap<CreateProductCategoryForLookupInput, ProductCategory>();
            configuration.CreateMap<CreateOpportunitySourceForLookupInput, OpportunitySource>();
            configuration.CreateMap<CreateOrEditOpportunitySourceDto, OpportunitySource>().ReverseMap();
            configuration.CreateMap<OpportunitySourceDto, OpportunitySource>().ReverseMap();
            configuration.CreateMap<CreateOrEditProductCategoryDto, ProductCategory>().ReverseMap();
            configuration.CreateMap<ProductCategoryDto, ProductCategory>().ReverseMap();
            configuration.CreateMap<CreateOrEditAssetRepoDto, AssetRepo>().ReverseMap();
            configuration.CreateMap<AssetRepoDto, AssetRepo>().ReverseMap();
            configuration.CreateMap<CreateOrEditTemplateRecordTypeDto, TemplateRecordType>().ReverseMap();
            configuration.CreateMap<TemplateRecordTypeDto, TemplateRecordType>().ReverseMap();
            configuration.CreateMap<CreateOrEditTextMessageOutboxDto, TextMessageOutbox>().ReverseMap();
            configuration.CreateMap<TextMessageOutboxDto, TextMessageOutbox>().ReverseMap();
        configuration.CreateMap<CreateOrEditExportJobExecutionDto, ExportJobExecution>().ReverseMap();
        configuration.CreateMap<ExportJobExecutionDto, ExportJobExecution>().ReverseMap();
        configuration.CreateMap<CreateOrEditTextMessageDto, TextMessage>().ReverseMap();
        configuration.CreateMap<TextMessageDto, TextMessage>().ReverseMap();
        configuration.CreateMap<CreateOrEditCommunicationThreadDto, CommunicationThread>().ReverseMap();
        configuration.CreateMap<CommunicationThreadDto, CommunicationThread>().ReverseMap();
        configuration.CreateMap<CreateOrEditMessagingEndpointDto, MessagingEndpoint>().ReverseMap();
        configuration.CreateMap<MessagingEndpointDto, MessagingEndpoint>().ReverseMap();
        configuration.CreateMap<CreateOrEditLookupListDto, LookupList>().ReverseMap();
        configuration.CreateMap<LookupListDto, LookupList>().ReverseMap();
        configuration.CreateMap<CreateOrEditAssetDto, Asset>().ReverseMap();
        configuration.CreateMap<AssetDto, Asset>().ReverseMap();
        configuration.CreateMap<CreateOrEditMessageTemplateDto, MessageTemplate>().ReverseMap();
        configuration.CreateMap<MessageTemplateDto, MessageTemplate>().ReverseMap();
        configuration.CreateMap<CreateOrEditContactInformationDto, ContactInformation>().ReverseMap();
        configuration.CreateMap<ContactInformationDto, ContactInformation>().ReverseMap();
        configuration.CreateMap<CreateOrEditContactDto, Contact>().ReverseMap();
        configuration.CreateMap<ContactDto, Contact>().ReverseMap();
        configuration.CreateMap<CreateOrEditHTMLTemplateDto, HTMLTemplate>().ReverseMap();
        configuration.CreateMap<HTMLTemplateDto, HTMLTemplate>().ReverseMap();
        configuration.CreateMap<CreateOrEditAgentTopicVersionDto, AgentTopicVersion>().ReverseMap();
        configuration.CreateMap<AgentTopicVersionDto, AgentTopicVersion>().ReverseMap();
        configuration.CreateMap<CreateOrEditAgentTopicDto, AgentTopic>().ReverseMap();
        configuration.CreateMap<AgentTopicDto, AgentTopic>().ReverseMap();
        configuration.CreateMap<CreateOrEditEmailQueueDto, EmailQueue>().ReverseMap();
        configuration.CreateMap<EmailQueueDto, EmailQueue>().ReverseMap();
        configuration.CreateMap<CreateOrEditEmailTemplateDto, EmailTemplate>().ReverseMap();
        configuration.CreateMap<EmailTemplateDto, EmailTemplate>().ReverseMap();
        configuration.CreateMap<CreateOrEditExportJobDto, ExportJob>().ReverseMap();
        configuration.CreateMap<ExportJobDto, ExportJob>().ReverseMap();
        configuration.CreateMap<CreateOrEditConnectionDto, Connection>().ReverseMap();
        configuration.CreateMap<ConnectionDto, Connection>().ReverseMap();
        configuration.CreateMap<CreateOrEditKnowledgeChunkDto, KnowledgeChunk>().ReverseMap();
        configuration.CreateMap<KnowledgeChunkDto, KnowledgeChunk>().ReverseMap();
        configuration.CreateMap<CreateOrEditChatMessageDto, ChatMessage>().ReverseMap();
        configuration.CreateMap<ChatMessageDto, ChatMessage>().ReverseMap();
        configuration.CreateMap<CreateOrEditChatSessionDto, ChatSession>().ReverseMap();
        configuration.CreateMap<ChatSessionDto, ChatSession>().ReverseMap();
        configuration.CreateMap<CreateOrEditImportErrorDto, ImportError>().ReverseMap();
        configuration.CreateMap<ImportErrorDto, ImportError>().ReverseMap();
        configuration.CreateMap<CreateOrEditImportColumnMappingDto, ImportColumnMapping>().ReverseMap();
        configuration.CreateMap<ImportColumnMappingDto, ImportColumnMapping>().ReverseMap();
        configuration.CreateMap<CreateOrEditImportJobDto, ImportJob>().ReverseMap();
        configuration.CreateMap<ImportJobDto, ImportJob>().ReverseMap();
        configuration.CreateMap<CreateOrEditTemplateColumnDefinitionDto, TemplateColumnDefinition>().ReverseMap();
        configuration.CreateMap<TemplateColumnDefinitionDto, TemplateColumnDefinition>().ReverseMap();
        configuration.CreateMap<CreateOrEditImportTemplateDto, ImportTemplate>().ReverseMap();
        configuration.CreateMap<ImportTemplateDto, ImportTemplate>().ReverseMap();
        configuration.CreateMap<CreateOrEditPanelPromptDto, PanelPrompt>().ReverseMap();
        configuration.CreateMap<PanelPromptDto, PanelPrompt>().ReverseMap();
        configuration.CreateMap<CreateOrEditPromptDto, Prompt>().ReverseMap();
        configuration.CreateMap<PromptDto, Prompt>().ReverseMap();
        configuration.CreateMap<CreateOrEditPanelDto, Panel>().ReverseMap();
        configuration.CreateMap<PanelDto, Panel>().ReverseMap();
        configuration.CreateMap<CreateOrEditDashboardDto, MyDashboard>().ReverseMap();
        configuration.CreateMap<DashboardDto, MyDashboard>().ReverseMap();
        configuration.CreateMap<CreateOrEditDatasetDto, Dataset>().ReverseMap();
        configuration.CreateMap<DatasetDto, Dataset>().ReverseMap();

        // Scheduling mappings
        configuration.CreateMap<CreateOrEditPostalCodeDto, PostalCode>().ReverseMap();
        configuration.CreateMap<PostalCodeDto, PostalCode>().ReverseMap();
        configuration.CreateMap<CreateOrEditCountyDto, County>().ReverseMap();
        configuration.CreateMap<CountyDto, County>().ReverseMap();
        configuration.CreateMap<CreateOrEditStoreDto, Store>().ReverseMap();
        configuration.CreateMap<StoreDto, Store>().ReverseMap();

        // Saved views mappings
        configuration.CreateMap<SaveEntityViewDto, EntityView>().ReverseMap();
        configuration.CreateMap<EntityViewDto, EntityView>().ReverseMap();

        // Dynamic entity field override mappings
        configuration.CreateMap<CreateOrEditEntityFieldOverrideDto, EntityFieldOverride>().ReverseMap();
        configuration.CreateMap<EntityFieldOverrideDto, EntityFieldOverride>().ReverseMap();

        //Inputs
        configuration.CreateMap<CheckboxInputType, FeatureInputTypeDto>();
        configuration.CreateMap<SingleLineStringInputType, FeatureInputTypeDto>();
        configuration.CreateMap<ComboboxInputType, FeatureInputTypeDto>();
        configuration.CreateMap<IInputType, FeatureInputTypeDto>()
            .Include<CheckboxInputType, FeatureInputTypeDto>()
            .Include<SingleLineStringInputType, FeatureInputTypeDto>()
            .Include<ComboboxInputType, FeatureInputTypeDto>();
        configuration.CreateMap<StaticLocalizableComboboxItemSource, LocalizableComboboxItemSourceDto>();
        configuration.CreateMap<ILocalizableComboboxItemSource, LocalizableComboboxItemSourceDto>()
            .Include<StaticLocalizableComboboxItemSource, LocalizableComboboxItemSourceDto>();
        configuration.CreateMap<LocalizableComboboxItem, LocalizableComboboxItemDto>();
        configuration.CreateMap<ILocalizableComboboxItem, LocalizableComboboxItemDto>()
            .Include<LocalizableComboboxItem, LocalizableComboboxItemDto>();

        //Chat
        configuration.CreateMap<ChatMessage, ChatMessageDto>();
        configuration.CreateMap<ChatMessage, ChatMessageExportDto>();

        //Feature
        configuration.CreateMap<FlatFeatureSelectDto, Feature>().ReverseMap();
        configuration.CreateMap<Feature, FlatFeatureDto>();

        //Role
        configuration.CreateMap<RoleEditDto, Role>().ReverseMap();
        configuration.CreateMap<Role, RoleListDto>();
        configuration.CreateMap<UserRole, UserListRoleDto>();

        //Edition
        configuration.CreateMap<EditionEditDto, SubscribableEdition>().ReverseMap();
        configuration.CreateMap<EditionCreateDto, SubscribableEdition>();
        configuration.CreateMap<EditionSelectDto, SubscribableEdition>().ReverseMap();
        configuration.CreateMap<SubscribableEdition, EditionInfoDto>();

        configuration.CreateMap<Edition, EditionInfoDto>().Include<SubscribableEdition, EditionInfoDto>();

        configuration.CreateMap<SubscribableEdition, EditionListDto>();
        configuration.CreateMap<Edition, EditionEditDto>();
        configuration.CreateMap<Edition, SubscribableEdition>();
        configuration.CreateMap<Edition, EditionSelectDto>();

        //Payment
        configuration.CreateMap<SubscriptionPaymentDto, SubscriptionPayment>()
            .ReverseMap()
            .ForMember(dto => dto.TotalAmount, options => options.MapFrom(e => e.GetTotalAmount()));
        configuration.CreateMap<SubscriptionPaymentProductDto, SubscriptionPaymentProduct>().ReverseMap();
        configuration.CreateMap<SubscriptionPaymentListDto, SubscriptionPayment>().ReverseMap();
        configuration.CreateMap<SubscriptionPayment, SubscriptionPaymentInfoDto>();

        //Permission
        configuration.CreateMap<Permission, FlatPermissionDto>();
        configuration.CreateMap<Permission, FlatPermissionWithLevelDto>();

        //Language
        configuration.CreateMap<ApplicationLanguage, ApplicationLanguageEditDto>();
        configuration.CreateMap<ApplicationLanguage, ApplicationLanguageListDto>();
        configuration.CreateMap<NotificationDefinition, NotificationSubscriptionWithDisplayNameDto>();
        configuration.CreateMap<ApplicationLanguage, ApplicationLanguageEditDto>()
            .ForMember(ldto => ldto.IsEnabled, options => options.MapFrom(l => !l.IsDisabled));

        //Tenant
        configuration.CreateMap<Tenant, RecentTenant>();
        configuration.CreateMap<Tenant, TenantLoginInfoDto>();
        configuration.CreateMap<Tenant, TenantListDto>();
        configuration.CreateMap<TenantEditDto, Tenant>().ReverseMap();
        configuration.CreateMap<CurrentTenantInfoDto, Tenant>().ReverseMap();

        //User
        configuration.CreateMap<User, UserEditDto>()
            .ForMember(dto => dto.Password, options => options.Ignore())
            .ReverseMap()
            .ForMember(user => user.Password, options => options.Ignore());
        configuration.CreateMap<User, UserLoginInfoDto>();
        configuration.CreateMap<User, UserListDto>();
        configuration.CreateMap<User, ChatUserDto>();
        configuration.CreateMap<User, OrganizationUnitUserListDto>();
        configuration.CreateMap<Role, OrganizationUnitRoleListDto>();
        configuration.CreateMap<CurrentUserProfileEditDto, User>().ReverseMap();
        configuration.CreateMap<UserLoginAttemptDto, UserLoginAttempt>().ReverseMap();
        configuration.CreateMap<ImportUserDto, User>().ForMember(x => x.Roles, options => options.Ignore());
        configuration.CreateMap<User, FindUsersOutputDto>();
        configuration.CreateMap<User, FindOrganizationUnitUsersOutputDto>();

        //AuditLog
        configuration.CreateMap<AuditLog, AuditLogListDto>();

        //EntityChanges
        configuration.CreateMap<EntityChange, EntityChangeListDto>();
        configuration.CreateMap<EntityChange, EntityAndPropertyChangeListDto>();
        configuration.CreateMap<EntityPropertyChange, EntityPropertyChangeDto>();
        configuration.CreateMap<EntityChangePropertyAndUser, EntityChangeListDto>();

        //OrganizationUnit
        configuration.CreateMap<OrganizationUnit, OrganizationUnitDto>();

        //Webhooks
        configuration.CreateMap<WebhookSubscription, GetAllSubscriptionsOutput>();
        configuration.CreateMap<WebhookSendAttempt, GetAllSendAttemptsOutput>()
            .ForMember(webhookSendAttemptListDto => webhookSendAttemptListDto.WebhookName,
                options => options.MapFrom(l => l.WebhookEvent.WebhookName))
            .ForMember(webhookSendAttemptListDto => webhookSendAttemptListDto.Data,
                options => options.MapFrom(l => l.WebhookEvent.Data));

        configuration.CreateMap<WebhookSendAttempt, GetAllSendAttemptsOfWebhookEventOutput>();

        configuration.CreateMap<DynamicProperty, DynamicPropertyDto>().ReverseMap();
        configuration.CreateMap<DynamicPropertyValue, DynamicPropertyValueDto>().ReverseMap();
        configuration.CreateMap<DynamicEntityProperty, DynamicEntityPropertyDto>()
            .ForMember(dto => dto.DynamicPropertyName,
                options => options.MapFrom(entity =>
                    entity.DynamicProperty.DisplayName.IsNullOrEmpty()
                        ? entity.DynamicProperty.PropertyName
                        : entity.DynamicProperty.DisplayName));
        configuration.CreateMap<DynamicEntityPropertyDto, DynamicEntityProperty>();

        configuration.CreateMap<DynamicEntityPropertyValue, DynamicEntityPropertyValueDto>().ReverseMap();

        //User Delegations
        configuration.CreateMap<CreateUserDelegationDto, UserDelegation>();

        /* ADD YOUR OWN CUSTOM AUTOMAPPER MAPPINGS HERE */
    }
}