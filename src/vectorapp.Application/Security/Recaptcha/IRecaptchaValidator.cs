using System.Threading.Tasks;

namespace vectorapp.Security.Recaptcha;

public interface IRecaptchaValidator
{
    Task ValidateAsync(string captchaResponse);
}
