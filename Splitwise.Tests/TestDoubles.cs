using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;

namespace Splitwise.Tests;

// Підмінений провайдер курсів (без HTTP)
public class FakeRateProvider : IExchangeRateProvider
{
    public decimal Rate { get; set; } = 1m;
    public bool Fail { get; set; }
    public int Calls { get; private set; }
    public DateOnly? LastDate { get; private set; }

    public Task<decimal> GetRateAsync(string from, string to, DateOnly date, CancellationToken ct = default)
    {
        Calls++;
        LastDate = date;
        if (Fail) throw new ExchangeRateUnavailableException("NBU is down");
        return Task.FromResult(Rate);
    }
}

// Фіксований "поточний час"
public class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

// Підмінений HttpMessageHandler: справжній НБУ не викликається
public class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public List<string> Urls { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Calls++;
        Urls.Add(request.RequestUri!.ToString());
        return Task.FromResult(responder(request));
    }
}
