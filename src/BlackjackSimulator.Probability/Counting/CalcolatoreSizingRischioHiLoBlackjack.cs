using System.Globalization;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Confronta moltiplicatori espliciti di uno spread rispetto a un vincolo di rischio scelto.
/// La selezione e condizionata a modello, orizzonte, seed e griglia dichiarati: non e una
/// raccomandazione universale e non ricerca automaticamente uno spread continuo ottimale.
/// </summary>
public sealed class CalcolatoreSizingRischioHiLoBlackjack
{
    private const double Tolleranza = 1e-12;
    private const string IpotesiModello =
        "Sizing su griglia discreta di moltiplicatori. Ogni candidato usa gli stessi seed e percorsi gaussiani M15.2; " +
        "la selezione massimizza il profitto atteso tra i candidati che rispettano il criterio di rischio dichiarato. " +
        "Il riferimento Kelly e una approssimazione browniana locale basata sui primi due momenti, non una garanzia, " +
        "non include code reali, dipendenza seriale, limiti del tavolo o utilita personale e non e una raccomandazione finanziaria.";

    private readonly CalcolatoreRischioBankrollHiLoBlackjack _calcolatoreRischio = new();

    public RisultatoSizingRischioHiLoBlackjack Calcola(
        RisultatoVarianzaSpreadHiLoBlackjack spreadBase,
        RichiestaSizingRischioHiLoBlackjack richiesta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spreadBase);
        ArgumentNullException.ThrowIfNull(richiesta);
        VerificaSpread(spreadBase);

        var candidati = new List<RisultatoCandidatoSizingRischioHiLoBlackjack>(
            richiesta.MoltiplicatoriSpread.Count);
        foreach (double moltiplicatore in richiesta.MoltiplicatoriSpread)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RisultatoVarianzaSpreadHiLoBlackjack spreadScalato = ScalaSpread(spreadBase, moltiplicatore);
            var richiestaRischio = new RichiestaAnalisiRischioBankrollHiLoBlackjack(
                richiesta.BankrollIniziale,
                richiesta.NumeroOsservazioni,
                richiesta.NumeroSimulazioni,
                richiesta.Seed,
                richiesta.SogliaRovina);
            RisultatoRischioBankrollHiLoBlackjack rischio = _calcolatoreRischio.Calcola(
                spreadScalato,
                richiestaRischio,
                cancellationToken);
            double metrica = SelezionaMetrica(rischio, richiesta.Criterio);
            double margine = richiesta.ProbabilitaRovinaMassima - metrica;
            candidati.Add(new RisultatoCandidatoSizingRischioHiLoBlackjack(
                moltiplicatore,
                spreadScalato,
                rischio,
                metrica,
                margine,
                margine >= -Tolleranza,
                spreadScalato.ProfittoAttesoPerOsservazione * richiesta.NumeroOsservazioni,
                spreadScalato.UnitaMedie,
                spreadScalato.UnitaMedie / richiesta.BankrollIniziale));
        }

        RisultatoCandidatoSizingRischioHiLoBlackjack? selezionato = candidati
            .Where(candidato => candidato.RispettaVincolo)
            .OrderByDescending(candidato => candidato.ProfittoAttesoOrizzonte)
            .ThenBy(candidato => candidato.MetricaRischioUsata)
            .ThenBy(candidato => candidato.MoltiplicatoreSpread)
            .FirstOrDefault();

        string motivazione = selezionato is null
            ? "Nessun moltiplicatore della griglia rispetta il vincolo di rischio dichiarato."
            : string.Create(
                CultureInfo.InvariantCulture,
                $"Selezionato x{selezionato.MoltiplicatoreSpread:0.####}: massimo profitto atteso tra i candidati ammissibili secondo {richiesta.Criterio}.");

        return new RisultatoSizingRischioHiLoBlackjack(
            spreadBase,
            richiesta,
            candidati,
            selezionato,
            CalcolaMoltiplicatoreKellyBrowniano(spreadBase, richiesta.CapitaleARischio),
            motivazione,
            IpotesiModello);
    }

    public static RisultatoVarianzaSpreadHiLoBlackjack ScalaSpread(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        double moltiplicatore)
    {
        ArgumentNullException.ThrowIfNull(spread);
        VerificaSpread(spread);
        if (!double.IsFinite(moltiplicatore) || moltiplicatore < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatore));
        }

        double quadrato = moltiplicatore * moltiplicatore;
        double unitaMedie = spread.UnitaMedie * moltiplicatore;
        double varianza = spread.VarianzaProfittoPerOsservazione * quadrato;
        double deviazione = spread.DeviazioneStandardProfittoPerOsservazione * moltiplicatore;
        double secondoMomentoUnita = spread.SecondoMomentoUnita * quadrato;
        double mediaProfitto = spread.ProfittoAttesoPerOsservazione * moltiplicatore;
        double secondoMomentoProfitto = spread.SecondoMomentoProfittoPerOsservazione * quadrato;
        if (!double.IsFinite(quadrato) || !double.IsFinite(unitaMedie) ||
            !double.IsFinite(varianza) || !double.IsFinite(deviazione) ||
            !double.IsFinite(secondoMomentoUnita) || !double.IsFinite(mediaProfitto) ||
            !double.IsFinite(secondoMomentoProfitto))
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatore), "Il moltiplicatore causa overflow nei momenti dello spread.");
        }

        return new RisultatoVarianzaSpreadHiLoBlackjack(
            string.Create(CultureInfo.InvariantCulture, $"{spread.NomeSpread} x{moltiplicatore:0.####}"),
            unitaMedie,
            secondoMomentoUnita,
            mediaProfitto,
            secondoMomentoProfitto,
            varianza,
            deviazione,
            unitaMedie == 0d ? 0d : varianza / unitaMedie,
            unitaMedie == 0d ? 0d : deviazione / unitaMedie,
            moltiplicatore == 0d || Math.Abs(spread.ProfittoAttesoPerOsservazione) <= 1e-15
                ? double.PositiveInfinity
                : spread.RapportoDeviazioneSuProfittoAtteso);
    }

    public static double? CalcolaMoltiplicatoreKellyBrowniano(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        double capitaleARischio)
    {
        ArgumentNullException.ThrowIfNull(spread);
        VerificaSpread(spread);
        if (!double.IsFinite(capitaleARischio) || capitaleARischio <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(capitaleARischio));
        }

        if (spread.ProfittoAttesoPerOsservazione <= 0d ||
            spread.VarianzaProfittoPerOsservazione <= 0d)
        {
            return null;
        }

        return spread.ProfittoAttesoPerOsservazione * capitaleARischio /
            spread.VarianzaProfittoPerOsservazione;
    }

    private static void VerificaSpread(RisultatoVarianzaSpreadHiLoBlackjack spread)
    {
        double tolleranzaMomenti = 1e-9 * Math.Max(
            1d,
            Math.Max(Math.Abs(spread.SecondoMomentoProfittoPerOsservazione),
                Math.Abs(spread.VarianzaProfittoPerOsservazione)));
        if (string.IsNullOrWhiteSpace(spread.NomeSpread) ||
            !double.IsFinite(spread.UnitaMedie) || spread.UnitaMedie < 0d ||
            !double.IsFinite(spread.SecondoMomentoUnita) || spread.SecondoMomentoUnita < 0d ||
            !double.IsFinite(spread.ProfittoAttesoPerOsservazione) ||
            !double.IsFinite(spread.SecondoMomentoProfittoPerOsservazione) ||
            spread.SecondoMomentoProfittoPerOsservazione < 0d ||
            !double.IsFinite(spread.VarianzaProfittoPerOsservazione) ||
            spread.VarianzaProfittoPerOsservazione < 0d ||
            !double.IsFinite(spread.DeviazioneStandardProfittoPerOsservazione) ||
            spread.DeviazioneStandardProfittoPerOsservazione < 0d ||
            Math.Abs(
                spread.SecondoMomentoProfittoPerOsservazione -
                (spread.VarianzaProfittoPerOsservazione +
                    (spread.ProfittoAttesoPerOsservazione * spread.ProfittoAttesoPerOsservazione))) >
                tolleranzaMomenti ||
            Math.Abs(
                (spread.DeviazioneStandardProfittoPerOsservazione *
                    spread.DeviazioneStandardProfittoPerOsservazione) -
                spread.VarianzaProfittoPerOsservazione) > tolleranzaMomenti)
        {
            throw new ArgumentException("I momenti dello spread base non sono validi o coerenti.", nameof(spread));
        }
    }

    internal static double SelezionaMetrica(
        RisultatoRischioBankrollHiLoBlackjack rischio,
        CriterioVincoloRischioSizingHiLoBlackjack criterio) => criterio switch
    {
        CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloNominale =>
            rischio.ProbabilitaRovinaMonteCarlo,
        CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloLimiteSuperiore95 =>
            rischio.Intervallo95ProbabilitaRovinaSuperiore,
        CriterioVincoloRischioSizingHiLoBlackjack.BrownianoOrizzonte =>
            rischio.ProbabilitaRovinaBrownianaOrizzonte,
        _ => throw new ArgumentOutOfRangeException(nameof(criterio))
    };
}
