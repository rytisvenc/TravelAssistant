namespace TravelAssistant.Services;

// Skirtas vienai WPF skilčiai: naujas pasirinkimas atšaukia ankstesnį darbą.
// Naudoti iš sąsajos gijos, rezultatą rodyti tik gavus IsCurrent == true.
public sealed class LatestRequest : IDisposable
{
    private CancellationTokenSource? active;
    private long version;
    public bool IsBusy => active is not null;

    public (long Version, CancellationToken Token) Begin()
    {
        Cancel();
        active = new CancellationTokenSource();
        return (version, active.Token);
    }

    public bool IsCurrent(long requestVersion) => active is not null && requestVersion == version;

    public void Complete(long requestVersion)
    {
        if (IsCurrent(requestVersion))
        {
            active!.Dispose();
            active = null;
        }
    }

    public void Cancel()
    {
        version++;
        active?.Cancel();
        active?.Dispose();
        active = null;
    }

    public void Dispose() => Cancel();
}
