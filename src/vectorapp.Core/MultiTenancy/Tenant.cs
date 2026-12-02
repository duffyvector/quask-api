using System;
using System.ComponentModel.DataAnnotations;
using Abp.MultiTenancy;
using Abp.Timing;
using vectorapp.Authorization.Users;
using vectorapp.Editions;
using vectorapp.MultiTenancy.Payments;

namespace vectorapp.MultiTenancy;

/// <summary>
/// Represents a Tenant in the system.
/// A tenant is a isolated customer for the application
/// which has it's own users, roles and other application entities.
/// </summary>
public class Tenant : AbpTenant<User>
{
    public const int MaxLogoMimeTypeLength = 64;

    public const string AdminEmailRegex = "^\\w+([-+.']\\w+)*@\\w+([-.]\\w+)*\\.\\w+([-.]\\w+)*$";

    //Can add application specific tenant properties here

    [MaxLength(TenantConsts.MaxCompanyWebsiteLength)]
    public virtual string Website { get; set; }

    [MaxLength(TenantConsts.MaxCompanyPhoneLength)]
    public virtual string Phone { get; set; }

    [EmailAddress]
    [MaxLength(TenantConsts.MaxCompanyEmailLength)]
    public virtual string Email { get; set; }

    [MaxLength(TenantConsts.MaxCompanySocialLinksJsonLength)]
    public virtual string SocialLinksJson { get; set; }

    [MaxLength(TenantConsts.MaxCompanyLicenseInfoLength)]
    public virtual string LicenseInformation { get; set; }

    [MaxLength(TenantConsts.MaxCompanyDocumentHeaderLength)]
    public virtual string DocumentHeader { get; set; }

    [MaxLength(TenantConsts.MaxCompanyDocumentFooterLength)]
    public virtual string DocumentFooter { get; set; }

    [MaxLength(TenantConsts.MaxCompanyEmailSignatureLength)]
    public virtual string EmailSignature { get; set; }

    [MaxLength(TenantConsts.MaxCompanyTextSignatureLength)]
    public virtual string TextSignature { get; set; }

    [MaxLength(TenantConsts.MaxCompanyAddressLength)]
    public virtual string Address { get; set; }

    [MaxLength(TenantConsts.MaxCompanyCityLength)]
    public virtual string City { get; set; }

    [MaxLength(TenantConsts.MaxCompanyStateLength)]
    public virtual string State { get; set; }

    [MaxLength(TenantConsts.MaxCompanyPostalCodeLength)]
    public virtual string PostalCode { get; set; }

    [MaxLength(TenantConsts.MaxCompanyCountyLength)]
    public virtual string County { get; set; }

    public virtual double? Latitude { get; set; }

    public virtual double? Longitude { get; set; }

    public DateTime? SubscriptionEndDateUtc { get; set; }

    public bool IsInTrialPeriod { get; set; }

    public virtual Guid? CustomCssId { get; set; }

    public virtual Guid? DarkLogoId { get; set; }

    [MaxLength(MaxLogoMimeTypeLength)]
    public virtual string DarkLogoFileType { get; set; }

    public virtual Guid? DarkLogoMinimalId { get; set; }

    [MaxLength(MaxLogoMimeTypeLength)]
    public virtual string DarkLogoMinimalFileType { get; set; }

    public virtual Guid? LightLogoId { get; set; }

    [MaxLength(MaxLogoMimeTypeLength)]
    public virtual string LightLogoFileType { get; set; }

    public virtual Guid? LightLogoMinimalId { get; set; }

    [MaxLength(MaxLogoMimeTypeLength)]
    public virtual string LightLogoMinimalFileType { get; set; }

    public SubscriptionPaymentType SubscriptionPaymentType { get; set; }

    public Guid? Uid { get; set; }

    protected Tenant()
    {

    }

    public Tenant(string tenancyName, string name)
        : base(tenancyName, name)
    {

    }

    public virtual bool HasLogo()
    {
        return (DarkLogoId != null && DarkLogoFileType != null) ||
               (LightLogoId != null && LightLogoFileType != null) ||
               (DarkLogoMinimalId != null && DarkLogoMinimalFileType != null) ||
               (LightLogoMinimalId != null && LightLogoMinimalFileType != null);
    }

    public virtual bool HasDarkLogo()
    {
        return DarkLogoId != null && DarkLogoFileType != null;
    }

    public virtual bool HasLightLogo()
    {
        return LightLogoId != null && LightLogoFileType != null;
    }

    public bool HasLightLogoMinimal()
    {
        return LightLogoMinimalId != null && LightLogoMinimalFileType != null;
    }

    public bool HasDarkLogoMinimal()
    {
        return DarkLogoMinimalId != null && DarkLogoMinimalFileType != null;
    }

    public void ClearDarkLogo()
    {
        DarkLogoId = null;
        DarkLogoFileType = null;
    }

    public void ClearLightLogo()
    {
        LightLogoId = null;
        LightLogoFileType = null;
    }

    public void ClearDarkLogoMinimal()
    {
        DarkLogoMinimalId = null;
        DarkLogoMinimalFileType = null;
    }

    public void ClearLightLogoMinimal()
    {
        LightLogoMinimalId = null;
        LightLogoMinimalFileType = null;
    }

    public void UpdateSubscriptionDateForPayment(PaymentPeriodType paymentPeriodType, EditionPaymentType editionPaymentType)
    {
        switch (editionPaymentType)
        {
            case EditionPaymentType.NewRegistration:
            case EditionPaymentType.BuyNow:
                {
                    SubscriptionEndDateUtc = Clock.Now.ToUniversalTime().AddDays((int)paymentPeriodType);
                    break;
                }
            case EditionPaymentType.Extend:
                ExtendSubscriptionDate(paymentPeriodType);
                break;
            case EditionPaymentType.Upgrade:
                if (HasUnlimitedTimeSubscription())
                {
                    SubscriptionEndDateUtc = Clock.Now.ToUniversalTime().AddDays((int)paymentPeriodType);
                }
                break;
            default:
                throw new ArgumentException();
        }
    }

    private void ExtendSubscriptionDate(PaymentPeriodType paymentPeriodType)
    {
        if (SubscriptionEndDateUtc == null)
        {
            throw new InvalidOperationException("Can not extend subscription date while it's null!");
        }

        if (IsSubscriptionEnded())
        {
            SubscriptionEndDateUtc = Clock.Now.ToUniversalTime();
        }

        SubscriptionEndDateUtc = SubscriptionEndDateUtc.Value.AddDays((int)paymentPeriodType);
    }

    private bool IsSubscriptionEnded()
    {
        return SubscriptionEndDateUtc < Clock.Now.ToUniversalTime();
    }

    public int CalculateRemainingHoursCount()
    {
        return SubscriptionEndDateUtc != null
            ? (int)(SubscriptionEndDateUtc.Value - Clock.Now.ToUniversalTime()).TotalHours //converting it to int is not a problem since max value ((DateTime.MaxValue - DateTime.MinValue).TotalHours = 87649416) is in range of integer.
            : 0;
    }

    public bool HasUnlimitedTimeSubscription()
    {
        return SubscriptionEndDateUtc == null;
    }
}

