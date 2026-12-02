using System;
using System.Threading.Tasks;
using Abp.Dependency;
using vectorapp.ReferenceData.Dtos;

namespace vectorapp.ReferenceData;

public interface IReferenceDataCacheManager : ITransientDependency
{
    Task<ReferenceBootstrapDto> GetBootstrapAsync(int? tenantId, Func<Task<ReferenceBootstrapDto>> factory);

    Task<long> GetVersionAsync(int? tenantId);

    Task BumpVersionAndInvalidateAsync(int? tenantId);
}
