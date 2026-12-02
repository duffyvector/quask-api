using Abp.Zero.Ldap.Authentication;
using Abp.Zero.Ldap.Configuration;
using vectorapp.Authorization.Users;
using vectorapp.MultiTenancy;

namespace vectorapp.Authorization.Ldap;

public class AppLdapAuthenticationSource : LdapAuthenticationSource<Tenant, User>
{
    public AppLdapAuthenticationSource(ILdapSettings settings, IAbpZeroLdapModuleConfig ldapModuleConfig)
        : base(settings, ldapModuleConfig)
    {
    }
}

