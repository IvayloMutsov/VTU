using System.Net.Http.Json;
using Verdant.Contracts;

namespace Verdant.Web.Services;

public sealed record ApiResult<T>(T? Value, ApiError? Error)
{
    public bool Ok => Error is null;
}

/// <summary>Typed HTTP client for Verdant.Api. Failures come back as ApiResult errors, never as exceptions.</summary>
public sealed class VerdantApiClient(HttpClient http)
{
    public Task<ApiResult<List<AccountDto>>> GetAccountsAsync(CancellationToken ct = default) =>
        SendAsync<List<AccountDto>>(HttpMethod.Get, "api/accounts", null, null, ct);

    public Task<ApiResult<AccountDto>> GetAccountAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<AccountDto>(HttpMethod.Get, $"api/accounts/{id}", null, null, ct);

    public Task<ApiResult<List<LedgerEntryDto>>> GetEntriesAsync(Guid id, CancellationToken ct = default) =>
        SendAsync<List<LedgerEntryDto>>(HttpMethod.Get, $"api/accounts/{id}/entries", null, null, ct);

    public Task<ApiResult<AccountDto>> OpenAccountAsync(OpenAccountRequest request, CancellationToken ct = default) =>
        SendAsync<AccountDto>(HttpMethod.Post, "api/accounts", request, null, ct);

    public Task<ApiResult<TransferResultDto>> DepositAsync(Guid accountId, DepositRequest request, CancellationToken ct = default) =>
        SendAsync<TransferResultDto>(HttpMethod.Post, $"api/accounts/{accountId}/deposits", request, null, ct);

    public Task<ApiResult<TransferResultDto>> TransferAsync(TransferRequest request, string idempotencyKey, CancellationToken ct = default) =>
        SendAsync<TransferResultDto>(HttpMethod.Post, "api/transfers", request, idempotencyKey, ct);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method, string url, object? body, string? idempotencyKey, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType(), options: VerdantJson.Options);
            }

            if (idempotencyKey is not null)
            {
                request.Headers.Add("Idempotency-Key", idempotencyKey);
            }

            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(VerdantJson.Options, ct);
                return new ApiResult<T>(value, null);
            }

            return new ApiResult<T>(default, await ReadErrorAsync(response, ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return new ApiResult<T>(default, new ApiError("api_unreachable", "The banking service is not responding. Check that Verdant.Api is running."));
        }
    }

    private static async Task<ApiError> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ApiError>(VerdantJson.Options, ct);
            if (error is not null && !string.IsNullOrWhiteSpace(error.Message))
            {
                return error;
            }
        }
        catch (Exception)
        {
            // fall through to the generic error
        }

        return new ApiError("unexpected_error", $"The banking service returned {(int)response.StatusCode}.");
    }
}
