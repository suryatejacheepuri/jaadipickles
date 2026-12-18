using System.Net.Http.Json;
using FoodCommerce.Api.Infrastructure;

namespace FoodCommerce.IntegrationTests.Infrastructure;

internal static class HttpClientTestExtensions
{
    public static async Task<T?> GetJsonWithBearerAsync<T>(
        this HttpClient client,
        string url,
        string? accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(RequireCsrfHeaderAttribute.HeaderName, RequireCsrfHeaderAttribute.ExpectedValue);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }
}