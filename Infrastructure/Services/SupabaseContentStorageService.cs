using Application.Exceptions;
using Application.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Services;

public class SupabaseContentStorageService : IContentStorageService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public SupabaseContentStorageService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<bool> DeleteAsync(string objectPath, CancellationToken cancellationToken = default)
    {
        var supabaseUrl = GetRequiredSetting("Supabase:Url", "SUPABASE_URL").TrimEnd('/');
        var secretKey = GetRequiredSetting("Supabase:SecretKey", "SUPABASE_SECRET_KEY");
        var bucket = GetRequiredSetting("Supabase:Storage:Bucket", "SUPABASE_BUCKET");

        var client = _httpClientFactory.CreateClient();
        var requestUrl = $"{supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}/{Uri.EscapeDataString(objectPath).Replace("%2F", "/")}";
        using var request = new HttpRequestMessage(HttpMethod.Delete, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.TryAddWithoutValidation("apikey", secretKey);

        using var response = await client.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
    }

    private string GetRequiredSetting(string configurationKey, string environmentKey)
    {
        var value = _configuration[configurationKey];
        if (string.IsNullOrWhiteSpace(value)) value = Environment.GetEnvironmentVariable(environmentKey);
        if (string.IsNullOrWhiteSpace(value))
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01018", configurationKey);
        return value;
    }
}