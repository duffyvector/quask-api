using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.MultiTenancy.Payments.PayPal.Dto;

namespace vectorapp.MultiTenancy.Payments.PayPal;

public interface IPayPalPaymentAppService : IApplicationService
{
    Task ConfirmPayment(long paymentId, string paypalOrderId);

    PayPalConfigurationDto GetConfiguration();
}

