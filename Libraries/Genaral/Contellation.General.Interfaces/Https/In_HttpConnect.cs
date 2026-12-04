using Contellation.Genaral.Enums.Https;

namespace Contellation.General.Interfaces.Https
{
    /// <summary>
    /// Gửi yêu cầu HTTP tới API của dự án hoặc API bên ngoài (GET / POST / PUT / PATCH / DELETE / QUERY),
    /// dùng được trên Windows (WinForms/WPF), web (ASP.NET, Blazor) và mobile (MAUI).
    /// </summary>
    /// <remarks>
    /// <para>- Token và header được gắn vào từng request, không ghi vào <c>DefaultRequestHeaders</c> lúc gọi.</para>
    /// <para>- Mọi mã 2xx được coi là thành công; 204 hoặc body rỗng trả về <c>default</c>. Mã khác 2xx ném <see cref="System.Net.Http.HttpRequestException"/> (có <c>StatusCode</c> và nội dung phản hồi).</para>
    /// <para>- Lấy đối tượng qua constructor của lớp <c>HttpConnect</c>, hoặc đăng ký <c>AddHttpClient&lt;In_HttpConnect, HttpConnect&gt;</c> với <c>IHttpClientFactory</c>.</para>
    /// <para>- QUERY (draft IETF: phương thức an toàn, idempotent, có body giống GET kèm nội dung) cần máy chủ hỗ trợ. Một số proxy, CDN hoặc trình duyệt (CORS preflight trên Blazor WASM) có thể chặn phương thức này.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// In_HttpConnect api = new HttpConnect("https://api.example.com/");
    /// var item = await api.GetAsync&lt;En_DA&gt;("da/1", _bearerToken: token);
    /// await api.PostAsync&lt;En_DA, En_DA&gt;("da", entity, _bearerToken: token);
    /// </code>
    /// </example>
    public interface In_HttpConnect
    {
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
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.ArgumentOutOfRangeException"> <paramref name="_method"/> không được hỗ trợ. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx (có <c>StatusCode</c> và nội dung lỗi). </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var updated = await api.SendAsync&lt;En_DA, En_DA&gt;(E_Api.Patch, "da/1", entity, _bearerToken: token);
        /// </code>
        /// </example>
        Task<TResponse?> SendAsync<TRequest, TResponse>(
            E_Api _method,
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu GET và đọc JSON thành <typeparamref name="TResponse"/>.
        /// </summary>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// En_DA? item = await api.GetAsync&lt;En_DA&gt;("da/1");
        /// </code>
        /// </example>
        Task<TResponse?> GetAsync<TResponse>(
            string _url,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu DELETE và đọc JSON thành <typeparamref name="TResponse"/> (nếu có body trả về).
        /// </summary>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// await api.DeleteAsync&lt;object&gt;("da/1", _bearerToken: token);
        /// </code>
        /// </example>
        Task<TResponse?> DeleteAsync<TResponse>(
            string _url,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu POST với body JSON và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// </summary>
        /// <typeparam name="TRequest"> Kiểu của body. </typeparam>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Dữ liệu gửi đi (JSON). Có thể null. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var created = await api.PostAsync&lt;En_DA, En_DA&gt;("da", entity, _bearerToken: token);
        /// </code>
        /// </example>
        Task<TResponse?> PostAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu PUT với body JSON và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// </summary>
        /// <typeparam name="TRequest"> Kiểu của body. </typeparam>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Dữ liệu gửi đi (JSON). Có thể null. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var saved = await api.PutAsync&lt;En_DA, En_DA&gt;("da/1", entity);
        /// </code>
        /// </example>
        Task<TResponse?> PutAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu PATCH với body JSON và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// </summary>
        /// <typeparam name="TRequest"> Kiểu của body. </typeparam>
        /// <typeparam name="TResponse"> Kiểu JSON của phản hồi. </typeparam>
        /// <param name="_url"> Đường dẫn tuyệt đối, hoặc tương đối khi đã đặt BaseAddress. </param>
        /// <param name="_body"> Dữ liệu gửi đi (JSON). Có thể null. </param>
        /// <param name="_bearerToken"> Token gắn vào header <c>Authorization: Bearer ...</c> của request này. </param>
        /// <param name="_headers"> Header thêm cho request này. </param>
        /// <param name="_cancellationToken"> Token để hủy yêu cầu. </param>
        /// <returns> Đối tượng đã deserialize; <c>default</c> nếu phản hồi 204 hoặc không có body. </returns>
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var patched = await api.PatchAsync&lt;En_DA, En_DA&gt;("da/1", changes);
        /// </code>
        /// </example>
        Task<TResponse?> PatchAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

        /// <summary>
        /// Gửi yêu cầu QUERY với body JSON và đọc kết quả thành <typeparamref name="TResponse"/>.
        /// QUERY (draft IETF <c>The HTTP QUERY Method</c>) là phương thức an toàn, idempotent, có body — giống GET nhưng kèm nội dung truy vấn, không đưa điều kiện dài lên URL.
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
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var filter = new { Status = 1, Keyword = "DA" };
        /// var result = await api.QueryAsync&lt;object, List&lt;En_DA&gt;&gt;("da/search", filter, _bearerToken: token);
        /// </code>
        /// </example>
        Task<TResponse?> QueryAsync<TRequest, TResponse>(
            string _url,
            TRequest? _body = default,
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);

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
        /// <exception cref="System.ArgumentException"> <paramref name="_url"/> trống. </exception>
        /// <exception cref="System.Net.Http.HttpRequestException"> Máy chủ trả mã khác 2xx. </exception>
        /// <exception cref="System.OperationCanceledException"> Yêu cầu bị hủy hoặc hết thời gian chờ. </exception>
        /// <example>
        /// <code>
        /// var result = await api.QueryAsync&lt;List&lt;En_DA&gt;&gt;(
        ///     "da/search",
        ///     "status = 1",
        ///     _contentType: "text/plain; charset=utf-8");
        /// </code>
        /// </example>
        Task<TResponse?> QueryAsync<TResponse>(
            string _url,
            string? _body,
            string? _contentType = "text/plain; charset=utf-8",
            string? _bearerToken = null,
            IEnumerable<KeyValuePair<string, string>>? _headers = null,
            CancellationToken _cancellationToken = default);
    }
}
