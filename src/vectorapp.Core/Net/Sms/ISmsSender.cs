using System.Threading.Tasks;

namespace vectorapp.Net.Sms;

public interface ISmsSender
{
    Task SendAsync(string number, string message);
}

