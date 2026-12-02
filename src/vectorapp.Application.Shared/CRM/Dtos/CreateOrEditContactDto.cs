using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateOrEditContactDto : EntityDto<Guid?>
{

    [StringLength(ContactConsts.MaxFirstNameLength, MinimumLength = ContactConsts.MinFirstNameLength)]
    public string FirstName { get; set; }

    [StringLength(ContactConsts.MaxLastNameLength, MinimumLength = ContactConsts.MinLastNameLength)]
    public string LastName { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinAddress1Length)]
    public string Address1 { get; set; }

    [StringLength(ContactConsts.MaxAddress2Length, MinimumLength = ContactConsts.MinAddress2Length)]
    public string Address2 { get; set; }

    public string Country { get; set; }

    [StringLength(ContactConsts.MaxCityLength, MinimumLength = ContactConsts.MinCityLength)]
    public string City { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    [StringLength(ContactConsts.MaxStateLength, MinimumLength = ContactConsts.MinStateLength)]
    public string State { get; set; }

    [StringLength(ContactConsts.MaxPostalCodeLength, MinimumLength = ContactConsts.MinPostalCodeLength)]
    public string PostalCode { get; set; }

    public bool IsProvisional { get; set; }

    [StringLength(ContactConsts.MaxSourceLength, MinimumLength = ContactConsts.MinSourceLength)]
    public string Source { get; set; }

    public DateTime ProvisionDate { get; set; }

    public long? ProvisionUserId { get; set; }

    public long? DefaultOwnerId { get; set; }

    public DateTime? LastContactDtm { get; set; }

    public DateTime? FirstOpportunityDtm { get; set; }

    public DateTime? FirstApptSetDtm { get; set; }

    public DateTime? FirstContractDtm { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinSourceLength)]
    public string ExternalId { get; set; }

    public bool Commercial { get; set; }

    [StringLength(ContactConsts.MaxAddress1Length, MinimumLength = ContactConsts.MinSourceLength)]
    public string CompanyName { get; set; }

    [StringLength(ContactConsts.MaxFirstNameLength, MinimumLength = ContactConsts.MinFirstNameLength)]
    public string SecondaryFirstName { get; set; }

    [StringLength(ContactConsts.MaxLastNameLength, MinimumLength = ContactConsts.MinLastNameLength)]
    public string SecondaryLastName { get; set; }

    [StringLength(ContactConsts.MaxTimeZoneIdLength, MinimumLength = ContactConsts.MinTimeZoneIdLength)]
    public string TimeZoneId { get; set; }

    [StringLength(ContactConsts.MaxDataSourceSystemLength, MinimumLength = ContactConsts.MinDataSourceSystemLength)]
    public string DataSourceSystem { get; set; }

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

    public string FullName { get; set; }

    public string SortName { get; set; }
    public string CustomerType { get; set; }

}