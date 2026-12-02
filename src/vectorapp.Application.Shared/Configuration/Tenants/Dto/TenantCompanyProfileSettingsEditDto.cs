using System.ComponentModel.DataAnnotations;
using vectorapp.MultiTenancy;

namespace vectorapp.Configuration.Tenants.Dto;

public class TenantCompanyProfileSettingsEditDto
{
    [StringLength(TenantConsts.MaxCompanyWebsiteLength)]
    public string Website { get; set; }

    [StringLength(TenantConsts.MaxCompanyPhoneLength)]
    public string Phone { get; set; }

    [EmailAddress]
    [StringLength(TenantConsts.MaxCompanyEmailLength)]
    public string Email { get; set; }

    [StringLength(TenantConsts.MaxCompanySocialLinksJsonLength)]
    public string SocialLinksJson { get; set; }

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
