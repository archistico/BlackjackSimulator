using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Reporting;

public sealed class GeneratoreDatasetReportDidattico
{
    public DatasetReportDidattico Genera(ConfigurazioneReportDidattico configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        ConfigurazioneSessioneBlackjack sessione = configurazione.SessionePrincipale;
        var campionatore = new CampionatoreRoundBlackjack(
            sessione.NumeroRound,
            configurazione.MassimoPuntiAndamento);
        var runner = new RunnerSessioneBlackjack();
        RisultatoSessioneBlackjack principale = runner.Esegui(
            sessione,
            CreaStrategia(configurazione.StrategiaPrincipale, sessione.Seed),
            CreaStrategiaPuntata(configurazione),
            campionatore);

        IReadOnlyList<RisultatoDistribuzioneSessione> distribuzione = GeneraDistribuzione(configurazione);
        IReadOnlyList<IntervalloIstogramma> istogramma = CalcolatoreIstogramma.Calcola(
            distribuzione.Select(risultato => (double)risultato.ProfittoGiocatore));
        IReadOnlyList<RisultatoSessioneBlackjack> confrontoStrategie = ConfrontoStrategieBlackjack.Esegui(
            sessione,
            new StrategiaPuntataFissaBlackjack(configurazione.UnitaBase));
        IReadOnlyList<RisultatoSessioneBlackjack> confrontoConteggio = ConfrontoConteggioBlackjack.Esegui(
            sessione,
            configurazione.UnitaBase,
            configurazione.UnitaMassimeSpread);
        IReadOnlyList<RisultatoSessioneBlackjack> confrontoMazzi = ConfrontoNumeroMazziBlackjack.Esegui(
            sessione.NumeroRound,
            sessione.Seed,
            sessione.ConfigurazioneSabot.Penetrazione,
            sessione.RegoleRound,
            configurazione.UnitaBase,
            configurazione.UnitaMassimeSpread,
            sessione.LivelloConfidenza);
        IReadOnlyList<RisultatoConfrontoPenetrazione> confrontoPenetrazione =
            GeneraConfrontoPenetrazione(configurazione);
        (RisultatoSessioneCasinoBlackjack casino, IReadOnlyList<CampioneRoundCasinoBlackjack> andamentoCasino) =
            GeneraAnalisiCasino(configurazione);

        return new DatasetReportDidattico(
            principale,
            campionatore.Campioni,
            distribuzione,
            istogramma,
            confrontoStrategie,
            confrontoConteggio,
            confrontoMazzi,
            confrontoPenetrazione,
            casino,
            andamentoCasino);
    }

    private static IReadOnlyList<RisultatoDistribuzioneSessione> GeneraDistribuzione(
        ConfigurazioneReportDidattico configurazione)
    {
        var risultati = new List<RisultatoDistribuzioneSessione>(configurazione.NumeroSessioniDistribuzione);
        var runner = new RunnerSessioneBlackjack();
        ConfigurazioneSessioneBlackjack baseSessione = configurazione.SessionePrincipale;

        for (int indice = 0; indice < configurazione.NumeroSessioniDistribuzione; indice++)
        {
            int seed = DerivaSeed(baseSessione.Seed, indice + 1);
            var sessione = new ConfigurazioneSessioneBlackjack(
                configurazione.RoundPerSessioneDistribuzione,
                seed,
                baseSessione.ConfigurazioneSabot,
                baseSessione.RegoleRound,
                baseSessione.LivelloConfidenza);
            RisultatoSessioneBlackjack risultato = runner.Esegui(
                sessione,
                CreaStrategia(configurazione.StrategiaPrincipale, seed),
                CreaStrategiaPuntata(configurazione));
            risultati.Add(new RisultatoDistribuzioneSessione(
                indice + 1,
                seed,
                risultato.ProfittoGiocatore,
                risultato.Rtp,
                risultato.MargineBancoOsservato,
                risultato.MediaProfittoPerRound));
        }

        return risultati.AsReadOnly();
    }

    private static IReadOnlyList<RisultatoConfrontoPenetrazione> GeneraConfrontoPenetrazione(
        ConfigurazioneReportDidattico configurazione)
    {
        double[] penetrazioni = [0.50d, 0.65d, 0.75d, 0.85d];
        ConfigurazioneSessioneBlackjack baseSessione = configurazione.SessionePrincipale;
        var runner = new RunnerSessioneBlackjack();
        return Array.AsReadOnly(penetrazioni.Select(penetrazione =>
        {
            var sessione = new ConfigurazioneSessioneBlackjack(
                baseSessione.NumeroRound,
                baseSessione.Seed,
                BlackjackSimulator.Core.Cards.ConfigurazioneSabot.BlackjackStandard(
                    baseSessione.ConfigurazioneSabot.NumeroMazzi,
                    penetrazione),
                baseSessione.RegoleRound,
                baseSessione.LivelloConfidenza);
            RisultatoSessioneBlackjack risultato = runner.Esegui(
                sessione,
                new StrategiaConteggioHiLoBlackjack(),
                new StrategiaPuntataSpreadHiLoBlackjack(
                    configurazione.UnitaBase,
                    configurazione.UnitaMassimeSpread));
            return new RisultatoConfrontoPenetrazione(penetrazione, risultato);
        }).ToArray());
    }

    private static (RisultatoSessioneCasinoBlackjack Risultato, IReadOnlyList<CampioneRoundCasinoBlackjack> Andamento) GeneraAnalisiCasino(
        ConfigurazioneReportDidattico configurazione)
    {
        ConfigurazioneSessioneBlackjack baseSessione = configurazione.SessionePrincipale;
        RegoleCasinoBlackjack regole = RegoleCasinoBlackjack.DidatticheStandard(baseSessione.RegoleRound);
        var giocatori = new List<ConfigurazioneGiocatoreCasinoBlackjack>(configurazione.NumeroGiocatoriCasino);

        for (int indice = 0; indice < configurazione.NumeroGiocatoriCasino; indice++)
        {
            IStrategiaAssicurazioneBlackjack assicurazione = (indice % 3) switch
            {
                0 => new StrategiaAssicurazioneSempreBlackjack(),
                1 => new StrategiaAssicurazioneHiLoBlackjack(),
                _ => new StrategiaAssicurazioneMaiBlackjack()
            };
            giocatori.Add(new ConfigurazioneGiocatoreCasinoBlackjack(
                $"Postazione {indice + 1}",
                new StrategiaBaseBlackjack(),
                new StrategiaPuntataFissaBlackjack(configurazione.UnitaBase),
                assicurazione,
                configurazione.PuntataPerfectPairs,
                configurazione.PuntataVentunoPiuTre));
        }

        var sessioneCasino = new ConfigurazioneSessioneCasinoBlackjack(
            baseSessione.NumeroRound,
            unchecked(baseSessione.Seed ^ 0x6A09E667),
            baseSessione.ConfigurazioneSabot,
            regole,
            giocatori,
            baseSessione.LivelloConfidenza);
        var campionatore = new CampionatoreRoundCasinoBlackjack(
            baseSessione.NumeroRound,
            configurazione.MassimoPuntiAndamento);
        RisultatoSessioneCasinoBlackjack risultato =
            new RunnerSessioneCasinoBlackjack().Esegui(sessioneCasino, campionatore);
        return (risultato, campionatore.Campioni);
    }

    private static IStrategiaGiocoBlackjack CreaStrategia(
        TipoStrategiaReportDidattico tipo,
        int seed) =>
        tipo switch
        {
            TipoStrategiaReportDidattico.Base => new StrategiaBaseBlackjack(),
            TipoStrategiaReportDidattico.Ingenua => new StrategiaIngenuaBlackjack(),
            TipoStrategiaReportDidattico.Casuale => new StrategiaCasualeBlackjack(new Random(seed ^ 0x4B1AC)),
            TipoStrategiaReportDidattico.ConteggioHiLo => new StrategiaConteggioHiLoBlackjack(),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };

    private static IStrategiaPuntataBlackjack CreaStrategiaPuntata(
        ConfigurazioneReportDidattico configurazione) =>
        configurazione.StrategiaPrincipale == TipoStrategiaReportDidattico.ConteggioHiLo
            ? new StrategiaPuntataSpreadHiLoBlackjack(
                configurazione.UnitaBase,
                configurazione.UnitaMassimeSpread)
            : new StrategiaPuntataFissaBlackjack(configurazione.UnitaBase);

    private static int DerivaSeed(int seedBase, int indice) =>
        unchecked(seedBase + (indice * 104729));
}
