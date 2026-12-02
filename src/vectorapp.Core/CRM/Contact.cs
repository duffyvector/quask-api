using vectorapp.Authorization.Users;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("Contacts")]
[Audited]
public class Contact : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [StringLength(ContactConsts.MaxFirstNameLength, MinimumLength = ContactConsts.MinFirstNameLength)]
    public virtual string FirstName { get; set; }

    [StringLength(ContactConsts.MaxLastNameLength, MinimumLength = ContactConsts.MinLastNameLength)]
    public virtual string LastName { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinAddress1Length)]
    public virtual string Address1 { get; set; }

    [StringLength(ContactConsts.MaxAddress2Length, MinimumLength = ContactConsts.MinAddress2Length)]
    public virtual string Address2 { get; set; }

    [StringLength(ContactConsts.MaxCityLength, MinimumLength = ContactConsts.MinCityLength)]
    public virtual string Country { get; set; }

    [StringLength(ContactConsts.MaxCityLength, MinimumLength = ContactConsts.MinCityLength)]
    public virtual string City { get; set; }

    public virtual decimal? Latitude { get; set; }

    public virtual decimal? Longitude { get; set; }

    [StringLength(ContactConsts.MaxStateLength, MinimumLength = ContactConsts.MinStateLength)]
    public virtual string State { get; set; }

    [StringLength(ContactConsts.MaxPostalCodeLength, MinimumLength = ContactConsts.MinPostalCodeLength)]
    public virtual string PostalCode { get; set; }

    public virtual bool IsProvisional { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public virtual string Source { get; set; }

    public virtual DateTime ProvisionDate { get; set; }

    public virtual long? ProvisionUserId { get; set; }

    [ForeignKey("ProvisionUserId")]
    public User ProvisionUserFk { get; set; }

    public virtual long? DefaultOwnerId { get; set; }

    [ForeignKey("DefaultOwnerId")]
    public User DefaultOwnerFk { get; set; }

    public virtual ICollection<ContactInformation> ContactInformations { get; set; } =
        new List<ContactInformation>();

    public DateTime? LastContactDtm { get; set; }
    public DateTime? FirstOpportunityDtm { get; set; }
    public DateTime? FirstApptSetDtm { get; set; }
    public DateTime? FirstContractDtm { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinSourceLength)]
    public string ExternalId { get; set; }

    public bool Commercial { get; set; }
    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinSourceLength)]
    public string CompanyName { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string CustomerType { get; private set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [StringLength(ContactConsts.MaxAddress1Length * 2, MinimumLength = ContactConsts.MinSourceLength)]
    public string FullName { get; private set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [StringLength(ContactConsts.MaxSortNameLength, MinimumLength = ContactConsts.MinSortNameLength)]
    public string SortName { get; private set; }

    public bool DoNotSellPersonalInfo { get; set; }
    public bool DoNotCall { get; set; }
    public bool DoNotText { get; set; }
    public bool DoNotMail { get; set; }
    public bool DoNotEmail { get; set; }
    public bool DoNotSellToCustomer { get; set; }

    public bool Flagged { get; set; }
    [StringLength(ContactConsts.MaxAddress1Length * 2, MinimumLength = ContactConsts.MinSourceLength)]
    public string FlaggedDetails { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length * 5, MinimumLength = ContactConsts.MinSourceLength)]
    public string FlaggedNotes { get; set; }

    public int? YearHomeBuilt { get; set; }
    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string HomeValue { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string HouseholdIncome { get; set; }
    public int? YearHomePurchased { get; set; }
    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string AccountingId { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string UtmCampaign { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string UtmSource { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string UtmMedium { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string WebId { get; set; }

    [StringLength(ContactConsts.MaxTimeZoneIdLength, MinimumLength = ContactConsts.MinTimeZoneIdLength)]
    public string TimeZoneId { get; set; }

    [StringLength(ContactConsts.MaxDataSourceSystemLength, MinimumLength = ContactConsts.MinDataSourceSystemLength)]
    public string DataSourceSystem { get; set; }

    [StringLength(ContactConsts.MaxFirstNameLength, MinimumLength = ContactConsts.MinFirstNameLength)]
    public virtual string SecondaryFirstName { get; set; }

    [StringLength(ContactConsts.MaxLastNameLength, MinimumLength = ContactConsts.MinLastNameLength)]
    public virtual string SecondaryLastName { get; set; }

}