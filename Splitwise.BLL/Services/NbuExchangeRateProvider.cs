using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;

namespace Splitwise.BLL.Services;

public class NbuOptions
{
    // Значення за замовчуванням; перевизначається в appsettings.json (секція "Nbu")
    public string BaseUrl { get; set; } = "https://bank.gov.ua/NBUStatService/v1/statdirectory/";
}

public static class CurrencyDefaults
{
    public const string Group = "UAH";
}

internal sealed record NbuRate(decimal Rate, string? Cc);

public class NbuExchangeRateProvider(
    HttpClient http,
    IMemoryCache cache,
    IOptions<NbuOptions> options,
    TimeProvider time) : IExchangeRateProvider
{
    private const string Hryvnia = "UAH";

    public async Task<decimal> GetRateAsync(string from, string to, DateOnly date, CancellationToken ct = default)
    {
        if (date == default)
            throw new BusinessRuleException("Exchange rate date is not valid.");

        from = from.Trim().ToUpperInvariant();
        to = to.Trim().ToUpperInvariant();

        if (from == to) return 1m;

        // Кешуємо "гривень за 1 одиницю" по (валюта, дата), крос-курс рахуємо через гривню
        var fromUah = await GetUahPerUnitAsync(from, date, ct);
        var toUah = await GetUahPerUnitAsync(to, date, ct);

        return Math.Round(fromUah / toUah, 6, MidpointRounding.AwayFromZero);
    }

    private async Task<decimal> GetUahPerUnitAsync(string code, DateOnly date, CancellationToken ct)
    {
        if (code == Hryvnia) return 1m;

        var key = $"nbu:{code}:{date:yyyyMMdd}";
        if (cache.TryGetValue(key, out decimal cached)) return cached;

        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/exchange?valcode={Uri.EscapeDataString(code)}&date={date:yyyyMMdd}&json";

        List<NbuRate>? rates;
        try
        {
            rates = await http.GetFromJsonAsync<List<NbuRate>>(url, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            throw new ExchangeRateUnavailableException(
                "The NBU exchange rate service is unavailable. Please try again later.");
        }

        // НБУ повертає [] і для невідомої валюти, і для дати без курсу
        if (rates is null || rates.Count == 0 || rates[0].Rate <= 0)
            throw new BusinessRuleException($"No NBU exchange rate for {code} on {date:yyyy-MM-dd}.");

        var rate = rates[0].Rate;

        // Минулі дати не змінюються -> надовго; сьогоднішній курс -> на годину
        var ttl = date < KyivClock.Today(time) ? TimeSpan.FromDays(7) : TimeSpan.FromHours(1);
        cache.Set(key, rate, ttl);

        return rate;
    }
}
