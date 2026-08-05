using System.Globalization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.ConsoleApp;

internal sealed record CampiConfigurazioneDashboardTuiBlackjack(
    string TipoDashboard,
    string NumeroRound,
    string Seed,
    string NumeroMazzi,
    string PenetrazionePercentuale,
    string Puntata,
    string LivelloConfidenzaPercentuale,
    string Strategia,
    string UnitaMassimeSpread,
    string NumeroGiocatori,
    string PuntataPerfectPairs,
    string PuntataVentunoPiuTre,
    string Assicurazione,
    bool BancoPescaSuSoft17);

internal sealed record ConfigurazioneDashboardTuiBlackjack(
    TipoDashboardTuiBlackjack Tipo,
    int NumeroRound,
    int Seed,
    ConfigurazioneSabot ConfigurazioneSabot,
    RegoleRoundBlackjack RegoleRound,
    decimal Puntata,
    double LivelloConfidenza,
    TipoStrategiaConsole Strategia,
    int UnitaMassimeSpread,
    int NumeroGiocatori,
    decimal PuntataPerfectPairs,
    decimal PuntataVentunoPiuTre,
    TipoAssicurazioneConsole Assicurazione);

internal static class ModelloConfigurazioneDashboardTuiBlackjack
{
    public static CampiConfigurazioneDashboardTuiBlackjack CreaPredefiniti(
        OpzioniConsole opzioni,
        int seedPredefinito)
    {
        ArgumentNullException.ThrowIfNull(opzioni);
        int numeroRound = opzioni.NumeroRound == 1 ? 10_000 : opzioni.NumeroRound;
        TipoDashboardTuiBlackjack tipo = DeterminaTipo(opzioni);
        return new CampiConfigurazioneDashboardTuiBlackjack(
            ((int)tipo).ToString(CultureInfo.InvariantCulture),
            numeroRound.ToString(CultureInfo.InvariantCulture),
            seedPredefinito.ToString(CultureInfo.InvariantCulture),
            opzioni.NumeroMazzi.ToString(CultureInfo.InvariantCulture),
            (opzioni.Penetrazione * 100d).ToString("0.##", CultureInfo.InvariantCulture),
            opzioni.Puntata.ToString("0.00", CultureInfo.InvariantCulture),
            (opzioni.LivelloConfidenza * 100d).ToString("0.##", CultureInfo.InvariantCulture),
            ((int)opzioni.Strategia).ToString(CultureInfo.InvariantCulture),
            opzioni.UnitaMassimeSpread.ToString(CultureInfo.InvariantCulture),
            opzioni.NumeroGiocatori.ToString(CultureInfo.InvariantCulture),
            opzioni.PuntataPerfectPairs.ToString("0.00", CultureInfo.InvariantCulture),
            opzioni.PuntataVentunoPiuTre.ToString("0.00", CultureInfo.InvariantCulture),
            ((int)opzioni.Assicurazione).ToString(CultureInfo.InvariantCulture),
            opzioni.BancoPescaSuSoft17);
    }

    public static bool ProvaCreare(
        CampiConfigurazioneDashboardTuiBlackjack campi,
        OpzioniConsole opzioni,
        out ConfigurazioneDashboardTuiBlackjack? configurazione,
        out string errore)
    {
        ArgumentNullException.ThrowIfNull(campi);
        ArgumentNullException.ThrowIfNull(opzioni);
        configurazione = null;
        errore = string.Empty;

        if (!ProvaIntero(campi.TipoDashboard, 0, 4, "Tipo dashboard", out int tipo, out errore) ||
            !ProvaIntero(campi.NumeroRound, 1, 10_000_000, "Numero di round", out int numeroRound, out errore) ||
            !ProvaInteroSenzaLimiti(campi.Seed, "Seed", out int seed, out errore) ||
            !ProvaIntero(campi.NumeroMazzi, 1, 8, "Numero di mazzi", out int numeroMazzi, out errore) ||
            !ProvaDouble(campi.PenetrazionePercentuale, 1d, 100d, "Penetrazione", out double penetrazione, out errore) ||
            !ProvaDecimal(campi.Puntata, 0.01m, decimal.MaxValue, "Puntata", out decimal puntata, out errore) ||
            !ProvaDouble(campi.LivelloConfidenzaPercentuale, 1d, 99.999d, "Livello di confidenza", out double confidenza, out errore) ||
            !ProvaIntero(campi.Strategia, 0, 3, "Strategia", out int strategia, out errore) ||
            !ProvaIntero(campi.UnitaMassimeSpread, 1, 100, "Unita massime spread", out int unitaMassime, out errore) ||
            !ProvaIntero(campi.NumeroGiocatori, 1, 7, "Numero di giocatori", out int numeroGiocatori, out errore) ||
            !ProvaDecimal(campi.PuntataPerfectPairs, 0m, decimal.MaxValue, "Perfect Pairs", out decimal perfectPairs, out errore) ||
            !ProvaDecimal(campi.PuntataVentunoPiuTre, 0m, decimal.MaxValue, "21+3", out decimal ventunoPiuTre, out errore) ||
            !ProvaIntero(campi.Assicurazione, 0, 2, "Assicurazione", out int assicurazione, out errore))
        {
            return false;
        }

        RegoleBancoBlackjack regoleBanco = campi.BancoPescaSuSoft17
            ? RegoleBancoBlackjack.PescaSuSoft17Attivo()
            : RegoleBancoBlackjack.StaSuSoft17();
        var regoleRound = new RegoleRoundBlackjack(
            regoleBanco,
            opzioni.MoltiplicatoreBlackjack,
            raddoppioConsentito: opzioni.RaddoppioConsentito,
            raddoppioDopoSplitConsentito: opzioni.RaddoppioConsentito,
            splitConsentito: opzioni.SplitConsentito,
            numeroMassimoManiDopoSplit: opzioni.NumeroMassimoMani,
            unaCartaSuAssiDivisi: true,
            resaTardivaConsentita: opzioni.ResaConsentita);

        configurazione = new ConfigurazioneDashboardTuiBlackjack(
            (TipoDashboardTuiBlackjack)tipo,
            numeroRound,
            seed,
            ConfigurazioneSabot.BlackjackStandard(numeroMazzi, penetrazione / 100d),
            regoleRound,
            puntata,
            confidenza / 100d,
            (TipoStrategiaConsole)strategia,
            unitaMassime,
            numeroGiocatori,
            perfectPairs,
            ventunoPiuTre,
            (TipoAssicurazioneConsole)assicurazione);
        return true;
    }

    public static string CreaRiepilogo(ConfigurazioneDashboardTuiBlackjack configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        string titolo = CatalogoDashboardTuiBlackjack.Tutte
            .Single(voce => voce.Tipo == configurazione.Tipo)
            .Titolo;
        return string.Join(
            '\n',
            $"Dashboard: {titolo}",
            FormattableString.Invariant($"Round / seed: {configurazione.NumeroRound} / {configurazione.Seed}"),
            FormattableString.Invariant(
                $"Sabot: {configurazione.ConfigurazioneSabot.NumeroMazzi} mazzi, penetrazione {configurazione.ConfigurazioneSabot.Penetrazione:P0}"),
            $"Banco: {(configurazione.RegoleRound.RegoleBanco.PescaSuSoft17 ? "H17" : "S17")}",
            FormattableString.Invariant(
                $"Puntata / confidenza: {configurazione.Puntata:0.00} / {configurazione.LivelloConfidenza:P0}"),
            $"Strategia: {configurazione.Strategia} | spread max: {configurazione.UnitaMassimeSpread}",
            FormattableString.Invariant(
                $"Casino: {configurazione.NumeroGiocatori} giocatori | assicurazione {configurazione.Assicurazione} | PP {configurazione.PuntataPerfectPairs:0.00} | 21+3 {configurazione.PuntataVentunoPiuTre:0.00}"));
    }

    private static TipoDashboardTuiBlackjack DeterminaTipo(OpzioniConsole opzioni)
    {
        if (opzioni.ModalitaCasino)
        {
            return TipoDashboardTuiBlackjack.Casino;
        }

        if (opzioni.ConfrontaStrategie)
        {
            return TipoDashboardTuiBlackjack.ConfrontoStrategie;
        }

        if (opzioni.ConfrontaConteggio)
        {
            return TipoDashboardTuiBlackjack.ConfrontoConteggio;
        }

        return opzioni.ConfrontaNumeroMazzi
            ? TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi
            : TipoDashboardTuiBlackjack.Sessione;
    }

    private static bool ProvaIntero(
        string testo,
        int minimo,
        int massimo,
        string nome,
        out int valore,
        out string errore)
    {
        if (int.TryParse(testo.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out valore) &&
            valore >= minimo && valore <= massimo)
        {
            errore = string.Empty;
            return true;
        }

        errore = $"{nome}: inserire un intero compreso tra {minimo} e {massimo}.";
        return false;
    }

    private static bool ProvaInteroSenzaLimiti(
        string testo,
        string nome,
        out int valore,
        out string errore)
    {
        if (int.TryParse(testo.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out valore))
        {
            errore = string.Empty;
            return true;
        }

        errore = $"{nome}: inserire un numero intero valido.";
        return false;
    }

    private static bool ProvaDouble(
        string testo,
        double minimo,
        double massimo,
        string nome,
        out double valore,
        out string errore)
    {
        string normalizzato = testo.Trim().Replace(',', '.');
        if (double.TryParse(normalizzato, NumberStyles.Float, CultureInfo.InvariantCulture, out valore) &&
            double.IsFinite(valore) && valore >= minimo && valore <= massimo)
        {
            errore = string.Empty;
            return true;
        }

        errore = $"{nome}: inserire un valore compreso tra {minimo:0.###} e {massimo:0.###}.";
        return false;
    }

    private static bool ProvaDecimal(
        string testo,
        decimal minimo,
        decimal massimo,
        string nome,
        out decimal valore,
        out string errore)
    {
        string normalizzato = testo.Trim().Replace(',', '.');
        if (decimal.TryParse(normalizzato, NumberStyles.Number, CultureInfo.InvariantCulture, out valore) &&
            valore >= minimo && valore <= massimo)
        {
            errore = string.Empty;
            return true;
        }

        errore = $"{nome}: inserire un importo compreso tra {minimo:0.00} e {massimo:0.00}.";
        return false;
    }
}
