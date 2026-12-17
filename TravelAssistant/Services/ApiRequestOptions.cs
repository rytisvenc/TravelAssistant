namespace TravelAssistant.Services;

public sealed record ApiRequestOptions(TimeSpan CacheDuration, TimeSpan MinimumInterval, TimeSpan RequestTimeout)
{
    // Pradinės aplikacijos nuostatos; intervalus būtina suderinti su realios paskyros kvotomis integracijos etape.
    public static ApiRequestOptions Countries => new(TimeSpan.FromHours(24), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(15));
    public static ApiRequestOptions Weather => new(TimeSpan.FromMinutes(10), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(15));
    public static ApiRequestOptions Currency => new(TimeSpan.FromHours(1), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(15));
}
