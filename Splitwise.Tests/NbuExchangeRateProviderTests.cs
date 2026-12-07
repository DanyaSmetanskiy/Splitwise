using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;

namespace Splitwise.Tests;

public class NbuExchangeRateProviderTests
{
    private static readonly DateOnly PastDate = new(2026, 11, 27);

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Rate(string cc, decimal rate) => Json(
        "[{\"r030\":978,\"txt\":\"x\",\"rate\":" + rate.ToString(CultureInfo.InvariantCulture) +
        ",\"cc\":\"" + cc + "\",\"exchangedate\":\"27.11.2026\"}]");

    private static NbuExchangeRateProvider Create(StubHandler handler) => new(
        new HttpClient(handler),
        new MemoryCache(new MemoryCacheOptions()),
        Options.Create(new NbuOptions()),
        TimeProvider.System);

    private static StubHandler Rates(decimal eur, decimal usd) => new(req =>
    {
        var url = req.RequestUri!.ToString();
        if (url.Contains("valcode=EUR")) return Rate("EUR", eur);
        if (url.Contains("valcode=USD")) return Rate("USD", usd);
        return Json("[]");
    });

    [Fact]
    public async Task ForeignToUah_ParsesRate_AndBuildsUrl()
    {
        var handler = Rates(49.4942m, 40m);

        var rate = await Create(handler).GetRateAsync("EUR", "UAH", PastDate);

        Assert.Equal(49.4942m, rate);
        Assert.Equal(1, handler.Calls);
        Assert.Contains("valcode=EUR", handler.Urls[0]);
        Assert.Contains("date=20261127", handler.Urls[0]);
        Assert.StartsWith("https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange", handler.Urls[0]);
    }

    [Fact]
    public async Task UahToForeign_CallsNbuOnlyForTheForeignCurrency()
    {
        var handler = Rates(50m, 40m);

        var rate = await Create(handler).GetRateAsync("UAH", "EUR", PastDate);

        Assert.Equal(0.02m, rate);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task CrossRate_GoesThroughHryvnia_RoundedToSixDigits()
    {
        var handler = Rates(40m, 30m);

        var rate = await Create(handler).GetRateAsync("EUR", "USD", PastDate);

        Assert.Equal(1.333333m, rate); // 40 / 30
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task SameCurrency_NoHttpCall()
    {
        var handler = Rates(40m, 30m);

        var rate = await Create(handler).GetRateAsync("EUR", "eur", PastDate);

        Assert.Equal(1m, rate);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task EmptyResponse_ThrowsBusinessRule_WithCurrencyAndDate()
    {
        var handler = new StubHandler(_ => Json("[]"));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Create(handler).GetRateAsync("XXX", "UAH", PastDate));

        Assert.Contains("XXX", ex.Message);
        Assert.Contains("2026-11-27", ex.Message);
    }

    [Fact]
    public async Task DefaultDate_NeverReachesNbu()
    {
        var handler = Rates(40m, 30m);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Create(handler).GetRateAsync("EUR", "UAH", default));

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task SecondCall_ComesFromCache()
    {
        var handler = Rates(40m, 30m);
        var provider = Create(handler);

        var first = await provider.GetRateAsync("EUR", "UAH", PastDate);
        var second = await provider.GetRateAsync("EUR", "UAH", PastDate);

        Assert.Equal(first, second);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Cache_IsPerCurrency_SoEurIsSharedBetweenPairs()
    {
        var handler = Rates(40m, 30m);
        var provider = Create(handler);

        await provider.GetRateAsync("EUR", "UAH", PastDate);
        await provider.GetRateAsync("EUR", "USD", PastDate); // EUR з кешу, нова лише USD

        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task ServerError_ThrowsExchangeRateUnavailable()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<ExchangeRateUnavailableException>(() =>
            Create(handler).GetRateAsync("EUR", "UAH", PastDate));
    }

    [Fact]
    public async Task NetworkFailure_ThrowsExchangeRateUnavailable()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("no network"));

        await Assert.ThrowsAsync<ExchangeRateUnavailableException>(() =>
            Create(handler).GetRateAsync("EUR", "UAH", PastDate));
    }
}
