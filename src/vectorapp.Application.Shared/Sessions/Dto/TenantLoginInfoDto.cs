using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;
using Abp.Timing;
using vectorapp.MultiTenancy.Payments;

namespace vectorapp.Sessions.Dto;

public class TenantLoginInfoDto : EntityDto
{
    public string TenancyName { get; set; }

    public string Name { get; set; }

    public string Website { get; set; }

    public string Phone { get; set; }

    public string Email { get; set; }

    public string SocialLinksJson { get; set; }

    public string LicenseInformation { get; set; }

    public string DocumentHeader { get; set; }

    public string DocumentFooter { get; set; }

    public string EmailSignature { get; set; }

    public string TextSignature { get; set; }

    public string Address { get; set; }

    public string City { get; set; }

    public string State { get; set; }

    public string PostalCode { get; set; }

    public string County { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public virtual Guid? DarkLogoId { get; set; }

    public virtual string DarkLogoFileType { get; set; }

    public virtual Guid? DarkLogoMinimalId { get; set; }

    public virtual string DarkLogoMinimalFileType { get; set; }

    public virtual Guid? LightLogoId { get; set; }

    public virtual string LightLogoFileType { get; set; }

    public virtual Guid? LightLogoMinimalId { get; set; }

    public virtual string LightLogoMinimalFileType { get; set; }

    public Guid? CustomCssId { get; set; }

    public DateTime? SubscriptionEndDateUtc { get; set; }

    public bool IsInTrialPeriod { get; set; }

    public SubscriptionPaymentType SubscriptionPaymentType { get; set; }

    public EditionInfoDto Edition { get; set; }

    public List<NameValueDto> FeatureValues { get; set; }

    public DateTime CreationTime { get; set; }

    public PaymentPeriodType PaymentPeriodType { get; set; }

    public string SubscriptionDateString { get; set; }

    public string CreationTimeString { get; set; }

    public TenantLoginInfoDto()
    {
        FeatureValues = new List<NameValueDto>();
    }

    public bool IsInTrial()
    {
        return IsInTrialPeriod;
    }

    public bool SubscriptionIsExpiringSoon(int subscriptionExpireNootifyDayCount)
    {
        if (SubscriptionEndDateUtc.HasValue)
        {
            return Clock.Now.ToUniversalTime().AddDays(subscriptionExpireNootifyDayCount) >= SubscriptionEndDateUtc.Value;
        }

        return false;
    }

    public int GetSubscriptionExpiringDayCount()
    {
        if (!SubscriptionEndDateUtc.HasValue)
        {
            return 0;
        }

        return Convert.ToInt32(SubscriptionEndDateUtc.Value.ToUniversalTime().Subtract(Clock.Now.ToUniversalTime()).TotalDays);
    }

    public bool HasRecurringSubscription()
    {
        return SubscriptionPaymentType != SubscriptionPaymentType.Manual;
    }

    public virtual bool HasLogo()
    {
        return (DarkLogoId != null && DarkLogoFileType != null) ||
               (LightLogoId != null && LightLogoFileType != null) ||
               (DarkLogoMinimalId != null && DarkLogoMinimalFileType != null) ||
               (LightLogoMinimalId != null && LightLogoMinimalFileType != null);
    }
}

