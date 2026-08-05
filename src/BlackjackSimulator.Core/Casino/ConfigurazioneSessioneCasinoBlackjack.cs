using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Casino;

public sealed record ConfigurazioneSessioneCasinoBlackjack
{
    public ConfigurazioneSessioneCasinoBlackjack(
        int numeroRound,
        int seed,
        ConfigurazioneSabot configurazioneSabot,
        RegoleCasinoBlackjack regole,
        IEnumerable<ConfigurazioneGiocatoreCasinoBlackjack> giocatori,
        double livelloConfidenza = 0.95)
    {
        if (numeroRound <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroRound));
        }

        ArgumentNullException.ThrowIfNull(configurazioneSabot);
        ArgumentNullException.ThrowIfNull(regole);
        ArgumentNullException.ThrowIfNull(giocatori);
        configurazioneSabot.Valida();

        ConfigurazioneGiocatoreCasinoBlackjack[] elenco = giocatori.ToArray();
        if (elenco.Length is < 1 or > RoundTavoloBlackjack.NumeroMassimoPostazioni)
        {
            throw new ArgumentOutOfRangeException(nameof(giocatori));
        }

        if (elenco.Select(giocatore => giocatore.Nome)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != elenco.Length)
        {
            throw new ArgumentException("I nomi dei giocatori devono essere univoci.", nameof(giocatori));
        }

        if (!double.IsFinite(livelloConfidenza) || livelloConfidenza <= 0d || livelloConfidenza >= 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(livelloConfidenza));
        }

        if (!regole.PerfectPairsConsentito && elenco.Any(giocatore => giocatore.PuntataPerfectPairs > 0m))
        {
            throw new ArgumentException("Perfect Pairs non e attiva nelle regole del casino.", nameof(giocatori));
        }

        if (!regole.VentunoPiuTreConsentito && elenco.Any(giocatore => giocatore.PuntataVentunoPiuTre > 0m))
        {
            throw new ArgumentException("21+3 non e attiva nelle regole del casino.", nameof(giocatori));
        }

        NumeroRound = numeroRound;
        Seed = seed;
        ConfigurazioneSabot = configurazioneSabot;
        Regole = regole;
        Giocatori = Array.AsReadOnly(elenco);
        LivelloConfidenza = livelloConfidenza;
    }

    public int NumeroRound { get; }

    public int Seed { get; }

    public ConfigurazioneSabot ConfigurazioneSabot { get; }

    public RegoleCasinoBlackjack Regole { get; }

    public IReadOnlyList<ConfigurazioneGiocatoreCasinoBlackjack> Giocatori { get; }

    public double LivelloConfidenza { get; }
}
