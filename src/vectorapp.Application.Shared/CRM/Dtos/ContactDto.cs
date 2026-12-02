using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class ContactDto : EntityDto<Guid>
{
    public string FirstName { get; set; }

    public string LastName { get; set; }

    public string Address1 { get; set; }

    public string Address2 { get; set; }

    public string Country { get; set; }

    public string City { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public string State { get; set; }

    public string PostalCode { get; set; }

    public bool IsProvisional { get; set; }

    public string Source { get; set; }

    public DateTime ProvisionDate { get; set; }

    public long? ProvisionUserId { get; set; }

    public long? DefaultOwnerId { get; set; }

    public DateTime? LastContactDtm { get; set; }

    public DateTime? FirstOpportunityDtm { get; set; }

    public DateTime? FirstApptSetDtm { get; set; }

    public DateTime? FirstContractDtm { get; set; }

    public string ExternalId { get; set; }

    public bool Commercial { get; set; }

    public string CompanyName { get; set; }

    public string CustomerType { get; set; }

    public string FullName { get; set; }

    public string SortName { get; set; }

    public bool DoNotSellPersonalInfo { get; set; }

    public bool DoNotCall { get; set; }

    public bool DoNotText { get; set; }

    public bool DoNotMail { get; set; }

    public bool DoNotEmail { get; set; }

    public bool DoNotSellToCustomer { get; set; }

    public bool Flagged { get; set; }

    public string FlaggedDetails { get; set; }

    public string FlaggedNotes { get; set; }

    public int? YearHomeBuilt { get; set; }

    public string HomeValue { get; set; }

    public string HouseholdIncome { get; set; }

    public int? YearHomePurchased { get; set; }

    public string AccountingId { get; set; }

    public string UtmCampaign { get; set; }

    public string UtmSource { get; set; }

    public string UtmMedium { get; set; }

    public string WebId { get; set; }

    public string SecondaryFirstName { get; set; }

    public string SecondaryLastName { get; set; }

    public string TimeZoneId { get; set; }

    public string DataSourceSystem { get; set; }


}