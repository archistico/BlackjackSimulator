namespace BlackjackSimulator.Probability.Execution;

/// <summary>
/// Limiti opzionali applicati a una singola esecuzione del motore esatto.
/// Il conteggio comprende tutte le nuove voci inserite nelle cache locali del calcolo,
/// incluse le distribuzioni del banco richieste dai calcolatori del giocatore e dello Split.
/// </summary>
public sealed class VincoliCalcoloProbabilitaBlackjack
{
    public static VincoliCalcoloProbabilitaBlackjack NessunLimite { get; } = new();

    public VincoliCalcoloProbabilitaBlackjack(
        int? massimoStatiMemorizzati = null,
        CancellationToken cancellationToken = default)
    {
        if (massimoStatiMemorizzati is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massimoStatiMemorizzati),
                massimoStatiMemorizzati,
                "Il limite degli stati deve essere positivo quando specificato.");
        }

        MassimoStatiMemorizzati = massimoStatiMemorizzati;
        CancellationToken = cancellationToken;
    }

    public int? MassimoStatiMemorizzati { get; }

    public CancellationToken CancellationToken { get; }
}

public sealed class BudgetCalcoloProbabilitaSuperatoException : InvalidOperationException
{
    internal BudgetCalcoloProbabilitaSuperatoException(int limite, int statiGiaMemorizzati)
        : base($"Budget del calcolo esatto superato: limite={limite}, stati gia memorizzati={statiGiaMemorizzati}.")
    {
        Limite = limite;
        StatiGiaMemorizzati = statiGiaMemorizzati;
    }

    public int Limite { get; }

    public int StatiGiaMemorizzati { get; }
}

internal sealed class ControlloCalcoloProbabilitaBlackjack
{
    private readonly int? _massimoStatiMemorizzati;
    private readonly CancellationToken _cancellationToken;
    private int _statiMemorizzati;

    public ControlloCalcoloProbabilitaBlackjack(VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(vincoli);
        _massimoStatiMemorizzati = vincoli.MassimoStatiMemorizzati;
        _cancellationToken = vincoli.CancellationToken;
    }

    public int StatiMemorizzati => _statiMemorizzati;

    public void VerificaAnnullamento() => _cancellationToken.ThrowIfCancellationRequested();

    public void RegistraNuovoStato()
    {
        VerificaAnnullamento();

        if (_massimoStatiMemorizzati.HasValue &&
            _statiMemorizzati >= _massimoStatiMemorizzati.Value)
        {
            throw new BudgetCalcoloProbabilitaSuperatoException(
                _massimoStatiMemorizzati.Value,
                _statiMemorizzati);
        }

        _statiMemorizzati = checked(_statiMemorizzati + 1);
    }
}
