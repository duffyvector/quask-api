using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using vectorapp.MultiTenancy.Accounting.Dto;

namespace vectorapp.MultiTenancy.Accounting;

public interface IInvoiceAppService
{
    Task<InvoiceDto> GetInvoiceInfo(EntityDto<long> input);

    Task CreateInvoice(CreateInvoiceDto input);
}
