using System.Globalization;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.ConsoleApp;

internal sealed record RigaDashboardTuiBlackjack(
    string Id,
    string Voce,
    int Round,
    decimal TotalePuntato,
    decimal ProfittoGiocatore,
    double ValoreAttesoGiocatore,
    double Rtp,
    double MargineBanco,
    double? VarianzaProfittoPerRound,
    IntervalloConfidenza? IntervalloMedia,
    string Dettaglio);

internal sealed record RisultatoDashboardTuiBlackjack(
    ConfigurazioneDashboardTuiBlackjack Configurazione,
    IReadOnlyList<RigaDashboardTuiBlackjack> Righe,
    IReadOnlyList<RisultatoSessioneBlackjack> Sessioni,
    RisultatoSessioneCasinoBlackjack? Casino)
{
    public bool PuoEsportare => Sessioni.Count > 0 || Casino is not null;
}

internal static class PresentatoreDashboardTuiBlackjack
{
    public const string Intestazione =
        "Voce                 Round     Puntato    Profitto        EV       RTP   Margine   Varianza  IC media";

    public static IReadOnlyList<RigaDashboardTuiBlackjack> CreaRigheSessioni(
        TipoDashboardTuiBlackjack tipo,
        IEnumerable<RisultatoSessioneBlackjack> risultati)
    {
        ArgumentNullException.ThrowIfNull(risultati);
        RisultatoSessioneBlackjack[] elenco = risultati.ToArray();
        return Array.AsReadOnly(elenco.Select((risultato, indice) =>
            new RigaDashboardTuiBlackjack(
                $"sessione-{indice + 1}",
                CreaEtichettaSessione(tipo, risultato),
                risultato.RoundGiocati,
                risultato.TotalePuntato,
                risultato.ProfittoGiocatore,
                risultato.ValoreAttesoPerUnitaPuntata,
                risultato.Rtp,
                risultato.MargineBancoOsservato,
                risultato.VarianzaProfittoPerRound,
                risultato.IntervalloConfidenzaMedia,
                CreaDettaglioSessione(risultato)))
            .ToArray());
    }

    public static IReadOnlyList<RigaDashboardTuiBlackjack> CreaRigheCasino(
        RisultatoSessioneCasinoBlackjack risultato)
    {
        ArgumentNullException.ThrowIfNull(risultato);
        var righe = new List<RigaDashboardTuiBlackjack>(5)
        {
            new(
                "casino-totale",
                "Casino totale",
                risultato.RoundGiocati,
                risultato.TotalePuntato,
                risultato.ProfittoGiocatori,
                risultato.TotalePuntato == 0m
                    ? 0d
                    : (double)(risultato.ProfittoGiocatori / risultato.TotalePuntato),
                risultato.RtpComplessivo,
                risultato.MargineCasinoComplessivo,
                risultato.VarianzaProfittoCasinoPerRound,
                InvertiIntervallo(risultato.IntervalloConfidenzaMedia),
                CreaDettaglioCasinoTotale(risultato))
        };

        righe.Add(CreaRigaCategoria(
            "casino-principale",
            "Puntata principale",
            risultato.RoundGiocati,
            risultato.PuntatoPrincipale,
            risultato.RestituitoPrincipale));
        righe.Add(CreaRigaCategoria(
            "casino-assicurazione",
            "Assicurazione",
            risultato.RoundGiocati,
            risultato.PuntatoAssicurazione,
            risultato.RestituitoAssicurazione));
        righe.Add(CreaRigaCategoria(
            "casino-perfect-pairs",
            "Perfect Pairs",
            risultato.RoundGiocati,
            risultato.PuntatoPerfectPairs,
            risultato.RestituitoPerfectPairs));
        righe.Add(CreaRigaCategoria(
            "casino-21-plus-3",
            "21+3",
            risultato.RoundGiocati,
            risultato.PuntatoVentunoPiuTre,
            risultato.RestituitoVentunoPiuTre));
        return righe.AsReadOnly();
    }

    public static string FormattaRiga(RigaDashboardTuiBlackjack riga)
    {
        ArgumentNullException.ThrowIfNull(riga);
        string voce = Tronca(riga.Voce, 20).PadRight(20);
        string varianza = riga.VarianzaProfittoPerRound?.ToString("0.000", CultureInfo.InvariantCulture) ?? "-";
        string intervallo = riga.IntervalloMedia is null
            ? "-"
            : FormattableString.Invariant(
                $"[{riga.IntervalloMedia.LimiteInferiore:0.000};{riga.IntervalloMedia.LimiteSuperiore:0.000}]");
        return FormattableString.Invariant(
            $"{voce} {riga.Round,8} {riga.TotalePuntato,11:0.00} {riga.ProfittoGiocatore,11:+0.00;-0.00;0.00} {riga.ValoreAttesoGiocatore,9:+0.0000;-0.0000;0.0000} {riga.Rtp,8:P2} {riga.MargineBanco,8:P2} {varianza,10} {intervallo,20}");
    }

    public static IReadOnlyList<string> CreaTabella(IEnumerable<RigaDashboardTuiBlackjack> righe)
    {
        ArgumentNullException.ThrowIfNull(righe);
        return Array.AsReadOnly(righe.Select(FormattaRiga).ToArray());
    }

    public static string CreaSnapshotColonne() =>
        "voce|round|puntato|profittoGiocatore|evGiocatore|rtp|margineBanco|varianzaRound|icMedia";

    private static string CreaEtichettaSessione(
        TipoDashboardTuiBlackjack tipo,
        RisultatoSessioneBlackjack risultato) =>
        tipo == TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi
            ? $"{risultato.NumeroMazzi} mazzi Hi-Lo"
            : $"{risultato.NomeStrategiaGioco} / {risultato.NomeStrategiaPuntata}";

    private static string CreaDettaglioSessione(RisultatoSessioneBlackjack risultato)
    {
        IntervalloConfidenza intervallo = risultato.IntervalloConfidenzaMedia;
        return string.Join(
            '\n',
            $"Strategia gioco: {risultato.NomeStrategiaGioco}",
            $"Strategia puntata: {risultato.NomeStrategiaPuntata}",
            FormattableString.Invariant(
                $"Round / mani: {risultato.RoundGiocati} / {risultato.ManiGiocate}"),
            FormattableString.Invariant(
                $"Vinte / perse / push: {risultato.Vittorie} / {risultato.Perdite} / {risultato.Push}"),
            FormattableString.Invariant(
                $"BJ / double / split / resa: {risultato.Blackjack} / {risultato.DoubleDown} / {risultato.Split} / {risultato.Surrender}"),
            FormattableString.Invariant(
                $"Puntato / profitto giocatore: {risultato.TotalePuntato:0.00} / {risultato.ProfittoGiocatore:+0.00;-0.00;0.00}"),
            FormattableString.Invariant(
                $"EV giocatore / RTP / margine banco: {risultato.ValoreAttesoPerUnitaPuntata:+0.000000;-0.000000;0.000000} / {risultato.Rtp:P4} / {risultato.MargineBancoOsservato:P4}"),
            FormattableString.Invariant(
                $"Margine banco per puntata iniziale: {risultato.MargineBancoPerPuntataIniziale:P4} (gli altri valori sono sul totale puntato)"),
            FormattableString.Invariant(
                $"Media / varianza / dev. std.: {risultato.MediaProfittoPerRound:0.0000} / {risultato.VarianzaProfittoPerRound:0.0000} / {risultato.DeviazioneStandardProfittoPerRound:0.0000}"),
            FormattableString.Invariant(
                $"IC {intervallo.Livello:P0}: [{intervallo.LimiteInferiore:0.0000}, {intervallo.LimiteSuperiore:0.0000}]"),
            FormattableString.Invariant(
                $"TC medio/min/max: {risultato.TrueCountMedioAllaPuntata:0.000} / {risultato.TrueCountMinimoAllaPuntata} / {risultato.TrueCountMassimoAllaPuntata}"),
            DescriviPenetrazione(risultato.PenetrazioneEffettivaMedia, risultato.MescolamentiAnticipati, risultato.RimescolamentiScarti),
            FormattableString.Invariant($"Mazzi / seed: {risultato.NumeroMazzi} / {risultato.Seed}"));
    }

    /// <summary>Descrive la penetrazione raggiunta, segnalando mescolamenti anticipati e scarti rimessi in gioco.</summary>
    internal static string DescriviPenetrazione(double? effettiva, int anticipati, int scarti) =>
        effettiva is not double valore
            ? "Penetrazione effettiva: n.d. (nessun rimescolamento)"
            : FormattableString.Invariant($"Penetrazione effettiva: {valore * 100d:0.0}%") +
              (anticipati > 0
                  ? FormattableString.Invariant($" | {anticipati} mescolamenti anticipati per mancanza di carte")
                  : string.Empty) +
              (scarti > 0
                  ? FormattableString.Invariant($" | scarti rimescolati a meta round: {scarti}")
                  : string.Empty);

    private static string CreaDettaglioCasinoTotale(RisultatoSessioneCasinoBlackjack risultato)
    {
        IntervalloConfidenza intervalloGiocatore = InvertiIntervallo(risultato.IntervalloConfidenzaMedia);
        return string.Join(
            '\n',
            "Prospettiva tabella: giocatore. Il margine resta espresso dal punto di vista del banco.",
            FormattableString.Invariant(
                $"Giocatori / round / mazzi: {risultato.Giocatori.Count} / {risultato.RoundGiocati} / {risultato.NumeroMazzi}"),
            FormattableString.Invariant(
                $"Puntato / profitto giocatori: {risultato.TotalePuntato:0.00} / {risultato.ProfittoGiocatori:+0.00;-0.00;0.00}"),
            FormattableString.Invariant(
                $"RTP / margine casino: {risultato.RtpComplessivo:P4} / {risultato.MargineCasinoComplessivo:P4}"),
            FormattableString.Invariant(
                $"Margine principale per puntata iniziale: {risultato.MarginePrincipalePerPuntataIniziale:P4} (gli altri valori sono sul totale puntato)"),
            FormattableString.Invariant(
                $"Varianza / dev. std. profitto per round: {risultato.VarianzaProfittoCasinoPerRound:0.0000} / {risultato.DeviazioneStandardProfittoCasinoPerRound:0.0000}"),
            FormattableString.Invariant(
                $"IC giocatore {intervalloGiocatore.Livello:P0}: [{intervalloGiocatore.LimiteInferiore:0.0000}, {intervalloGiocatore.LimiteSuperiore:0.0000}]"),
            FormattableString.Invariant(
                $"Margini principale / assicurazione / PP / 21+3: {risultato.Margine(CategoriaPuntataCasinoBlackjack.Principale):P4} / {risultato.Margine(CategoriaPuntataCasinoBlackjack.Assicurazione):P4} / {risultato.Margine(CategoriaPuntataCasinoBlackjack.PerfectPairs):P4} / {risultato.Margine(CategoriaPuntataCasinoBlackjack.VentunoPiuTre):P4}"),
            DescriviPenetrazione(risultato.PenetrazioneEffettivaMedia, risultato.MescolamentiAnticipati, risultato.RimescolamentiScarti),
            FormattableString.Invariant($"Mescolamenti / seed: {risultato.NumeroMescolamenti} / {risultato.Seed}"));
    }

    private static RigaDashboardTuiBlackjack CreaRigaCategoria(
        string id,
        string voce,
        int round,
        decimal puntato,
        decimal restituito)
    {
        decimal profittoGiocatore = restituito - puntato;
        double rtp = puntato == 0m ? 0d : (double)(restituito / puntato);
        double evGiocatore = puntato == 0m ? 0d : (double)(profittoGiocatore / puntato);
        double margine = -evGiocatore;
        string dettaglio = string.Join(
            '\n',
            $"Categoria: {voce}",
            "Prospettiva profitto ed EV: giocatore.",
            FormattableString.Invariant($"Puntato: {puntato:0.00}"),
            FormattableString.Invariant($"Restituito: {restituito:0.00}"),
            FormattableString.Invariant($"Profitto giocatore: {profittoGiocatore:+0.00;-0.00;0.00}"),
            FormattableString.Invariant($"EV giocatore / RTP / margine banco: {evGiocatore:+0.000000;-0.000000;0.000000} / {rtp:P4} / {margine:P4}"),
            "Varianza e intervallo non sono stimati separatamente per categoria.");
        return new RigaDashboardTuiBlackjack(
            id,
            voce,
            round,
            puntato,
            profittoGiocatore,
            evGiocatore,
            rtp,
            margine,
            null,
            null,
            dettaglio);
    }

    private static IntervalloConfidenza InvertiIntervallo(IntervalloConfidenza intervallo) =>
        new(intervallo.Livello, -intervallo.LimiteSuperiore, -intervallo.LimiteInferiore);

    private static string Tronca(string valore, int lunghezzaMassima)
    {
        if (valore.Length <= lunghezzaMassima)
        {
            return valore;
        }

        return valore[..(lunghezzaMassima - 1)] + "…";
    }
}
