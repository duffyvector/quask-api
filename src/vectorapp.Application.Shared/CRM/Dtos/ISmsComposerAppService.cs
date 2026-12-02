using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;

namespace vectorapp.crm.Dtos;

public class SmsSenderOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string PhoneNumber { get; set; }
}

public interface ISmsComposerAppService : IApplicationService
{
    Task<List<SmsSenderOptionDto>> GetSenders();
}
