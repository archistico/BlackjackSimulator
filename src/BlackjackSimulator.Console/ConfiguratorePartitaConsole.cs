using System.Globalization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal static class ConfiguratorePartitaConsole
{
    public static ConfigurazionePartitaInterattivaBlackjack? Configura(
        OpzioniConsole opzioni,
        int seedPredefinito)
    {
        ArgumentNullException.ThrowIfNull(opzioni);

        Console.WriteLine("BLACKJACK - CONFIGURAZIONE PARTITA INTERATTIVA");
        Console.WriteLine(new string('=', 66));
        Console.WriteLine("Premere INVIO per accettare il valore proposto.");
        Console.WriteLine();

        string nome = LeggiTesto("Nome giocatore", "Giocatore");
        int mazzi = LeggiIntero("Numero di mazzi", opzioni.NumeroMazzi, 1, 8);
        double penetrazionePercentuale = LeggiDouble(
            "Penetrazione del sabot (%)",
            opzioni.Penetrazione * 100d,
            1d,
            100d);
        int seed = LeggiInteroSenzaLimiti("Seed riproducibile", seedPredefinito);
        decimal saldo = LeggiDecimal("Capitale virtuale iniziale", opzioni.SaldoIniziale, 0.01m, decimal.MaxValue);
        decimal puntata = LeggiDecimal("Puntata predefinita", Math.Min(opzioni.Puntata, saldo), 0.01m, saldo);
        bool h17 = LeggiSiNo("Il banco pesca sul soft 17 (H17)", opzioni.BancoPescaSuSoft17);
        bool doubleConsentito = LeggiSiNo("Double Down consentito", opzioni.RaddoppioConsentito);
        bool splitConsentito = LeggiSiNo("Split consentito", opzioni.SplitConsentito);
        bool resaConsentita = LeggiSiNo("Resa tardiva consentita", opzioni.ResaConsentita);
        int massimoMani = splitConsentito
            ? LeggiIntero("Numero massimo di mani dopo split", opzioni.NumeroMassimoMani, 2, 8)
            : opzioni.NumeroMassimoMani;
        int massimoRound = LeggiIntero(
            "Numero massimo di round (0 = nessun limite)",
            opzioni.NumeroMassimoRoundPartita ?? 0,
            0,
            1_000_000);
        ModalitaAssistenteBlackjack modalitaAssistente = LeggiModalitaAssistente();
        ProfiloAssistenteBlackjack profiloAssistente = modalitaAssistente == ModalitaAssistenteBlackjack.Disattivato
            ? ProfiloAssistenteBlackjack.StrategiaBase
            : LeggiProfiloAssistente();

        Console.WriteLine();
        Console.WriteLine("RIEPILOGO");
        Console.WriteLine($"  Giocatore: {nome}");
        Console.WriteLine($"  Sabot: {mazzi} mazzi, penetrazione {penetrazionePercentuale:0.##}%");
        Console.WriteLine($"  Seed: {seed}");
        Console.WriteLine($"  Capitale / puntata: {saldo:0.00} / {puntata:0.00}");
        Console.WriteLine($"  Banco: {(h17 ? "H17" : "S17")}");
        Console.WriteLine($"  Double / split / resa: {SiNo(doubleConsentito)} / {SiNo(splitConsentito)} / {SiNo(resaConsentita)}");
        Console.WriteLine($"  Limite round: {(massimoRound == 0 ? "nessuno" : massimoRound.ToString(CultureInfo.InvariantCulture))}");
        Console.WriteLine($"  Assistente: {modalitaAssistente} / {profiloAssistente}");
        Console.WriteLine();

        if (!LeggiSiNo("Avviare la partita", valorePredefinito: true))
        {
            return null;
        }

        RegoleBancoBlackjack regoleBanco = h17
            ? RegoleBancoBlackjack.PescaSuSoft17Attivo()
            : RegoleBancoBlackjack.StaSuSoft17();
        var regoleRound = new RegoleRoundBlackjack(
            regoleBanco,
            opzioni.MoltiplicatoreBlackjack,
            raddoppioConsentito: doubleConsentito,
            raddoppioDopoSplitConsentito: doubleConsentito,
            splitConsentito: splitConsentito,
            numeroMassimoManiDopoSplit: massimoMani,
            unaCartaSuAssiDivisi: true,
            resaTardivaConsentita: resaConsentita);
        var regoleCasino = new RegoleCasinoBlackjack(
            regoleRound,
            assicurazioneConsentita: true,
            frazioneMassimaAssicurazione: 0.5m,
            moltiplicatoreProfittoAssicurazione: 2m);

        return new ConfigurazionePartitaInterattivaBlackjack(
            nome,
            seed,
            ConfigurazioneSabot.BlackjackStandard(mazzi, penetrazionePercentuale / 100d),
            regoleCasino,
            saldo,
            puntata,
            massimoRound == 0 ? null : massimoRound,
            new ConfigurazioneAssistenteBlackjack(modalitaAssistente, profiloAssistente));
    }


    private static ModalitaAssistenteBlackjack LeggiModalitaAssistente()
    {
        Console.WriteLine();
        Console.WriteLine("Modalita assistente:");
        Console.WriteLine("  0 = Disattivato");
        Console.WriteLine("  1 = Suggerimento su richiesta (?)");
        Console.WriteLine("  2 = Assistito, consiglio automatico");
        Console.WriteLine("  3 = Esame, revisione dopo il round");
        int valore = LeggiIntero("Scelta modalita", 2, 0, 3);
        return (ModalitaAssistenteBlackjack)valore;
    }

    private static ProfiloAssistenteBlackjack LeggiProfiloAssistente()
    {
        Console.WriteLine();
        Console.WriteLine("Riferimento didattico:");
        Console.WriteLine("  0 = Strategia base coerente con S17/H17");
        Console.WriteLine("  1 = Strategia base con deviazioni Hi-Lo");
        Console.WriteLine("  2 = Valore atteso esatto sulla composizione osservabile");
        int valore = LeggiIntero("Scelta riferimento", 2, 0, 2);
        return (ProfiloAssistenteBlackjack)valore;
    }

    private static string LeggiTesto(string etichetta, string valorePredefinito)
    {
        while (true)
        {
            Console.Write($"{etichetta} [{valorePredefinito}]: ");
            string? valore = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(valore))
            {
                return valorePredefinito;
            }

            string pulito = valore.Trim();
            if (pulito.Length <= 60)
            {
                return pulito;
            }

            Console.WriteLine("Il testo non puo superare 60 caratteri.");
        }
    }

    private static int LeggiIntero(string etichetta, int valorePredefinito, int minimo, int massimo)
    {
        while (true)
        {
            Console.Write($"{etichetta} [{valorePredefinito}]: ");
            string? testo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(testo))
            {
                return valorePredefinito;
            }

            if (int.TryParse(testo, NumberStyles.Integer, CultureInfo.CurrentCulture, out int valore) &&
                valore >= minimo && valore <= massimo)
            {
                return valore;
            }

            Console.WriteLine($"Inserire un intero compreso tra {minimo} e {massimo}.");
        }
    }

    private static int LeggiInteroSenzaLimiti(string etichetta, int valorePredefinito)
    {
        while (true)
        {
            Console.Write($"{etichetta} [{valorePredefinito}]: ");
            string? testo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(testo))
            {
                return valorePredefinito;
            }

            if (int.TryParse(testo, NumberStyles.Integer, CultureInfo.CurrentCulture, out int valore))
            {
                return valore;
            }

            Console.WriteLine("Inserire un numero intero valido.");
        }
    }

    private static double LeggiDouble(string etichetta, double valorePredefinito, double minimo, double massimo)
    {
        while (true)
        {
            Console.Write($"{etichetta} [{valorePredefinito:0.##}]: ");
            string? testo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(testo))
            {
                return valorePredefinito;
            }

            string normalizzato = testo.Trim().Replace(',', '.');
            if (double.TryParse(normalizzato, NumberStyles.Float, CultureInfo.InvariantCulture, out double valore) &&
                double.IsFinite(valore) && valore >= minimo && valore <= massimo)
            {
                return valore;
            }

            Console.WriteLine($"Inserire un valore compreso tra {minimo:0.##} e {massimo:0.##}.");
        }
    }

    private static decimal LeggiDecimal(string etichetta, decimal valorePredefinito, decimal minimo, decimal massimo)
    {
        while (true)
        {
            Console.Write($"{etichetta} [{valorePredefinito:0.00}]: ");
            string? testo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(testo))
            {
                return valorePredefinito;
            }

            string normalizzato = testo.Trim().Replace(',', '.');
            if (decimal.TryParse(normalizzato, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valore) &&
                valore >= minimo && valore <= massimo)
            {
                return valore;
            }

            Console.WriteLine($"Inserire un importo compreso tra {minimo:0.00} e {massimo:0.00}.");
        }
    }

    private static bool LeggiSiNo(string etichetta, bool valorePredefinito)
    {
        string indicazione = valorePredefinito ? "S/n" : "s/N";
        while (true)
        {
            Console.Write($"{etichetta} [{indicazione}]: ");
            string? testo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(testo))
            {
                return valorePredefinito;
            }

            switch (testo.Trim().ToLowerInvariant())
            {
                case "s":
                case "si":
                case "sì":
                case "y":
                case "yes":
                    return true;
                case "n":
                case "no":
                    return false;
                default:
                    Console.WriteLine("Rispondere con S oppure N.");
                    break;
            }
        }
    }

    private static string SiNo(bool valore) => valore ? "SI" : "NO";
}
