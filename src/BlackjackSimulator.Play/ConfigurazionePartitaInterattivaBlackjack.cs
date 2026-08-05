using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Play;

public sealed record ConfigurazionePartitaInterattivaBlackjack
{
    public ConfigurazionePartitaInterattivaBlackjack(
        string nomeGiocatore,
        int seed,
        ConfigurazioneSabot configurazioneSabot,
        RegoleCasinoBlackjack regole,
        decimal saldoIniziale,
        decimal puntataPredefinita,
        int? numeroMassimoRound = null,
        ConfigurazioneAssistenteBlackjack? assistente = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeGiocatore);
        ArgumentNullException.ThrowIfNull(configurazioneSabot);
        ArgumentNullException.ThrowIfNull(regole);
        configurazioneSabot.Valida();

        if (configurazioneSabot.JollyPerMazzo != 0)
        {
            throw new ArgumentException("La partita Blackjack non puo contenere jolly.", nameof(configurazioneSabot));
        }

        if (saldoIniziale <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(saldoIniziale));
        }

        if (puntataPredefinita <= 0m || puntataPredefinita > saldoIniziale)
        {
            throw new ArgumentOutOfRangeException(
                nameof(puntataPredefinita),
                "La puntata predefinita deve essere positiva e non superare il saldo iniziale.");
        }

        if (numeroMassimoRound is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroMassimoRound));
        }

        NomeGiocatore = nomeGiocatore.Trim();
        Seed = seed;
        ConfigurazioneSabot = configurazioneSabot;
        Regole = regole;
        SaldoIniziale = saldoIniziale;
        PuntataPredefinita = puntataPredefinita;
        NumeroMassimoRound = numeroMassimoRound;
        Assistente = assistente ?? ConfigurazioneAssistenteBlackjack.Disattivata;
    }

    public string NomeGiocatore { get; }

    public int Seed { get; }

    public ConfigurazioneSabot ConfigurazioneSabot { get; }

    public RegoleCasinoBlackjack Regole { get; }

    public decimal SaldoIniziale { get; }

    public decimal PuntataPredefinita { get; }

    public int? NumeroMassimoRound { get; }

    public ConfigurazioneAssistenteBlackjack Assistente { get; }
}
