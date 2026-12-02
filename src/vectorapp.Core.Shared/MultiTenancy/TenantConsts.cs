namespace vectorapp.MultiTenancy;

public class TenantConsts
{
    public const string TenancyNameRegex = "^[a-zA-Z][a-zA-Z0-9_-]{1,}$";

    public const string DefaultTenantName = "Default";

    public const int MaxNameLength = 128;

    public const int MaxCompanyWebsiteLength = 256;

    public const int MaxCompanyPhoneLength = 32;

    public const int MaxCompanyEmailLength = 256;

    public const int MaxCompanySocialLinksJsonLength = 4000;

    public const int MaxCompanyLicenseInfoLength = 2000;

    public const int MaxCompanyDocumentHeaderLength = 2000;

    public const int MaxCompanyDocumentFooterLength = 4000;

    public const int MaxCompanyEmailSignatureLength = 4000;

    public const int MaxCompanyTextSignatureLength = 500;

    public const int MaxCompanyAddressLength = 256;

    public const int MaxCompanyCityLength = 128;

    public const int MaxCompanyStateLength = 64;

    public const int MaxCompanyPostalCodeLength = 32;

    public const int MaxCompanyCountyLength = 128;

    public const int DefaultTenantId = 1;
}

