using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using Abp.Auditing;
using Abp.MultiTenancy;

namespace vectorapp.MultiTenancy.Dto;

public class TenantEditDto : EntityDto
{
    [Required]
    [StringLength(AbpTenantBase.MaxTenancyNameLength)]
    public string TenancyName { get; set; }

    [Required]
    [StringLength(TenantConsts.MaxNameLength)]
    public string Name { get; set; }

    [DisableAuditing]
    public string ConnectionString { get; set; }

    public int? EditionId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? SubscriptionEndDateUtc { get; set; }

    public bool IsInTrialPeriod { get; set; }

    [StringLength(TenantConsts.MaxCompanyWebsiteLength)]
    public string Website { get; set; }

    [StringLength(TenantConsts.MaxCompanyPhoneLength)]
    public string Phone { get; set; }

    [EmailAddress]
    [StringLength(TenantConsts.MaxCompanyEmailLength)]
    public string Email { get; set; }

    [StringLength(TenantConsts.MaxCompanySocialLinksJsonLength)]
    public string SocialLinksJson { get; set; }

    [StringLength(TenantConsts.MaxCompanyLicenseInfoLength)]
    public string LicenseInformation { get; set; }

    [StringLength(TenantConsts.MaxCompanyDocumentHeaderLength)]
    public string DocumentHeader { get; set; }

    [StringLength(TenantConsts.MaxCompanyDocumentFooterLength)]
    public string DocumentFooter { get; set; }

    [StringLength(TenantConsts.MaxCompanyEmailSignatureLength)]
    public string EmailSignature { get; set; }

    [StringLength(TenantConsts.MaxCompanyTextSignatureLength)]
    public string TextSignature { get; set; }

    [StringLength(TenantConsts.MaxCompanyAddressLength)]
    public string Address { get; set; }

    [StringLength(TenantConsts.MaxCompanyCityLength)]
    public string City { get; set; }

    [StringLength(TenantConsts.MaxCompanyStateLength)]
    public string State { get; set; }

    [StringLength(TenantConsts.MaxCompanyPostalCodeLength)]
    public string PostalCode { get; set; }

    [StringLength(TenantConsts.MaxCompanyCountyLength)]
    public string County { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }
}

