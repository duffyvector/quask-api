using Abp.Auditing;
using vectorapp.Configuration.Dto;

namespace vectorapp.Configuration.Tenants.Dto;

public class TenantEmailSettingsEditDto : EmailSettingsEditDto
{
    public bool UseHostDefaultEmailSettings { get; set; }
}

