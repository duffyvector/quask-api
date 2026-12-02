using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.MultiTenancy.Payments.Dto;
using vectorapp.MultiTenancy.Payments.Stripe.Dto;

namespace vectorapp.MultiTenancy.Payments.Stripe;

public interface IStripePaymentAppService : IApplicationService
{
    Task ConfirmPayment(StripeConfirmPaymentInput input);

    StripeConfigurationDto GetConfiguration();

    Task<string> CreatePaymentSession(StripeCreatePaymentSessionInput input);
}

