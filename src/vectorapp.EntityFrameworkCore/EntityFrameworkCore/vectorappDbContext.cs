using vectorapp.crm;
using vectorapp.Product;
using vectorapp.Configuration;
using Abp.Json;
using Abp.OpenIddict.Applications;
using Abp.OpenIddict.Authorizations;
using Abp.OpenIddict.EntityFrameworkCore;
using Abp.OpenIddict.Scopes;
using Abp.OpenIddict.Tokens;
using Abp.Zero.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using vectorapp.Authorization.Delegation;
using vectorapp.Authorization.Roles;
using vectorapp.Authorization.Users;
using vectorapp.Chat;
using vectorapp.Editions;
using vectorapp.ExtraProperties;
using vectorapp.Dynamic;
using vectorapp.MultiTenancy;
using vectorapp.MultiTenancy.Accounting;
using vectorapp.MultiTenancy.Payments;
using vectorapp.Scheduling;
using vectorapp.Storage;

namespace vectorapp.EntityFrameworkCore;

public class vectorappDbContext : AbpZeroDbContext<Tenant, Role, User, vectorappDbContext>, IOpenIddictDbContext
{
        public virtual DbSet<ContactAttachment> ContactAttachments { get; set; }

        public virtual DbSet<GroupMember> GroupMembers { get; set; }

        public virtual DbSet<Group> Groups { get; set; }

        public virtual DbSet<CampaignAction> CampaignActions { get; set; }

        public virtual DbSet<CampaignSubscriber> CampaignSubscribers { get; set; }

        public virtual DbSet<CampaignAudience> CampaignAudiences { get; set; }

        public virtual DbSet<Campaign> Campaigns { get; set; }

        public virtual DbSet<Appointment> Appointments { get; set; }

        public virtual DbSet<Opportunity> Opportunities { get; set; }

        public virtual DbSet<OpportunitySource> OpportunitySources { get; set; }

        public virtual DbSet<ProductCategory> ProductCategories { get; set; }

        public virtual DbSet<AssetRepo> AssetRepos { get; set; }

        public virtual DbSet<TemplateRecordType> TemplateRecordTypes { get; set; }

        public virtual DbSet<TextMessageOutbox> TextMessageOutboxes { get; set; }

    public virtual DbSet<ExportJobExecution> ExportJobExecutions { get; set; }

    public virtual DbSet<TextMessage> TextMessages { get; set; }

    public virtual DbSet<CommunicationThread> CommunicationThreads { get; set; }

    public virtual DbSet<MessagingEndpoint> MessagingEndpoints { get; set; }

    public virtual DbSet<LookupList> LookupLists { get; set; }

    public virtual DbSet<Asset> Assets { get; set; }

    public virtual DbSet<MessageTemplate> MessageTemplates { get; set; }

    public virtual DbSet<ContactInformation> ContactInformations { get; set; }

    public virtual DbSet<Contact> Contacts { get; set; }

    public virtual DbSet<RecentItem> RecentItems { get; set; }

    public virtual DbSet<HTMLTemplate> HTMLTemplates { get; set; }

    public virtual DbSet<AgentTopicVersion> AgentTopicVersions { get; set; }

    public virtual DbSet<AgentTopic> AgentTopics { get; set; }

    public virtual DbSet<EmailQueue> EmailQueues { get; set; }

    public virtual DbSet<EmailTemplate> EmailTemplates { get; set; }

    public virtual DbSet<ExportJob> ExportJobs { get; set; }

    public virtual DbSet<Connection> Connections { get; set; }

    public virtual DbSet<KnowledgeChunk> KnowledgeChunks { get; set; }

    public virtual DbSet<WebCrawlJob> WebCrawlJobs { get; set; }

    public virtual DbSet<WebCrawlPageAudit> WebCrawlPageAudits { get; set; }

    public virtual DbSet<ChatSession> ChatSessions { get; set; }

    public virtual DbSet<ImportError> ImportErrors { get; set; }

    public virtual DbSet<ImportColumnMapping> ImportColumnMappings { get; set; }

    public virtual DbSet<ImportJob> ImportJobs { get; set; }

    public virtual DbSet<TemplateColumnDefinition> TemplateColumnDefinitions { get; set; }

    public virtual DbSet<ImportTemplate> ImportTemplates { get; set; }

    public virtual DbSet<PanelPrompt> PanelPrompts { get; set; }

    public virtual DbSet<Prompt> Prompts { get; set; }

    public virtual DbSet<Panel> Panels { get; set; }

    public virtual DbSet<MyDashboard> Dashboards { get; set; }

    public virtual DbSet<Dataset> Datasets { get; set; }

    public virtual DbSet<DatasetRole> DatasetRoles { get; set; }

    public virtual DbSet<DashboardRole> DashboardRoles { get; set; }

    /* Define an IDbSet for each entity of the application */

    public virtual DbSet<OpenIddictApplication> Applications { get; }

    public virtual DbSet<OpenIddictAuthorization> Authorizations { get; }

    public virtual DbSet<OpenIddictScope> Scopes { get; }

    public virtual DbSet<OpenIddictToken> Tokens { get; }

    public virtual DbSet<BinaryObject> BinaryObjects { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<SubscribableEdition> SubscribableEditions { get; set; }

    public virtual DbSet<SubscriptionPayment> SubscriptionPayments { get; set; }

    public virtual DbSet<SubscriptionPaymentProduct> SubscriptionPaymentProducts { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<UserDelegation> UserDelegations { get; set; }

    public virtual DbSet<RecentPassword> RecentPasswords { get; set; }

    // Scheduling entities
    public virtual DbSet<County> Counties { get; set; }

    public virtual DbSet<Store> Stores { get; set; }

    // Saved Views
    public virtual DbSet<EntityView> EntityViews { get; set; }

    // Dynamic schema overrides
    public virtual DbSet<EntityFieldOverride> EntityFieldOverrides { get; set; }

    public vectorappDbContext(DbContextOptions<vectorappDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations including ConnectionEntityConfiguration
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(vectorappDbContext).Assembly);

       
           
           
           
           
           
           
           
           
           
           
           
           
           
            modelBuilder.Entity<ContactAttachment>(c =>
            {
                c.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<GroupMember>(g =>
            {
                g.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<Group>(g =>
            {
                g.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<CampaignAction>(c =>
            {
                c.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<CampaignSubscriber>(c =>
            {
                c.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<CampaignAudience>(c =>
            {
                c.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<Campaign>(c =>
            {
                c.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<Appointment>(a =>
            {
                a.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<Opportunity>(o =>
            {
                o.HasIndex(e => new { e.TenantId });
                o.Property(e => e.Status)
                    .HasComputedColumnSql(
                        "CASE " +
                        "WHEN [FirstContractDtm] IS NOT NULL THEN N'Sold' " +
                        "WHEN [CanceledDtm] IS NOT NULL THEN N'Reschedule' " +
                        "WHEN [Lost] = 1 THEN N'Lost' " +
                        "WHEN [Rehash] = 1 THEN N'Rehash' " +
                        "WHEN [FirstQuoteDtm] IS NOT NULL THEN N'Demoed, Not Sold' " +
                        "WHEN [FirstAppointmentDtm] IS NOT NULL THEN N'Scheduled' " +
                        "ELSE N'New' END",
                        stored: true);
            });
 modelBuilder.Entity<OpportunitySource>(o =>
            {
                o.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<ProductCategory>(p =>
            {
                p.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<AssetRepo>(a =>
            {
                a.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<TemplateRecordType>(t =>
            {
                t.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<TextMessageOutbox>(t =>
            {
                t.HasIndex(e => new { e.TenantId });
            });
 modelBuilder.Entity<ExportJobExecution>(x =>
        {
            x.HasIndex(e => new { e.TenantId });
        });
        modelBuilder.Entity<TextMessage>(t =>
               {
                   t.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<CommunicationThread>(c =>
               {
                   c.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<MessagingEndpoint>(m =>
               {
                   m.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<LookupList>(l =>
               {
                   l.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<Asset>(a =>
               {
                   a.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<MessageTemplate>(m =>
               {
                   m.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<ContactInformation>(c =>
               {
                   c.HasIndex(e => new { e.TenantId });
                    c.HasIndex(e => new { e.TenantId, e.NormalizedValue });

                    c.Property(e => e.NormalizedValue)
                        .HasComputedColumnSql(
                            "CASE " +
                            "WHEN [Value] IS NULL OR LTRIM(RTRIM([Value])) = N'' THEN NULL " +
                            "WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 10 THEN " +
                            "N'+1' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') " +
                            "WHEN LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'')) = 11 " +
                            "AND LEFT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N''), 1) = N'1' THEN " +
                            "N'+' + REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM([Value])), N' ', N''), N'(', N''), N')', N''), N'-', N''), N'.', N''), N'+', N''), N'/', N''), N'\\', N'') " +
                            "ELSE NULL END",
                            stored: true);

                   c.HasOne(e => e.ContactFk)
                       .WithMany(e => e.ContactInformations)
                       .HasForeignKey(e => e.ContactId);
               });
        modelBuilder.Entity<Contact>(c =>
               {
                   c.HasIndex(e => new { e.TenantId });

                    c.Property(e => e.CustomerType)
                        .HasComputedColumnSql(
                            "CASE " +
                            "WHEN [FirstContractDtm] IS NOT NULL THEN N'Customer' " +
                            "WHEN [FirstApptSetDtm] IS NOT NULL THEN N'Qualified Lead' " +
                            "ELSE N'Lead' END",
                            stored: true);

                    c.Property(e => e.FullName)
                        .HasComputedColumnSql(
                            "CASE " +
                            "WHEN [Commercial] = 1 THEN " +
                            "COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM([FirstName])), N''), NULLIF(LTRIM(RTRIM([LastName])), N''), NULLIF(LTRIM(RTRIM([SecondaryFirstName])), N''), NULLIF(LTRIM(RTRIM([SecondaryLastName])), N'')))), N''), N'') " +
                            "ELSE " +
                            "COALESCE(NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ', NULLIF(LTRIM(RTRIM([FirstName])), N''), NULLIF(LTRIM(RTRIM([LastName])), N''), NULLIF(LTRIM(RTRIM([SecondaryFirstName])), N''), NULLIF(LTRIM(RTRIM([SecondaryLastName])), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') " +
                            "END",
                            stored: true);

                     c.Property(e => e.SortName)
                         .HasComputedColumnSql(
                             "CASE " +
                             "WHEN [Commercial] = 1 THEN " +
                             "COALESCE(NULLIF(LTRIM(RTRIM([CompanyName])), N''), NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), N'') " +
                             "ELSE " +
                             "COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(COALESCE(NULLIF(LTRIM(RTRIM([LastName])), N''), N''), CASE WHEN NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL THEN N', ' ELSE N'' END, COALESCE(NULLIF(LTRIM(RTRIM([FirstName])), N''), N'')))), N''), NULLIF(LTRIM(RTRIM([CompanyName])), N''), N'') " +
                             "END",
                             stored: true);
               });
        modelBuilder.Entity<RecentItem>(r =>
               {
                   r.HasIndex(e => new { e.TenantId, e.UserId, e.EntityType, e.LastOpenedUtc });
                   r.HasIndex(e => new { e.TenantId, e.UserId, e.EntityType, e.EntityId }).IsUnique();
               });
        modelBuilder.Entity<HTMLTemplate>(h =>
               {
                   h.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<AgentTopicVersion>(a =>
               {
                   a.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<AgentTopic>(a =>
               {
                   a.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<EmailQueue>(x =>
               {
                   x.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<EmailTemplate>(x =>
               {
                   x.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<ExportJob>(x =>
               {
                   x.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<Connection>(c =>
               {
                   c.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<KnowledgeChunk>(k =>
               {
                   k.Property(x => x.EmbeddingVector)
                    .HasColumnType("VECTOR(1536)")
                    .HasConversion(new VectorConverter());
                   k.HasIndex(e => new { e.TenantId });
               });

        modelBuilder.Entity<WebCrawlJob>(w =>
        {
            w.HasKey(e => e.Id);
            w.HasIndex(e => new { e.TenantId, e.DatasetId });
            w.HasIndex(e => e.Status);
            w.HasIndex(e => e.CreationTime);
            w.HasMany(e => e.PageAudits)
                .WithOne(p => p.WebCrawlJob)
                .HasForeignKey(p => p.WebCrawlJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WebCrawlPageAudit>(p =>
        {
            p.HasKey(e => e.Id);
            p.HasIndex(e => new { e.TenantId, e.WebCrawlJobId });
            p.HasIndex(e => e.IsSuccessful);
        });

        modelBuilder.Entity<ChatSession>(c =>
               {
                   c.HasIndex(e => new { e.TenantId });
                   c.HasIndex(e => e.ContactId);
                   c.Property(e => e.AppointmentNotes).HasMaxLength(1000);
                   c.Property(e => e.AppointmentStatus).HasMaxLength(50);
                   c.HasOne(e => e.ContactFk)
                       .WithMany()
                       .HasForeignKey(e => e.ContactId)
                       .OnDelete(DeleteBehavior.Restrict);
               });
        modelBuilder.Entity<ImportError>(i =>
               {
                   i.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<ImportColumnMapping>(i =>
               {
                   i.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<ImportJob>(i =>
               {
                   i.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<TemplateColumnDefinition>(t =>
               {
                   t.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<ImportTemplate>(i =>
               {
                   i.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<PanelPrompt>(p =>
               {
                   p.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<Prompt>(p =>
               {
                   p.HasIndex(e => new { e.TenantId });
                   p.HasIndex(e => e.ContactId);
                   p.HasOne(e => e.ContactFk)
                       .WithMany()
                       .HasForeignKey(e => e.ContactId)
                       .OnDelete(DeleteBehavior.Restrict);
               });
        modelBuilder.Entity<Panel>(p =>
               {
                   p.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<MyDashboard>(d =>
               {
                   d.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<Dataset>(d =>
               {
                   d.HasIndex(e => new { e.TenantId });
               });
        modelBuilder.Entity<DatasetRole>(dr =>
               {
                   dr.HasIndex(e => new { e.TenantId, e.DatasetId });
                   dr.HasIndex(e => new { e.DatasetId, e.RoleId });
               });
        modelBuilder.Entity<DashboardRole>(dr =>
               {
                   dr.HasIndex(e => new { e.TenantId, e.DashboardId });
                   dr.HasIndex(e => new { e.DashboardId, e.RoleId });
               });
        modelBuilder.Entity<BinaryObject>(b => { b.HasIndex(e => new { e.TenantId }); });

        modelBuilder.Entity<SubscribableEdition>(b =>
        {
            b.Property(e => e.MonthlyPrice).HasPrecision(18, 2);
            b.Property(e => e.AnnualPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<SubscriptionPayment>(x =>
        {
            x.Property(u => u.ExtraProperties)
                .HasConversion(
                    d => d.ToJsonString(false, false),
                    s => s.FromJsonString<ExtraPropertyDictionary>()
                )
                .Metadata.SetValueComparer(new ValueComparer<ExtraPropertyDictionary>(
                    (c1, c2) => c1.ToJsonString(false, false) == c2.ToJsonString(false, false),
                    c => c.ToJsonString(false, false).GetHashCode(),
                    c => c.ToJsonString(false, false).FromJsonString<ExtraPropertyDictionary>()
                ));
        });

        modelBuilder.Entity<SubscriptionPaymentProduct>(x =>
        {
            x.Property(u => u.ExtraProperties)
                .HasConversion(
                    d => d.ToJsonString(false, false),
                    s => s.FromJsonString<ExtraPropertyDictionary>()
                )
                .Metadata.SetValueComparer(new ValueComparer<ExtraPropertyDictionary>(
                    (c1, c2) => c1.ToJsonString(false, false) == c2.ToJsonString(false, false),
                    c => c.ToJsonString(false, false).GetHashCode(),
                    c => c.ToJsonString(false, false).FromJsonString<ExtraPropertyDictionary>()
                ));

            x.Property(e => e.Amount).HasPrecision(18, 2);
            x.Property(e => e.TotalAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ChatMessage>(b =>
        {
            b.HasIndex(e => new { e.TenantId });
        });

        modelBuilder.Entity<Tenant>(b =>
        {
            b.HasIndex(e => new { e.SubscriptionEndDateUtc });
            b.HasIndex(e => new { e.CreationTime });
        });

        modelBuilder.Entity<SubscriptionPayment>(b =>
        {
            b.HasIndex(e => new { e.Status, e.CreationTime });
            b.HasIndex(e => new { PaymentId = e.ExternalPaymentId, e.Gateway });
        });

        modelBuilder.Entity<UserDelegation>(b =>
        {
            b.HasIndex(e => new { e.TenantId, e.SourceUserId });
            b.HasIndex(e => new { e.TenantId, e.TargetUserId });
        });

        // Scheduling entities configuration
        modelBuilder.Entity<County>(c =>
        {
            c.HasIndex(e => new { e.TenantId });
            c.HasIndex(e => e.PostalCode);
            c.HasIndex(e => new { e.PostalCode, e.State });
            c.HasIndex(e => e.Name);
            c.Property(e => e.PostalCode).IsRequired().HasMaxLength(PostalCodeConsts.MaxPostalCodeLength);
            c.Property(e => e.Name).IsRequired().HasMaxLength(CountyConsts.MaxCountyNameLength);
            c.Property(e => e.State).IsRequired().HasMaxLength(2);
            c.Property(e => e.Description).HasMaxLength(CountyConsts.MaxDescriptionLength);
            c.HasMany(county => county.Stores)
                .WithOne(s => s.CountyFk)
                .HasForeignKey(s => s.CountyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Store>(s =>
        {
            s.HasIndex(e => new { e.TenantId, e.CountyId });
            s.HasIndex(e => e.Name);
            s.Property(e => e.Name).IsRequired().HasMaxLength(StoreConsts.MaxStoreNameLength);
            s.Property(e => e.Address).HasMaxLength(StoreConsts.MaxAddressLength);
            s.Property(e => e.Phone).HasMaxLength(StoreConsts.MaxPhoneLength);
            s.Property(e => e.Email).HasMaxLength(StoreConsts.MaxEmailLength);
            s.Property(e => e.Description).HasMaxLength(StoreConsts.MaxDescriptionLength);
        });

        modelBuilder.Entity<EntityView>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.EntityName });
            e.HasIndex(x => new { x.TenantId, x.UserId, x.EntityName });
        });

        modelBuilder.Entity<EntityFieldOverride>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.EntityName, x.FieldName });
            e.HasIndex(x => new { x.TenantId, x.EntityName });
        });

        modelBuilder.ConfigureOpenIddict();
    }
}