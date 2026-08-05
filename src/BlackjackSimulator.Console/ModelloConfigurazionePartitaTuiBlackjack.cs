using System.Globalization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal sealed record CampiConfigurazionePartitaTuiBlackjack(
    string NomeGiocatore,
    string NumeroMazzi,
    string PenetrazionePercentuale,
    string Seed,
    string SaldoIniziale,
    string PuntataPredefinita,
    bool BancoPescaSuSoft17,
    bool RaddoppioConsentito,
    bool SplitConsentito,
    bool ResaConsentita,
    string NumeroMassimoMani,
    string NumeroMassimoRound,
    string ModalitaAssistente,
    string ProfiloAssistente);

internal static class ModelloConfigurazionePartitaTuiBlackjack
{
    public static CampiConfigurazionePartitaTuiBlackjack CreaPredefiniti(
        OpzioniConsole opzioni,
        int seedPredefinito)
    {
        ArgumentNullException.ThrowIfNull(opzioni);
        decimal puntata = Math.Min(opzioni.Puntata, opzioni.SaldoIniziale);
        return new CampiConfigurazionePartitaTuiBlackjack(
            "Giocatore",
            opzioni.NumeroMazzi.ToString(CultureInfo.InvariantCulture),
            (opzioni.Penetrazione * 100d).ToString("0.##", CultureInfo.InvariantCulture),
            seedPredefinito.ToString(CultureInfo.InvariantCulture),
            opzioni.SaldoIniziale.ToString("0.00", CultureInfo.InvariantCulture),
            puntata.ToString("0.00", CultureInfo.InvariantCulture),
            opzioni.BancoPescaSuSoft17,
            opzioni.RaddoppioConsentito,
            opzioni.SplitConsentito,
            opzioni.ResaConsentita,
            opzioni.NumeroMassimoMani.ToString(CultureInfo.InvariantCulture),
            (opzioni.NumeroMassimoRoundPartita ?? 0).ToString(CultureInfo.InvariantCulture),
            ((int)ModalitaAssistenteBlackjack.Assistito).ToString(CultureInfo.InvariantCulture),
            ((int)ProfiloAssistenteBlackjack.ValoreAttesoEsatto).ToString(CultureInfo.InvariantCulture));
    }

    public static bool ProvaCreare(
        CampiConfigurazionePartitaTuiBlackjack campi,
        OpzioniConsole opzioni,
        out ConfigurazionePartitaInterattivaBlackjack? configurazione,
        out string errore)
    {
        ArgumentNullException.ThrowIfNull(campi);
        ArgumentNullException.ThrowIfNull(opzioni);

        configurazione = null;
        errore = string.Empty;
        string nome = campi.NomeGiocatore.Trim();
        if (nome.Length is < 1 or > 60)
        {
            errore = "Il nome del giocatore deve contenere da 1 a 60 caratteri.";
            return false;
        }

        if (!ProvaIntero(campi.NumeroMazzi, 1, 8, "Numero di mazzi", out int mazzi, out errore) ||
            !ProvaDouble(campi.PenetrazionePercentuale, 1d, 100d, "Penetrazione", out double penetrazione, out errore) ||
            !ProvaInteroSenzaLimiti(campi.Seed, "Seed", out int seed, out errore) ||
            !ProvaDecimal(campi.SaldoIniziale, 0.01m, decimal.MaxValue, "Saldo iniziale", out decimal saldo, out errore) ||
            !ProvaDecimal(campi.PuntataPredefinita, 0.01m, saldo, "Puntata predefinita", out decimal puntata, out errore) ||
            !ProvaIntero(campi.NumeroMassimoMani, 2, 8, "Numero massimo di mani", out int massimoMani, out errore) ||
            !ProvaIntero(campi.NumeroMassimoRound, 0, 1_000_000, "Numero massimo di round", out int massimoRound, out errore) ||
            !ProvaIntero(campi.ModalitaAssistente, 0, 3, "Modalita assistente", out int modalita, out errore) ||
            !ProvaIntero(campi.ProfiloAssistente, 0, 2, "Profilo assistente", out int profilo, out errore))
        {
            return false;
        }

        RegoleBancoBlackjack regoleBanco = campi.BancoPescaSuSoft17
            ? RegoleBancoBlackjack.PescaSuSoft17Attivo()
            : RegoleBancoBlackjack.StaSuSoft17();
        var regoleRound = new RegoleRoundBlackjack(
            regoleBanco,
            opzioni.MoltiplicatoreBlackjack,
            raddoppioConsentito: campi.RaddoppioConsentito,
            raddoppioDopoSplitConsentito: campi.RaddoppioConsentito,
            splitConsentito: campi.SplitConsentito,
            numeroMassimoManiDopoSplit: massimoMani,
            unaCartaSuAssiDivisi: true,
            resaTardivaConsentita: campi.ResaConsentita);
        var regoleCasino = new RegoleCasinoBlackjack(
            regoleRound,
            assicurazioneConsentita: true,
            frazioneMassimaAssicurazione: 0.5m,
            moltiplicatoreProfittoAssicurazione: 2m);

        var modalitaAssistente = (ModalitaAssistenteBlackjack)modalita;
        ProfiloAssistenteBlackjack profiloAssistente = modalitaAssistente == ModalitaAssistenteBlackjack.Disattivato
            ? ProfiloAssistenteBlackjack.StrategiaBase
            : (ProfiloAssistenteBlackjack)profilo;
        configurazione = new ConfigurazionePartitaInterattivaBlackjack(
            nome,
            seed,
            ConfigurazioneSabot.BlackjackStandard(mazzi, penetrazione / 100d),
            regoleCasino,
            saldo,
            puntata,
            massimoRound == 0 ? null : massimoRound,
            new ConfigurazioneAssistenteBlackjack(modalitaAssistente, profiloAssistente));
        return true;
    }

    public static string CreaRiepilogo(ConfigurazionePartitaInterattivaBlackjack configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        return string.Join(
            '\n',
            $"Giocatore: {configurazione.NomeGiocatore}",
            FormattableString.Invariant(
                $"Sabot: {configurazione.ConfigurazioneSabot.NumeroMazzi} mazzi, penetrazione {configurazione.ConfigurazioneSabot.Penetrazione:P0}"),
            FormattableString.Invariant($"Seed: {configurazione.Seed}"),
            FormattableString.Invariant(
                $"Saldo / puntata: {configurazione.SaldoIniziale:0.00} / {configurazione.PuntataPredefinita:0.00}"),
            $"Banco: {(configurazione.Regole.RegoleRound.RegoleBanco.PescaSuSoft17 ? "H17" : "S17")}",
            $"Double / split / resa: {SiNo(configurazione.Regole.RegoleRound.RaddoppioConsentito)} / " +
            $"{SiNo(configurazione.Regole.RegoleRound.SplitConsentito)} / " +
            SiNo(configurazione.Regole.RegoleRound.ResaTardivaConsentita),
            $"Limite round: {(configurazione.NumeroMassimoRound?.ToString(CultureInfo.InvariantCulture) ?? "nessuno")}",
            $"Assistente: {configurazione.Assistente.Modalita} / {configurazione.Assistente.Profilo}");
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

        errore = $"{nome}: inserire un valore compreso tra {minimo:0.##} e {massimo:0.##}.";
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

    private static string SiNo(bool valore) => valore ? "SI" : "NO";
}
