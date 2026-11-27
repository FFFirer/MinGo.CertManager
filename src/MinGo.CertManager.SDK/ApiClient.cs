using System; using System.Net.Http; using System.Net.Http.Headers; using System.Text; using System.Text.Json; using System.Threading.Tasks; using MinGo.CertManager.SDK.Exceptions; using MinGo.CertManager.SDK.Models;

namespace MinGo.CertManager.SDK;

public class ApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _credential;
    private readonly ApiAuthScheme _authScheme;

    public ApiClient(HttpClient httpClient, string apiKey)
        : this(httpClient, apiKey, ApiAuthScheme.ApiKey)
    {
    }

    public ApiClient(HttpClient httpClient, string credential, ApiAuthScheme authScheme)
    {
        _httpClient = httpClient;
        _credential = credential;
        _authScheme = authScheme;
    }

    private void LogApiCall(string method, string url)
    {
        // 记录API调用信息，包括凭据的前8位（用于识别但不暴露完整凭据）
        var credentialPrefix = _credential.Length > 8 ? _credential.Substring(0, 8) + "..." : _credential;
        Console.WriteLine($"[{DateTime.UtcNow}] API Call: {method} {url} - {_authScheme}: {credentialPrefix}");
    }

    public virtual async Task<T> SendAsync<T>(HttpRequestMessage request)
    {
        AddAuthHeader(request);

        // 记录API调用
        var url = request.RequestUri?.ToString() ?? "unknown";
        LogApiCall(request.Method.ToString(), url);

        try
        {
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    throw new AuthenticationException("Authentication failed: Invalid API key");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                ErrorResponse? errorResponse;

                try
                {
                    errorResponse = JsonSerializer.Deserialize<ErrorResponse>(errorContent);
                    if (errorResponse == null)
                    {
                        throw new ApiException($"API request failed with status code: {response.StatusCode}", (int)response.StatusCode);
                    }
                }
                catch
                {
                    throw new ApiException($"API request failed with status code: {response.StatusCode}", (int)response.StatusCode);
                }

                throw new ApiException(errorResponse.Error, (int)response.StatusCode);
            }

            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<T>(content);
            if (result == null)
            {
                throw new SdkException("Failed to parse API response: null result");
            }
            return result;
        }
        catch (HttpRequestException ex)
        {
            throw new SdkException("Network error occurred", ex);
        }
        catch (JsonException ex)
        {
            throw new SdkException("Failed to parse API response", ex);
        }
    }

    public virtual async Task<byte[]> DownloadAsync(HttpRequestMessage request)
    {
        AddAuthHeader(request);

        // 记录API调用
        var url = request.RequestUri?.ToString() ?? "unknown";
        LogApiCall(request.Method.ToString(), url);

        try
        {
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    throw new AuthenticationException("Authentication failed: Invalid API key");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                ErrorResponse? errorResponse;

                try
                {
                    errorResponse = JsonSerializer.Deserialize<ErrorResponse>(errorContent);
                    if (errorResponse == null)
                    {
                        throw new ApiException($"API request failed with status code: {response.StatusCode}", (int)response.StatusCode);
                    }
                }
                catch
                {
                    throw new ApiException($"API request failed with status code: {response.StatusCode}", (int)response.StatusCode);
                }

                throw new ApiException(errorResponse.Error, (int)response.StatusCode);
            }

            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (HttpRequestException ex)
        {
            throw new SdkException("Network error occurred", ex);
        }
    }

    private void AddAuthHeader(HttpRequestMessage request)
    {
        var scheme = _authScheme == ApiAuthScheme.Bearer ? "Bearer" : "ApiKey";
        request.Headers.Authorization = new AuthenticationHeaderValue(scheme, _credential);
    }
}