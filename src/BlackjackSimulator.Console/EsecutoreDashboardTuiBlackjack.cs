using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.ConsoleApp;

internal static class EsecutoreDashboardTuiBlackjack
{
    public static RisultatoDashboardTuiBlackjack Esegui(ConfigurazioneDashboardTuiBlackjack configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        return configurazione.Tipo == TipoDashboardTuiBlackjack.Casino
            ? EseguiCasino(configurazione)
            : EseguiSessioni(configurazione);
    }

    public static void EsportaCsv(string percorso, RisultatoDashboardTuiBlackjack risultato)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        ArgumentNullException.ThrowIfNull(risultato);
        if (risultato.Casino is not null)
        {
            EsportatoreCsvCasinoBlackjack.Scrivi(percorso, risultato.Casino);
            return;
        }

        if (risultato.Sessioni.Count == 0)
        {
            throw new InvalidOperationException("La dashboard non contiene risultati esportabili.");
        }

        EsportatoreCsvSessioniBlackjack.Scrivi(percorso, risultato.Sessioni);
    }

    public static string CreaNomeFilePredefinito(TipoDashboardTuiBlackjack tipo) =>
        $"blackjack-dashboard-{tipo.ToString().ToLowerInvariant()}.csv";

    private static RisultatoDashboardTuiBlackjack EseguiSessioni(
        ConfigurazioneDashboardTuiBlackjack configurazione)
    {
        var configurazioneSessione = new ConfigurazioneSessioneBlackjack(
            configurazione.NumeroRound,
            configurazione.Seed,
            configurazione.ConfigurazioneSabot,
            configurazione.RegoleRound,
            configurazione.LivelloConfidenza);
        IReadOnlyList<RisultatoSessioneBlackjack> risultati = configurazione.Tipo switch
        {
            TipoDashboardTuiBlackjack.Sessione =>
            [
                new RunnerSessioneBlackjack().Esegui(
                    configurazioneSessione,
                    CreaStrategia(configurazione.Strategia, configurazione.Seed),
                    CreaStrategiaPuntata(
                        configurazione.Strategia,
                        configurazione.Puntata,
                        configurazione.UnitaMassimeSpread))
            ],
            TipoDashboardTuiBlackjack.ConfrontoStrategie =>
                ConfrontoStrategieBlackjack.Esegui(
                    configurazioneSessione,
                    new StrategiaPuntataFissaBlackjack(configurazione.Puntata)),
            TipoDashboardTuiBlackjack.ConfrontoConteggio =>
                ConfrontoConteggioBlackjack.Esegui(
                    configurazioneSessione,
                    configurazione.Puntata,
                    configurazione.UnitaMassimeSpread),
            TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi =>
                ConfrontoNumeroMazziBlackjack.Esegui(
                    configurazione.NumeroRound,
                    configurazione.Seed,
                    configurazione.ConfigurazioneSabot.Penetrazione,
                    configurazione.RegoleRound,
                    configurazione.Puntata,
                    configurazione.UnitaMassimeSpread,
                    configurazione.LivelloConfidenza),
            _ => throw new ArgumentOutOfRangeException(
                nameof(configurazione),
                configurazione.Tipo,
                "Tipo di dashboard non supportato per le sessioni.")
        };
        IReadOnlyList<RigaDashboardTuiBlackjack> righe =
            PresentatoreDashboardTuiBlackjack.CreaRigheSessioni(configurazione.Tipo, risultati);
        return new RisultatoDashboardTuiBlackjack(configurazione, righe, risultati, null);
    }

    private static RisultatoDashboardTuiBlackjack EseguiCasino(
        ConfigurazioneDashboardTuiBlackjack configurazione)
    {
        var regoleCasino = RegoleCasinoBlackjack.DidatticheStandard(configurazione.RegoleRound);
        var giocatori = new List<ConfigurazioneGiocatoreCasinoBlackjack>(configurazione.NumeroGiocatori);
        for (int indice = 0; indice < configurazione.NumeroGiocatori; indice++)
        {
            int seedGiocatore = configurazione.Seed ^ ((indice + 1) * 7919);
            IStrategiaGiocoBlackjack strategiaGioco =
                CreaStrategia(configurazione.Strategia, seedGiocatore);
            giocatori.Add(new ConfigurazioneGiocatoreCasinoBlackjack(
                $"Giocatore {indice + 1}",
                strategiaGioco,
                CreaStrategiaPuntata(
                    configurazione.Strategia,
                    configurazione.Puntata,
                    configurazione.UnitaMassimeSpread),
                CreaStrategiaAssicurazione(configurazione.Assicurazione),
                configurazione.PuntataPerfectPairs,
                configurazione.PuntataVentunoPiuTre));
        }

        var configurazioneCasino = new ConfigurazioneSessioneCasinoBlackjack(
            configurazione.NumeroRound,
            configurazione.Seed,
            configurazione.ConfigurazioneSabot,
            regoleCasino,
            giocatori,
            configurazione.LivelloConfidenza);
        RisultatoSessioneCasinoBlackjack risultato =
            new RunnerSessioneCasinoBlackjack().Esegui(configurazioneCasino);
        IReadOnlyList<RigaDashboardTuiBlackjack> righe =
            PresentatoreDashboardTuiBlackjack.CreaRigheCasino(risultato);
        return new RisultatoDashboardTuiBlackjack(configurazione, righe, [], risultato);
    }

    private static IStrategiaGiocoBlackjack CreaStrategia(
        TipoStrategiaConsole tipo,
        int seed) =>
        tipo switch
        {
            TipoStrategiaConsole.Base => new StrategiaBaseBlackjack(),
            TipoStrategiaConsole.Ingenua => new StrategiaIngenuaBlackjack(),
            TipoStrategiaConsole.Casuale => new StrategiaCasualeBlackjack(new Random(seed ^ 0x4B1AC)),
            TipoStrategiaConsole.Conteggio => new StrategiaConteggioHiLoBlackjack(),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };

    private static IStrategiaAssicurazioneBlackjack CreaStrategiaAssicurazione(
        TipoAssicurazioneConsole tipo) =>
        tipo switch
        {
            TipoAssicurazioneConsole.Mai => new StrategiaAssicurazioneMaiBlackjack(),
            TipoAssicurazioneConsole.Sempre => new StrategiaAssicurazioneSempreBlackjack(),
            TipoAssicurazioneConsole.Conteggio => new StrategiaAssicurazioneHiLoBlackjack(),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };

    private static IStrategiaPuntataBlackjack CreaStrategiaPuntata(
        TipoStrategiaConsole tipo,
        decimal unitaBase,
        int unitaMassime) =>
        tipo == TipoStrategiaConsole.Conteggio
            ? new StrategiaPuntataSpreadHiLoBlackjack(unitaBase, unitaMassime)
            : new StrategiaPuntataFissaBlackjack(unitaBase);
}
