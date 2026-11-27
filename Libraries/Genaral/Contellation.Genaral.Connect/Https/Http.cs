using Contellation.Genaral.Enums.Https;
using Contellation.General.Interfaces.Https;
using System.Net;
using System.Net.Http.Json;

namespace Contellation.Genaral.Connect.Https
{
    internal class Http : In_Http
    {
        private HttpClient _Client = new HttpClient();
        public HttpClient Client { get { return _Client; } set { _Client = value; } }

        public Http() { }

        public async Task<T> AsyncActionApi<T>(string _url, E_Api _typeActionApi = E_Api.Get, T? _data = default)
        {
            T? value = default(T?);

            HttpResponseMessage response;

            switch (_typeActionApi)
            {
                case E_Api.Get:
                    value = await Request<T>(await _Client.GetAsync(_url).ConfigureAwait(false));
                    break;
                case E_Api.Post:
                    value = await Request<T>(await _Client.PostAsJsonAsync(_url, _data));
                    break;
                case E_Api.Put:
                    value = await Request<T>(await _Client.PutAsJsonAsync(_url, _data));
                    break;
                case E_Api.Delete:
                    value = await Request<T>(await _Client.DeleteAsync(_url));
                    break;
            }

            return value!;
        }

        public async Task<T> Request<T>(HttpResponseMessage response, string? Toast = "")
        {
            T? Data = default(T?);

            if (response.IsSuccessStatusCode && response.StatusCode == HttpStatusCode.OK)
            {
                var _request = await response.Content.ReadFromJsonAsync<T>().ConfigureAwait(false);
                Data = _request;
            }
            else if (response.IsSuccessStatusCode && response.StatusCode == HttpStatusCode.NotFound)
            {
                //_navigationManager.NavigateTo("/NotFound");
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                //_navigationManager.NavigateTo("/logout");
            }

            return Data!;
        }
    }
}
