using Contellation.Genaral.Enums.Https;
using Contellation.General.Interfaces.Https;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Contellation.Genaral.Https
{
    /// <summary>
    /// Cài đặt <see cref="In_HttpConnect"/>: gửi yêu cầu HTTP (JSON) tới API của dự án hoặc API bên ngoài.
    /// Dùng được trên Windows (WinForms/WPF), web (ASP.NET, Blazor) và mobile (MAUI).
    /// </summary>
    /// <remarks>
    /// <para>- Tạo trực tiếp bằng constructor (BaseAddress, thời gian chờ 30 giây mặc định), hoặc để <c>IHttpClientFactory</c> bơm <see cref="HttpClient"/> qua constructor một tham số.</para>
    /// <para>- Client tự tạo dùng chung một <see cref="SocketsHttpHandler"/> (đặt <c>PooledConnectionLifetime</c> 2 phút để làm mới DNS). Trên trình duyệt (Blazor WASM) không dùng handler này, chỉ <c>new HttpClient()</c>.</para>
    /// <para>- Token và header được gắn vào từng <see cref="HttpRequestMessage"/>, không ghi <c>DefaultRequestHeaders</c> lúc gọi.</para>
    /// <para>- <see cref="Dispose"/> chỉ đóng <see cref="HttpClient"/> do lớp này tự tạo; client do factory bơm vào thì không bị đóng.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Dùng trực tiếp (WPF, WinForms, MAUI)
    /// using var api = new HttpConnect("https://api.example.com/");
    /// En_DA? item = await api.GetAsync&lt;En_DA&gt;("da/1", _bearerToken: token);
    ///
    /// // ASP.NET / IHttpClientFactory
    /// // services.AddHttpClient&lt;In_HttpConnect, HttpConnect&gt;(c =&gt;
    /// // {
    /// //     c.BaseAddress = new Uri("https://api.example.com/");
    /// //     c.Timeout = TimeSpan.FromSeconds(30);
    /// // });
    /// </code>
    /// </example>
    public class HttpConnect : In_HttpConnect, IDisposable
    {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan HandlerLifetime = TimeSpan.FromMinutes(2);
        private static readonly HttpMethod QueryMethod = new("QUERY");

        /// <summary>
        /// Handler dùng chung cho các instance tự tạo client (không dùng trên trình duyệt).
        /// Không bị Dispose cùng với từng <see cref="HttpClient"/>.
        /// </summary>
        private static readonly HttpMessageHandler? SharedHandler = CreateSharedHandler();

        private readonly HttpClient _client;
        private readonly bool _ownsClient;
        private readonly JsonSerializerOptions _json;

        /// <summary>
        /// Constructor cho <c>IHttpClientFactory</c> / typed client (<c>AddHttpClient&lt;In_HttpConnect, HttpConnect&gt;</c>).
        /// Lớp này không sở hữu <paramref name="_client"/> nên <see cref="Dispose"/> sẽ không đóng nó.
        /// Thời gian chờ và BaseAddress đặt lúc đăng ký factory.
        /// </summary>
        /// <param name="_client"> <see cref="HttpClient"/> do factory hoặc nơi gọi cung cấp. </param>
        /// <exception cref="ArgumentNullException"> <paramref name="_client"/> là null. </exception>
        /// <example>
        /// <code>
        /// services.AddHttpClient&lt;In_HttpConnect, HttpConnect&gt;(c =&gt;
        /// {
        ///     c.BaseAddress = new Uri("https://api.example.com/");
        ///     c.Timeout = TimeSpan.FromSeconds(30);
        /// });
        /// </code>
        /// </example>
        public HttpConnect(HttpClient _client)
            : this(_client, ownsClient: false, jsonOptions: null)
        {
        }

        /// <summary>
        /// Constructor cho <c>IHttpClientFactory</c>, kèm <see cref="JsonSerializerOptions"/> tùy chỉnh.
        /// Không sở hữu <paramref name="_client"/>.
        /// </summary>
        /// <param name="_client"> <see cref="HttpClient"/> do factory hoặc nơi gọi cung cấp. </param>
        /// <param name="_jsonOptions"> Tùy chọn JSON; null thì dùng camelCase, không phân biệt hoa thường. </param>
        /// <exception cref="ArgumentNullException"> <paramref name="_client"/> là null. </exception>
        public HttpConnect(HttpClient _client, JsonSerializerOptions _jsonOptions)
            : this(_client, ownsClient: false, jsonOptions: _jsonOptions)
        {
        }

        /// <summary>
        /// Tạo client mới, dùng handler dùng chung (hoặc <c>new HttpClient()</c> trên trình duyệt).
        /// Thời gian chờ mặc định 30 giây. <see cref="Dispose"/> sẽ đóng client này nhưng không đóng handler dùng chung.
        /// </summary>
        /// <param name="_baseAddress">
        /// Địa chỉ gốc để dùng URL tương đối (ví dụ <c>https://api.example.com/</c>). Null thì mọi lần gọi phải truyền URL tuyệt đối.
        /// </param>
        /// <param name="_timeout"> Thời gian chờ mỗi yêu cầu; null thì 30 giây. </param>
        /// <param name="_jsonOptions"> Tùy chọn JSON; null thì dùng camelCase, không phân biệt hoa thường. </param>
        /// <example>
        /// <code>
        /// using var api = new HttpConnect(new Uri("https://api.example.com/"));
        /// var list = await api.GetAsync&lt;List&lt;En_DA&gt;&gt;("da");
        /// </code>
        /// </example>
        public HttpConnect(Uri? _baseAddress = null, TimeSpan? _timeout = null, JsonSerializerOptions? _jsonOptions = null)
            : this(CreateOwnedClient(_baseAddress, _timeout), ownsClient: true, jsonOptions: _jsonOptions)
        {
        }

        /// <summary>
        /// Tạo client mới với BaseAddress dạng chuỗi (tự thêm <c>/</c> cuối nếu thiếu).
        /// Thời gian chờ mặc định 30 giây.
        /// </summary>
        /// <param name="_baseAddress"> Địa chỉ gốc, ví dụ <c>https://api.example.com</c>. Null hoặc rỗng thì không đặt BaseAddress. </param>
        /// <param name="_timeout"> Thời gian chờ mỗi yêu cầu; null thì 30 giây. </param>
        /// <param name="_jsonOptions"> Tùy chọn JSON; null thì dùng camelCase, không phân biệt hoa thường. </param>
        /// <exception cref="UriFormatException"> <paramref name="_baseAddress"/> không phải URI tuyệt đối hợp lệ. </exception>
        /// <example>
        /// <code>
        /// using var api = new HttpConnect("https://api.example.com");
        /// var item = await api.GetAsync&lt;En_DA&gt;("da/1");
        /// </code>
        /// </example>
        public HttpConnect(string? _baseAddress, TimeSpan? _timeout = null, JsonSerializerOptions? _jsonOptions = null)
            : this(ToBaseAddress(_baseAddress), _timeout, _jsonOptions)
        {
        }

        /// <summary>
        /// Constructor nội bộ, dùng chung cho mọi constructor công khai.
        /// </summary>
        /// <param name="_client"> Client HTTP sẽ được dùng để gửi yêu cầu. </param>
        /// <param name="ownsClient"> <c>true</c> nếu lớp này tự tạo client và được phép đóng nó khi Dispose. </param>
        /// <param name="jsonOptions"> Tùy chọn JSON; null thì dùng mặc định. </param>
        private HttpConnect(HttpClient _client, bool ownsClient, JsonSerializerOptions? jsonOptions)
        {
            this._client = _client ?? throw new ArgumentNullException(nameof(_client));
            _ownsClient = ownsClient;
            _json = jsonOptions ?? CreateDefaultJsonOptions();
        }

        /// <summary>
        /// Gửi một yêu cầu HTTP với phương thức tùy chọn và (nếu có) body JSON, rồi đọc kết quả thành <typeparamref name="TResponse"/>.
        /// </summary>
        /// <typeparam name="TRequest"> Kiểu của body (chỉ dùng với POST / PUT / PATCH; GET / DELETE bỏ qua). </typeparam>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_method"> Phương thức HTTP. Chỉ hỗ trợ Get, Post, Put, Patch, Delete, Query. </param>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Dữ liệu gửi đi (JSON). Dùng với POST / PUT / PATCH / QUERY; bị bỏ qua với GET / DELETE. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này (không ghi vào client dùng chung). </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="ArgumentOutOfRangeException"> <paramref name="_method"/> không được hỗ trợ. </exception>
        /// <exception cref="HttpRequestException"> Máy chủ trả mã khác 2xx (có <c>StatusCode</c> và nội dung lỗi). </exception>
        /// <exception cref="OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var updated = await api.SendAsync&lt;En_DA, En_DA&gt;(E_Api.Patch, "da/1", entity, _bearerToken: token);
        /// </code>
        /// </example>
        public async Task<TResponse?> SendAsync<TRequest, TResponse>(
            E_Api _method,
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_url))
                throw new ArgumentException("Đường dẫn URL không được để trống.", nameof(_url));

            using var request = new HttpRequestMessage(ToHttpMethod(_method), _url);

            if (_method is E_Api.Post or E_Api.Put or E_Api.Patch or E_Api.Query)
                request.Content = JsonContent.Create(_body, options: _json);

            ApplyRequestHeaders(request, _bearerToken, _headers);

            using var response = await _client.SendAsync(request, _cancellationToken).ConfigureAwait(false);
            return await ReadResponseAsync<TResponse>(response, _cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<TResponse?> GetAsync<TResponse>(
            string _url,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<object, TResponse>(E_Api.Get, _url, default, _bearerToken, _headers, _cancellationToken);

        /// <inheritdoc />
        public Task<TResponse?> DeleteAsync<TResponse>(
            string _url,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<object, TResponse>(E_Api.Delete, _url, default, _bearerToken, _headers, _cancellationToken);

        /// <inheritdoc />
        public Task<TResponse?> PostAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<TRequest, TResponse>(E_Api.Post, _url, _body, _bearerToken, _headers, _cancellationToken);

        /// <inheritdoc />
        public Task<TResponse?> PutAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<TRequest, TResponse>(E_Api.Put, _url, _body, _bearerToken, _headers, _cancellationToken);

        /// <inheritdoc />
        public Task<TResponse?> PatchAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<TRequest, TResponse>(E_Api.Patch, _url, _body, _bearerToken, _headers, _cancellationToken);

        /// <summary>
        /// Gửi yêu cầu QUERY với body JSON và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// QUERY (draft IETF <c>The HTTP QUERY Method</c>) là phương thức an toàn, idempotent, có body — giống GET nhưng kèm nội dung truy vấn.
        /// Máy chủ phải hỗ trợ QUERY. Một số proxy, CDN hoặc trình duyệt (CORS preflight trên Blazor WASM) có thể chặn phương thức này.
        /// </summary>
        /// <typeparam name="TRequest"> Kiểu của body (được gửi dạng JSON). </typeparam>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Nội dung truy vấn, được tuần tự hóa thành JSON. Có thể null. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var filter = new { Status = 1, Keyword = "DA" };
        /// var result = await api.QueryAsync&lt;object, List&lt;En_DA&gt;&gt;("da/search", filter, _bearerToken: token);
        /// </code>
        /// </example>
        public Task<TResponse?> QueryAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
            => SendAsync<TRequest, TResponse>(E_Api.Query, _url, _body, _bearerToken, _headers, _cancellationToken);

        /// <summary>
        /// Gửi yêu cầu QUERY với body dạng chuỗi thô (ngôn ngữ truy vấn văn bản, ví dụ SQL/SPARQL) và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// QUERY (draft IETF) là phương thức an toàn, idempotent, có body. Máy chủ phải hỗ trợ QUERY; một số proxy, CDN hoặc trình duyệt (CORS preflight trên Blazor WASM) có thể chặn phương thức này.
        /// </summary>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Nội dung truy vấn dạng chuỗi (không bọc JSON). Null được gửi như chuỗi rỗng. </param>
        /// <param name="_contentType"> Kiểu nội dung, mặc định <c>text/plain; charset=utf-8</c>. Ví dụ <c>application/sparql-query</c>. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var result = await api.QueryAsync&lt;List&lt;En_DA&gt;&gt;(
        ///     "da/search",
        ///     "status = 1",
        ///     _contentType: "text/plain; charset=utf-8");
        /// </code>
        /// </example>
        public async Task<TResponse?> QueryAsync<TResponse>(
            string _url,
            string? _body,
            string? _contentType = "text/plain; charset=utf-8",
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_url))
                throw new ArgumentException("Đường dẫn URL không được để trống.", nameof(_url));

            using var request = new HttpRequestMessage(QueryMethod, _url)
            {
                Content = CreateRawContent(_body, _contentType)
            };

            ApplyRequestHeaders(request, _bearerToken, _headers);

            using var response = await _client.SendAsync(request, _cancellationToken).ConfigureAwait(false);
            return await ReadResponseAsync<TResponse>(response, _cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Đóng <see cref="HttpClient"/> nếu lớp này tự tạo nó. Client do <c>IHttpClientFactory</c> bơm vào thì không bị đóng.
        /// Handler dùng chung không bị đóng.
        /// </summary>
        public void Dispose()
        {
            if (_ownsClient)
                _client.Dispose();
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Tạo handler dùng chung có <c>PooledConnectionLifetime</c>, hoặc <c>null</c> khi chạy trên trình duyệt.
        /// </summary>
        /// <returns> Handler dùng chung, hoặc <c>null</c> trên Browser / Blazor WASM. </returns>
        private static HttpMessageHandler? CreateSharedHandler()
        {
            if (OperatingSystem.IsBrowser())
                return null;

            return new SocketsHttpHandler
            {
                PooledConnectionLifetime = HandlerLifetime
            };
        }

        /// <summary>
        /// Tạo <see cref="HttpClient"/> mới, gắn handler dùng chung nếu có, đặt BaseAddress và thời gian chờ.
        /// </summary>
        /// <param name="_baseAddress"> Địa chỉ gốc, có thể null. </param>
        /// <param name="_timeout"> Thời gian chờ; null thì 30 giây. </param>
        /// <returns> Client mới (disposeHandler = false khi dùng handler chung). </returns>
        private static HttpClient CreateOwnedClient(Uri? _baseAddress, TimeSpan? _timeout)
        {
            var client = SharedHandler is null
                ? new HttpClient()
                : new HttpClient(SharedHandler, disposeHandler: false);

            if (_baseAddress != null)
                client.BaseAddress = _baseAddress;

            client.Timeout = _timeout ?? DefaultTimeout;
            return client;
        }

        /// <summary>
        /// Đổi chuỗi BaseAddress thành <see cref="Uri"/> tuyệt đối, tự thêm dấu <c>/</c> ở cuối để URL tương đối ghép đúng.
        /// </summary>
        /// <param name="_baseAddress"> Chuỗi địa chỉ gốc; null hoặc rỗng thì trả về null. </param>
        /// <returns> URI đã chuẩn hóa, hoặc null. </returns>
        /// <exception cref="UriFormatException"> Chuỗi không phải URI tuyệt đối hợp lệ. </exception>
        private static Uri? ToBaseAddress(string? _baseAddress)
        {
            if (string.IsNullOrWhiteSpace(_baseAddress))
                return null;

            var value = _baseAddress.Trim();
            if (!value.EndsWith('/'))
                value += "/";

            return new Uri(value, UriKind.Absolute);
        }

        /// <summary>
        /// Tùy chọn JSON mặc định: camelCase khi ghi, không phân biệt hoa thường khi đọc.
        /// </summary>
        /// <returns> Instance mới của <see cref="JsonSerializerOptions"/>. </returns>
        private static JsonSerializerOptions CreateDefaultJsonOptions()
        {
            return new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
        }

        /// <summary>
        /// Đổi <see cref="E_Api"/> sang <see cref="HttpMethod"/>. Chỉ hỗ trợ Get, Post, Put, Patch, Delete, Query.
        /// </summary>
        /// <param name="_method"> Giá trị enum. </param>
        /// <returns> Phương thức HTTP tương ứng. </returns>
        /// <exception cref="ArgumentOutOfRangeException"> Phương thức không được hỗ trợ. </exception>
        private static HttpMethod ToHttpMethod(E_Api _method)
        {
            return _method switch
            {
                E_Api.Get => HttpMethod.Get,
                E_Api.Post => HttpMethod.Post,
                E_Api.Put => HttpMethod.Put,
                E_Api.Patch => HttpMethod.Patch,
                E_Api.Delete => HttpMethod.Delete,
                E_Api.Query => QueryMethod,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(_method),
                    _method,
                    $"Phương thức '{_method}' không được hỗ trợ. Chỉ dùng Get, Post, Put, Patch, Delete hoặc Query.")
            };
        }

        /// <summary>
        /// Tạo body chuỗi thô với <paramref name="_contentType"/> (mặc định <c>text/plain</c>).
        /// Phần <c>charset</c> trong content-type được tách ra; phần còn lại dùng làm media type.
        /// </summary>
        /// <param name="_body"> Nội dung chuỗi; null thành chuỗi rỗng. </param>
        /// <param name="_contentType"> Kiểu nội dung, có thể kèm charset. </param>
        /// <returns> <see cref="StringContent"/> sẵn sàng gắn vào request. </returns>
        private static StringContent CreateRawContent(string? _body, string? _contentType)
        {
            var mediaType = string.IsNullOrWhiteSpace(_contentType) ? "text/plain" : _contentType.Trim();
            var separator = mediaType.IndexOf(';');
            if (separator >= 0)
                mediaType = mediaType[..separator].Trim();
            if (string.IsNullOrEmpty(mediaType))
                mediaType = "text/plain";

            return new StringContent(_body ?? string.Empty, Encoding.UTF8, mediaType);
        }

        /// <summary>
        /// Gắn header của từng request (token Bearer và header thêm) lên <see cref="HttpRequestMessage"/>,
        /// không đụng tới <c>DefaultRequestHeaders</c>. Token ghi sau nên ghi đè header Authorization nếu trùng.
        /// </summary>
        /// <param name="_request"> Request đang dựng. </param>
        /// <param name="_bearerToken"> Token Bearer, có thể null. </param>
        /// <param name="_headers"> Header thêm, có thể null. </param>
        private static void ApplyRequestHeaders(
            HttpRequestMessage _request,
            string? _bearerToken,
            IEnumerable<KeyValuePair<string, string>>? _headers)
        {
            if (_headers != null)
            {
                foreach (var header in _headers)
                {
                    if (string.IsNullOrWhiteSpace(header.Key))
                        continue;

                    _request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            if (!string.IsNullOrWhiteSpace(_bearerToken))
            {
                _request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _bearerToken);
            }
        }

        /// <summary>
        /// Đọc phản hồi: 2xx thành công (204 hoặc body rỗng → <c>default</c>); mã khác 2xx ném <see cref="HttpRequestException"/>.
        /// </summary>
        /// <typeparam name="TResponse"> Kiểu JSON cần đọc. </typeparam>
        /// <param name="_response"> Phản hồi HTTP (nơi gọi chịu trách nhiệm Dispose). </param>
        /// <param name="_cancellationToken"> Token để hủy khi đọc nội dung. </param>
        /// <returns> Đối tượng đã deserialize, hoặc <c>default</c>. </returns>
        /// <exception cref="HttpRequestException"> Mã trạng thái khác 2xx. </exception>
        private async Task<TResponse?> ReadResponseAsync<TResponse>(
            HttpResponseMessage _response,
            CancellationToken _cancellationToken)
        {
            if (!_response.IsSuccessStatusCode)
            {
                var errorBody = await _response.Content.ReadAsStringAsync(_cancellationToken).ConfigureAwait(false);
                var preview = string.IsNullOrWhiteSpace(errorBody) ? "(không có nội dung)" : errorBody;
                throw new HttpRequestException(
                    $"HTTP {(int)_response.StatusCode} ({_response.StatusCode}): {preview}",
                    inner: null,
                    statusCode: _response.StatusCode);
            }

            if (_response.StatusCode == HttpStatusCode.NoContent
                || _response.StatusCode == HttpStatusCode.ResetContent
                || _response.Content.Headers.ContentLength == 0)
            {
                return default;
            }

            var payload = await _response.Content.ReadAsStringAsync(_cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(payload))
                return default;

            return JsonSerializer.Deserialize<TResponse>(payload, _json);
        }
    }
}
