using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public static class CalcolatoreConfrontoSideBetBlackjack
{
    private const double TolleranzaEvZero = 1e-15d;

    public static RisultatoConfrontoSideBetBlackjack Calcola(
        int numeroMazzi,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        PaytablePerfectPairsBlackjack perfectPairs =
            paytablePerfectPairs ?? PaytablePerfectPairsBlackjack.DidatticaStandard();
        PaytableVentunoPiuTreBlackjack ventunoPiuTre =
            paytableVentunoPiuTre ?? PaytableVentunoPiuTreBlackjack.DidatticaStandard();

        RisultatoAnalisiPerfectPairsBlackjack analisiPerfectPairs =
            CalcolatorePerfectPairsBlackjack.Calcola(numeroMazzi, perfectPairs);
        RisultatoAnalisiVentunoPiuTreBlackjack analisiVentunoPiuTre =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(numeroMazzi, ventunoPiuTre);

        return CreaRisultato(
            $"mazzi-{numeroMazzi}",
            "numeroMazzi",
            numeroMazzi == 1
                ? "Sabot completo da 1 mazzo."
                : $"Sabot completo da {numeroMazzi} mazzi.",
            numeroMazzi,
            analisiPerfectPairs,
            analisiVentunoPiuTre);
    }

    public static RisultatoConfrontoSideBetBlackjack Calcola(
        ScenarioComposizioneResiduaSideBetBlackjack scenario,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        PaytablePerfectPairsBlackjack perfectPairs =
            paytablePerfectPairs ?? PaytablePerfectPairsBlackjack.DidatticaStandard();
        PaytableVentunoPiuTreBlackjack ventunoPiuTre =
            paytableVentunoPiuTre ?? PaytableVentunoPiuTreBlackjack.DidatticaStandard();

        RisultatoAnalisiPerfectPairsBlackjack analisiPerfectPairs =
            CalcolatorePerfectPairsBlackjack.Calcola(
                ComposizionePerfectPairsBlackjack.DaCarte(scenario.CarteResidue),
                perfectPairs);
        RisultatoAnalisiVentunoPiuTreBlackjack analisiVentunoPiuTre =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(
                ComposizioneVentunoPiuTreBlackjack.DaCarte(scenario.CarteResidue),
                ventunoPiuTre);

        return CreaRisultato(
            scenario.Id,
            "composizioneResidua",
            scenario.Descrizione,
            null,
            analisiPerfectPairs,
            analisiVentunoPiuTre);
    }

    public static IReadOnlyList<RisultatoConfrontoSideBetBlackjack> CalcolaSensibilitaNumeroMazzi(
        IEnumerable<int> numeriMazzi,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        ArgumentNullException.ThrowIfNull(numeriMazzi);
        int[] valori = numeriMazzi.ToArray();
        if (valori.Length == 0)
        {
            throw new ArgumentException(
                "La sensibilita al numero di mazzi richiede almeno un valore.",
                nameof(numeriMazzi));
        }

        if (valori.Distinct().Count() != valori.Length)
        {
            throw new ArgumentException(
                "La sensibilita al numero di mazzi non ammette valori duplicati.",
                nameof(numeriMazzi));
        }

        return valori
            .Select(numeroMazzi => Calcola(
                numeroMazzi,
                paytablePerfectPairs,
                paytableVentunoPiuTre))
            .ToArray();
    }

    public static IReadOnlyList<RisultatoConfrontoSideBetBlackjack> CalcolaSensibilitaComposizione(
        IEnumerable<ScenarioComposizioneResiduaSideBetBlackjack> scenari,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        ArgumentNullException.ThrowIfNull(scenari);
        ScenarioComposizioneResiduaSideBetBlackjack[] valori = scenari.ToArray();
        if (valori.Length == 0)
        {
            throw new ArgumentException(
                "La sensibilita alla composizione richiede almeno uno scenario.",
                nameof(scenari));
        }

        if (valori.Any(scenario => scenario is null))
        {
            throw new ArgumentException(
                "La collezione non puo contenere scenari nulli.",
                nameof(scenari));
        }

        if (valori.Select(scenario => scenario.Id).Distinct(StringComparer.Ordinal).Count() != valori.Length)
        {
            throw new ArgumentException(
                "Gli identificativi degli scenari di composizione devono essere univoci.",
                nameof(scenari));
        }

        return valori
            .Select(scenario => Calcola(
                scenario,
                paytablePerfectPairs,
                paytableVentunoPiuTre))
            .ToArray();
    }

    public static RisultatoSensibilitaPaytableSideBetBlackjack CalcolaSensibilitaPaytable(
        int numeroMazzi,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        PaytablePerfectPairsBlackjack perfectPairs =
            paytablePerfectPairs ?? PaytablePerfectPairsBlackjack.DidatticaStandard();
        PaytableVentunoPiuTreBlackjack ventunoPiuTre =
            paytableVentunoPiuTre ?? PaytableVentunoPiuTreBlackjack.DidatticaStandard();
        RisultatoConfrontoSideBetBlackjack riferimento =
            Calcola(numeroMazzi, perfectPairs, ventunoPiuTre);

        RisultatoAnalisiPerfectPairsBlackjack basePerfectPairs =
            CalcolatorePerfectPairsBlackjack.Calcola(numeroMazzi, perfectPairs);
        RisultatoAnalisiVentunoPiuTreBlackjack baseVentunoPiuTre =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(numeroMazzi, ventunoPiuTre);
        var sensibilita = new List<SensibilitaPaytableSideBetBlackjack>();

        foreach (EsitoPerfectPairsBlackjack esito in Enum.GetValues<EsitoPerfectPairsBlackjack>()
                     .Where(esito => esito != EsitoPerfectPairsBlackjack.NessunaCoppia))
        {
            RisultatoAnalisiPerfectPairsBlackjack incrementato =
                CalcolatorePerfectPairsBlackjack.Calcola(
                    numeroMazzi,
                    Incrementa(perfectPairs, esito));
            sensibilita.Add(CreaSensibilita(
                riferimento,
                TipoSideBetBlackjack.PerfectPairs,
                NomeEsito(esito),
                perfectPairs.MoltiplicatoreProfitto(esito),
                basePerfectPairs.Trova(esito).Probabilita,
                basePerfectPairs.ValoreAttesoNettoPerUnita,
                basePerfectPairs.RitornoAttesoAlGiocatore,
                basePerfectPairs.MargineBanco,
                basePerfectPairs.VarianzaProfittoNetto,
                basePerfectPairs.DeviazioneStandardProfittoNetto,
                incrementato.ValoreAttesoNettoPerUnita,
                incrementato.RitornoAttesoAlGiocatore,
                incrementato.MargineBanco,
                incrementato.VarianzaProfittoNetto,
                incrementato.DeviazioneStandardProfittoNetto));
        }

        foreach (EsitoVentunoPiuTreBlackjack esito in Enum.GetValues<EsitoVentunoPiuTreBlackjack>()
                     .Where(esito => esito != EsitoVentunoPiuTreBlackjack.NessunaCombinazione))
        {
            RisultatoAnalisiVentunoPiuTreBlackjack incrementato =
                CalcolatoreVentunoPiuTreBlackjack.Calcola(
                    numeroMazzi,
                    Incrementa(ventunoPiuTre, esito));
            sensibilita.Add(CreaSensibilita(
                riferimento,
                TipoSideBetBlackjack.VentunoPiuTre,
                NomeEsito(esito),
                ventunoPiuTre.MoltiplicatoreProfitto(esito),
                baseVentunoPiuTre.Trova(esito).Probabilita,
                baseVentunoPiuTre.ValoreAttesoNettoPerUnita,
                baseVentunoPiuTre.RitornoAttesoAlGiocatore,
                baseVentunoPiuTre.MargineBanco,
                baseVentunoPiuTre.VarianzaProfittoNetto,
                baseVentunoPiuTre.DeviazioneStandardProfittoNetto,
                incrementato.ValoreAttesoNettoPerUnita,
                incrementato.RitornoAttesoAlGiocatore,
                incrementato.MargineBanco,
                incrementato.VarianzaProfittoNetto,
                incrementato.DeviazioneStandardProfittoNetto));
        }

        return new RisultatoSensibilitaPaytableSideBetBlackjack(riferimento, sensibilita);
    }

    private static RisultatoConfrontoSideBetBlackjack CreaRisultato(
        string scenarioId,
        string categoriaScenario,
        string descrizione,
        int? numeroMazzi,
        RisultatoAnalisiPerfectPairsBlackjack perfectPairs,
        RisultatoAnalisiVentunoPiuTreBlackjack ventunoPiuTre)
    {
        if (perfectPairs.Composizione.CarteTotali != ventunoPiuTre.Composizione.CarteTotali)
        {
            throw new InvalidOperationException(
                "Le due analisi devono riferirsi alla stessa quantita di carte residue.");
        }

        return new RisultatoConfrontoSideBetBlackjack(
            scenarioId,
            categoriaScenario,
            descrizione,
            numeroMazzi,
            CreaMetriche(perfectPairs),
            CreaMetriche(ventunoPiuTre));
    }

    private static MetricheConfrontoSideBetBlackjack CreaMetriche(
        RisultatoAnalisiPerfectPairsBlackjack risultato) => new(
            TipoSideBetBlackjack.PerfectPairs,
            2,
            risultato.Composizione.CarteTotali,
            risultato.ProbabilitaVincita,
            risultato.ValoreAttesoNettoPerUnita,
            risultato.RitornoAttesoAlGiocatore,
            risultato.MargineBanco,
            risultato.VarianzaProfittoNetto,
            risultato.DeviazioneStandardProfittoNetto,
            CalcolaRapportoVolatilitaRendimento(
                risultato.DeviazioneStandardProfittoNetto,
                risultato.ValoreAttesoNettoPerUnita));

    private static MetricheConfrontoSideBetBlackjack CreaMetriche(
        RisultatoAnalisiVentunoPiuTreBlackjack risultato) => new(
            TipoSideBetBlackjack.VentunoPiuTre,
            3,
            risultato.Composizione.CarteTotali,
            risultato.ProbabilitaVincita,
            risultato.ValoreAttesoNettoPerUnita,
            risultato.RitornoAttesoAlGiocatore,
            risultato.MargineBanco,
            risultato.VarianzaProfittoNetto,
            risultato.DeviazioneStandardProfittoNetto,
            CalcolaRapportoVolatilitaRendimento(
                risultato.DeviazioneStandardProfittoNetto,
                risultato.ValoreAttesoNettoPerUnita));

    private static double? CalcolaRapportoVolatilitaRendimento(
        double deviazioneStandard,
        double valoreAttesoNetto) => Math.Abs(valoreAttesoNetto) <= TolleranzaEvZero
            ? null
            : deviazioneStandard / Math.Abs(valoreAttesoNetto);

    private static SensibilitaPaytableSideBetBlackjack CreaSensibilita(
        RisultatoConfrontoSideBetBlackjack riferimento,
        TipoSideBetBlackjack tipoSideBet,
        string esito,
        decimal moltiplicatoreBase,
        double probabilitaEsito,
        double evBase,
        double rtpBase,
        double margineBase,
        double varianzaBase,
        double deviazioneStandardBase,
        double evIncrementato,
        double rtpIncrementato,
        double margineIncrementato,
        double varianzaIncrementata,
        double deviazioneStandardIncrementata) => new(
            riferimento.ScenarioId,
            riferimento.Descrizione,
            riferimento.NumeroMazzi,
            riferimento.CarteResidue,
            tipoSideBet,
            esito,
            moltiplicatoreBase,
            probabilitaEsito,
            evIncrementato - evBase,
            rtpIncrementato - rtpBase,
            margineIncrementato - margineBase,
            varianzaIncrementata - varianzaBase,
            deviazioneStandardIncrementata - deviazioneStandardBase);

    private static PaytablePerfectPairsBlackjack Incrementa(
        PaytablePerfectPairsBlackjack paytable,
        EsitoPerfectPairsBlackjack esito) => esito switch
        {
            EsitoPerfectPairsBlackjack.CoppiaMista => new PaytablePerfectPairsBlackjack(
                paytable.CoppiaMista + 1m,
                paytable.CoppiaColorata,
                paytable.CoppiaPerfetta),
            EsitoPerfectPairsBlackjack.CoppiaColorata => new PaytablePerfectPairsBlackjack(
                paytable.CoppiaMista,
                paytable.CoppiaColorata + 1m,
                paytable.CoppiaPerfetta),
            EsitoPerfectPairsBlackjack.CoppiaPerfetta => new PaytablePerfectPairsBlackjack(
                paytable.CoppiaMista,
                paytable.CoppiaColorata,
                paytable.CoppiaPerfetta + 1m),
            _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito vincente Perfect Pairs richiesto.")
        };

    private static PaytableVentunoPiuTreBlackjack Incrementa(
        PaytableVentunoPiuTreBlackjack paytable,
        EsitoVentunoPiuTreBlackjack esito) => esito switch
        {
            EsitoVentunoPiuTreBlackjack.Colore => new PaytableVentunoPiuTreBlackjack(
                paytable.Colore + 1m,
                paytable.Scala,
                paytable.Tris,
                paytable.ScalaColore,
                paytable.TrisDelloStessoSeme),
            EsitoVentunoPiuTreBlackjack.Scala => new PaytableVentunoPiuTreBlackjack(
                paytable.Colore,
                paytable.Scala + 1m,
                paytable.Tris,
                paytable.ScalaColore,
                paytable.TrisDelloStessoSeme),
            EsitoVentunoPiuTreBlackjack.Tris => new PaytableVentunoPiuTreBlackjack(
                paytable.Colore,
                paytable.Scala,
                paytable.Tris + 1m,
                paytable.ScalaColore,
                paytable.TrisDelloStessoSeme),
            EsitoVentunoPiuTreBlackjack.ScalaColore => new PaytableVentunoPiuTreBlackjack(
                paytable.Colore,
                paytable.Scala,
                paytable.Tris,
                paytable.ScalaColore + 1m,
                paytable.TrisDelloStessoSeme),
            EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme => new PaytableVentunoPiuTreBlackjack(
                paytable.Colore,
                paytable.Scala,
                paytable.Tris,
                paytable.ScalaColore,
                paytable.TrisDelloStessoSeme + 1m),
            _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito vincente 21+3 richiesto.")
        };

    private static string NomeEsito(EsitoPerfectPairsBlackjack esito) => esito switch
    {
        EsitoPerfectPairsBlackjack.CoppiaMista => "coppiaMista",
        EsitoPerfectPairsBlackjack.CoppiaColorata => "coppiaColorata",
        EsitoPerfectPairsBlackjack.CoppiaPerfetta => "coppiaPerfetta",
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito vincente Perfect Pairs richiesto.")
    };

    private static string NomeEsito(EsitoVentunoPiuTreBlackjack esito) => esito switch
    {
        EsitoVentunoPiuTreBlackjack.Colore => "colore",
        EsitoVentunoPiuTreBlackjack.Scala => "scala",
        EsitoVentunoPiuTreBlackjack.Tris => "tris",
        EsitoVentunoPiuTreBlackjack.ScalaColore => "scalaColore",
        EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme => "trisDelloStessoSeme",
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito vincente 21+3 richiesto.")
    };
}
