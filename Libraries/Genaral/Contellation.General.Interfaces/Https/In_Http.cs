using Contellation.Genaral.Enums.Https;

namespace Contellation.General.Interfaces.Https
{
    public interface In_Http
    {
        HttpClient Client { get; set; }

        Task<T> AsyncActionApi<T>(string _url, E_Api _typeActionApi = E_Api.Get, T? _data = default);
    }
}
