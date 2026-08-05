using System.Globalization;

namespace BlackjackSimulator.ConsoleApp;

internal enum TipoStrategiaConsole
{
    Base,
    Ingenua,
    Casuale,
    Conteggio
}

internal enum TipoAssicurazioneConsole
{
    Mai,
    Sempre,
    Conteggio
}

internal sealed record OpzioniConsole
{
    public int NumeroMazzi { get; init; } = 6;

    public int JollyPerMazzo { get; init; }

    public double Penetrazione { get; init; } = 0.75;

    public int CarteDaMostrare { get; init; } = 5;

    public int? Seed { get; init; }

    public bool BancoPescaSuSoft17 { get; init; }

    public decimal SaldoIniziale { get; init; } = 100m;

    public decimal Puntata { get; init; } = 10m;

    public decimal MoltiplicatoreBlackjack { get; init; } = 1.5m;

    public TipoStrategiaConsole Strategia { get; init; } = TipoStrategiaConsole.Base;

    public bool RaddoppioConsentito { get; init; } = true;

    public bool SplitConsentito { get; init; } = true;

    public bool ResaConsentita { get; init; }

    public int NumeroMassimoMani { get; init; } = 4;

    public int NumeroRound { get; init; } = 1;

    public double LivelloConfidenza { get; init; } = 0.95;

    public bool ConfrontaStrategie { get; init; }

    public bool ConfrontaConteggio { get; init; }

    public bool ConfrontaNumeroMazzi { get; init; }

    public int UnitaMassimeSpread { get; init; } = 8;

    public string? PercorsoCsv { get; init; }

    public string? CartellaReport { get; init; }

    public int NumeroSessioniReport { get; init; } = 100;

    public int RoundPerSessioneReport { get; init; } = 1000;

    public int MassimoPuntiReport { get; init; } = 500;

    public bool ModalitaCasino { get; init; }

    public int NumeroGiocatori { get; init; } = 3;

    public bool NumeroGiocatoriSpecificato { get; init; }

    public TipoAssicurazioneConsole Assicurazione { get; init; } = TipoAssicurazioneConsole.Mai;

    public bool AssicurazioneSpecificata { get; init; }

    public decimal PuntataPerfectPairs { get; init; }

    public bool PuntataPerfectPairsSpecificata { get; init; }

    public decimal PuntataVentunoPiuTre { get; init; }

    public bool PuntataVentunoPiuTreSpecificata { get; init; }

    public bool ModalitaGioco { get; init; }

    public int? NumeroMassimoRoundPartita { get; init; }

    public string? PercorsoTrascrizione { get; init; }

    public string? PercorsoValutazioneJson { get; init; }

    public string? PercorsoValutazioneCsv { get; init; }

    public bool AllenamentoErrori { get; init; }

    public int MassimoEserciziAllenamento { get; init; } = 10;

    public bool MostraAiuto { get; init; }

    public string? ArgomentoAiuto { get; init; }

    public bool MostraPreset { get; init; }

    public bool ModalitaTui { get; init; }

    public bool ModalitaSessione =>
        ModalitaGioco ||
        NumeroRound > 1 ||
        ModalitaCasino ||
        ConfrontaStrategie ||
        ConfrontaConteggio ||
        ConfrontaNumeroMazzi ||
        Strategia == TipoStrategiaConsole.Conteggio ||
        PercorsoCsv is not null ||
        CartellaReport is not null;

    public static OpzioniConsole Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        args = NormalizzatoreComandiConsole.Normalizza(args);

        var opzioni = new OpzioniConsole();
        bool argomentoOperativoSpecificato = false;

        for (int indice = 0; indice < args.Length; indice++)
        {
            string argomento = args[indice];
            if (argomento is not "--tui" and not "--help" and not "-h" and not "--help-argomento" and not "--presets")
            {
                argomentoOperativoSpecificato = true;
            }

            switch (argomento)
            {
                case "--help":
                case "-h":
                    opzioni = opzioni with { MostraAiuto = true };
                    break;
                case "--help-argomento":
                    opzioni = opzioni with
                    {
                        MostraAiuto = true,
                        ArgomentoAiuto = LeggiValore(args, ref indice, argomento)
                    };
                    break;
                case "--presets":
                    opzioni = opzioni with { MostraPreset = true };
                    break;
                case "--tui":
                    opzioni = opzioni with { ModalitaTui = true };
                    break;
                case "--mazzi":
                    opzioni = opzioni with { NumeroMazzi = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--jolly":
                    opzioni = opzioni with { JollyPerMazzo = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--penetrazione":
                    opzioni = opzioni with { Penetrazione = LeggiDouble(args, ref indice, argomento) };
                    break;
                case "--carte":
                    opzioni = opzioni with { CarteDaMostrare = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--seed":
                    opzioni = opzioni with { Seed = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--saldo":
                    opzioni = opzioni with { SaldoIniziale = LeggiDecimal(args, ref indice, argomento) };
                    break;
                case "--puntata":
                    opzioni = opzioni with { Puntata = LeggiDecimal(args, ref indice, argomento) };
                    break;
                case "--pagamento-blackjack":
                    opzioni = opzioni with { MoltiplicatoreBlackjack = LeggiDecimal(args, ref indice, argomento) };
                    break;
                case "--strategia":
                    opzioni = opzioni with { Strategia = LeggiStrategia(args, ref indice, argomento) };
                    break;
                case "--max-mani":
                    opzioni = opzioni with { NumeroMassimoMani = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--round":
                    opzioni = opzioni with { NumeroRound = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--confidenza":
                    opzioni = opzioni with { LivelloConfidenza = LeggiDouble(args, ref indice, argomento) };
                    break;
                case "--confronta":
                    opzioni = opzioni with { ConfrontaStrategie = true };
                    break;
                case "--confronta-conteggio":
                    opzioni = opzioni with { ConfrontaConteggio = true };
                    break;
                case "--confronta-mazzi":
                    opzioni = opzioni with { ConfrontaNumeroMazzi = true };
                    break;
                case "--spread-max":
                    opzioni = opzioni with { UnitaMassimeSpread = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--csv":
                    opzioni = opzioni with { PercorsoCsv = LeggiValore(args, ref indice, argomento) };
                    break;
                case "--report":
                    opzioni = opzioni with { CartellaReport = LeggiValore(args, ref indice, argomento) };
                    break;
                case "--sessioni-report":
                    opzioni = opzioni with { NumeroSessioniReport = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--round-sessione-report":
                    opzioni = opzioni with { RoundPerSessioneReport = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--punti-report":
                    opzioni = opzioni with { MassimoPuntiReport = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--casino":
                    opzioni = opzioni with { ModalitaCasino = true };
                    break;
                case "--gioca":
                case "--play":
                    opzioni = opzioni with { ModalitaGioco = true };
                    break;
                case "--max-round-partita":
                    opzioni = opzioni with { NumeroMassimoRoundPartita = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--trascrizione":
                    opzioni = opzioni with { PercorsoTrascrizione = LeggiValore(args, ref indice, argomento) };
                    break;
                case "--valutazione-json":
                    opzioni = opzioni with { PercorsoValutazioneJson = LeggiValore(args, ref indice, argomento) };
                    break;
                case "--valutazione-csv":
                    opzioni = opzioni with { PercorsoValutazioneCsv = LeggiValore(args, ref indice, argomento) };
                    break;
                case "--allenamento-errori":
                    opzioni = opzioni with { AllenamentoErrori = true };
                    break;
                case "--max-esercizi":
                    opzioni = opzioni with { MassimoEserciziAllenamento = LeggiIntero(args, ref indice, argomento) };
                    break;
                case "--giocatori":
                    opzioni = opzioni with
                    {
                        NumeroGiocatori = LeggiIntero(args, ref indice, argomento),
                        NumeroGiocatoriSpecificato = true
                    };
                    break;
                case "--assicurazione":
                    opzioni = opzioni with
                    {
                        Assicurazione = LeggiAssicurazione(args, ref indice, argomento),
                        AssicurazioneSpecificata = true
                    };
                    break;
                case "--perfect-pairs":
                    opzioni = opzioni with
                    {
                        PuntataPerfectPairs = LeggiDecimal(args, ref indice, argomento),
                        PuntataPerfectPairsSpecificata = true
                    };
                    break;
                case "--ventuno-piu-tre":
                case "--21+3":
                    opzioni = opzioni with
                    {
                        PuntataVentunoPiuTre = LeggiDecimal(args, ref indice, argomento),
                        PuntataVentunoPiuTreSpecificata = true
                    };
                    break;
                case "--banco-pesca-soft17":
                    opzioni = opzioni with { BancoPescaSuSoft17 = true };
                    break;
                case "--no-double":
                    opzioni = opzioni with { RaddoppioConsentito = false };
                    break;
                case "--no-split":
                    opzioni = opzioni with { SplitConsentito = false };
                    break;
                case "--resa":
                    opzioni = opzioni with { ResaConsentita = true };
                    break;
                default:
                    throw new ArgumentException($"Argomento non riconosciuto: {argomento}");
            }
        }

        if (opzioni.ModalitaTui && argomentoOperativoSpecificato)
        {
            throw new ArgumentException(
                "--tui deve essere usato da solo; le modalita operative si scelgono dalla shell TUI.");
        }

        opzioni.Valida();
        return opzioni;
    }

    private void Valida()
    {
        if (CarteDaMostrare < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(CarteDaMostrare));
        }

        if (SaldoIniziale < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(SaldoIniziale));
        }

        if (Puntata <= 0 || (!ModalitaSessione && Puntata > SaldoIniziale))
        {
            throw new ArgumentException(
                ModalitaSessione
                    ? "La puntata deve essere positiva."
                    : "La puntata deve essere positiva e non superare il saldo iniziale.");
        }

        if (MoltiplicatoreBlackjack <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MoltiplicatoreBlackjack));
        }

        if (NumeroMassimoMani is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(
                nameof(NumeroMassimoMani),
                "Il numero massimo di mani deve essere compreso tra 2 e 8.");
        }

        if (NumeroRound <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(NumeroRound), "Il numero di round deve essere positivo.");
        }

        if (!double.IsFinite(LivelloConfidenza) || LivelloConfidenza <= 0 || LivelloConfidenza >= 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(LivelloConfidenza),
                "Il livello di confidenza deve essere compreso tra 0 e 1, estremi esclusi.");
        }

        if (UnitaMassimeSpread is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(UnitaMassimeSpread),
                "Le unita massime dello spread devono essere comprese tra 1 e 100.");
        }

        if (NumeroGiocatori is < 1 or > 7)
        {
            throw new ArgumentOutOfRangeException(
                nameof(NumeroGiocatori),
                "Il numero di giocatori al tavolo deve essere compreso tra 1 e 7.");
        }

        if (PuntataPerfectPairs < 0m || PuntataVentunoPiuTre < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(PuntataPerfectPairs),
                "Le puntate aggiuntive non possono essere negative.");
        }

        int confrontiAttivi =
            (ConfrontaStrategie ? 1 : 0) +
            (ConfrontaConteggio ? 1 : 0) +
            (ConfrontaNumeroMazzi ? 1 : 0);
        if (confrontiAttivi > 1)
        {
            throw new ArgumentException(
                "Usare una sola modalita di confronto tra --confronta, --confronta-conteggio e --confronta-mazzi.");
        }

        if (ModalitaCasino && confrontiAttivi > 0)
        {
            throw new ArgumentException("La modalita --casino non puo essere combinata con le modalita di confronto M5/M6.");
        }

        if (ModalitaGioco &&
            (ModalitaCasino || CartellaReport is not null || PercorsoCsv is not null || confrontiAttivi > 0 || NumeroRound > 1))
        {
            throw new ArgumentException(
                "--gioca non puo essere combinato con --casino, --report, --csv, --round o le modalita di confronto.");
        }

        if (NumeroMassimoRoundPartita is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(NumeroMassimoRoundPartita),
                "Il limite dei round della partita deve essere positivo.");
        }

        if (NumeroMassimoRoundPartita.HasValue && !ModalitaGioco)
        {
            throw new ArgumentException("--max-round-partita richiede --gioca.");
        }

        if (ModalitaGioco &&
            (NumeroGiocatoriSpecificato ||
             AssicurazioneSpecificata ||
             PuntataPerfectPairsSpecificata ||
             PuntataVentunoPiuTreSpecificata))
        {
            throw new ArgumentException(
                "Le opzioni del tavolo automatico e delle side bet non sono disponibili con --gioca.");
        }

        if (PercorsoTrascrizione is not null && !ModalitaGioco)
        {
            throw new ArgumentException("--trascrizione richiede --gioca.");
        }

        if (PercorsoTrascrizione is not null && string.IsNullOrWhiteSpace(PercorsoTrascrizione))
        {
            throw new ArgumentException("Il percorso della trascrizione non puo essere vuoto.");
        }

        if ((PercorsoValutazioneJson is not null ||
             PercorsoValutazioneCsv is not null ||
             AllenamentoErrori) &&
            !ModalitaGioco)
        {
            throw new ArgumentException(
                "--valutazione-json, --valutazione-csv e --allenamento-errori richiedono --gioca.");
        }

        if (PercorsoValutazioneJson is not null && string.IsNullOrWhiteSpace(PercorsoValutazioneJson))
        {
            throw new ArgumentException("Il percorso JSON della valutazione non puo essere vuoto.");
        }

        if (PercorsoValutazioneCsv is not null && string.IsNullOrWhiteSpace(PercorsoValutazioneCsv))
        {
            throw new ArgumentException("Il percorso CSV della valutazione non puo essere vuoto.");
        }

        if (MassimoEserciziAllenamento is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MassimoEserciziAllenamento),
                "Il numero massimo di esercizi deve essere compreso tra 1 e 100.");
        }

        if (CartellaReport is not null && ModalitaCasino)
        {
            throw new ArgumentException(
                "--report include gia l'analisi del casino e non deve essere combinato con --casino.");
        }

        if (!ModalitaCasino &&
            !ModalitaGioco &&
            CartellaReport is null &&
            (NumeroGiocatoriSpecificato ||
             AssicurazioneSpecificata ||
             PuntataPerfectPairsSpecificata ||
             PuntataVentunoPiuTreSpecificata))
        {
            throw new ArgumentException(
                "Le opzioni --giocatori, --assicurazione, --perfect-pairs e --ventuno-piu-tre richiedono --casino; --report accetta giocatori e importi side bet senza --casino.");
        }

        if (CartellaReport is not null && AssicurazioneSpecificata)
        {
            throw new ArgumentException(
                "Il report confronta internamente le strategie assicurative: non usare --assicurazione insieme a --report.");
        }

        if (CartellaReport is not null && string.IsNullOrWhiteSpace(CartellaReport))
        {
            throw new ArgumentException("La cartella del report non puo essere vuota.", nameof(CartellaReport));
        }

        if (NumeroSessioniReport is < 2 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(NumeroSessioniReport));
        }

        if (RoundPerSessioneReport is < 1 or > 10_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(RoundPerSessioneReport));
        }

        if (MassimoPuntiReport is < 10 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(MassimoPuntiReport));
        }

        if (CartellaReport is not null && (PercorsoCsv is not null || confrontiAttivi > 0))
        {
            throw new ArgumentException(
                "--report include gia CSV e confronti: non combinarlo con --csv o con le opzioni --confronta*. ");
        }

        if (PercorsoCsv is not null && string.IsNullOrWhiteSpace(PercorsoCsv))
        {
            throw new ArgumentException("Il percorso CSV non puo essere vuoto.", nameof(PercorsoCsv));
        }
    }

    private static TipoStrategiaConsole LeggiStrategia(
        string[] args,
        ref int indice,
        string nomeArgomento)
    {
        string valore = LeggiValore(args, ref indice, nomeArgomento).ToLowerInvariant();
        return valore switch
        {
            "base" => TipoStrategiaConsole.Base,
            "ingenua" => TipoStrategiaConsole.Ingenua,
            "casuale" => TipoStrategiaConsole.Casuale,
            "conteggio" or "hilo" or "hi-lo" => TipoStrategiaConsole.Conteggio,
            _ => throw new ArgumentException(
                "La strategia deve essere base, ingenua, casuale oppure conteggio.")
        };
    }


    private static TipoAssicurazioneConsole LeggiAssicurazione(
        string[] args,
        ref int indice,
        string nomeArgomento)
    {
        string valore = LeggiValore(args, ref indice, nomeArgomento).ToLowerInvariant();
        return valore switch
        {
            "mai" => TipoAssicurazioneConsole.Mai,
            "sempre" => TipoAssicurazioneConsole.Sempre,
            "conteggio" or "hilo" or "hi-lo" => TipoAssicurazioneConsole.Conteggio,
            _ => throw new ArgumentException("L'assicurazione deve essere mai, sempre oppure conteggio.")
        };
    }

    private static int LeggiIntero(string[] args, ref int indice, string nomeArgomento)
    {
        string valore = LeggiValore(args, ref indice, nomeArgomento);
        if (!int.TryParse(valore, NumberStyles.Integer, CultureInfo.InvariantCulture, out int risultato))
        {
            throw new ArgumentException($"Il valore di {nomeArgomento} deve essere un numero intero.");
        }

        return risultato;
    }

    private static double LeggiDouble(string[] args, ref int indice, string nomeArgomento)
    {
        string valore = NormalizzaSeparatoreDecimale(LeggiValore(args, ref indice, nomeArgomento));
        if (!double.TryParse(valore, NumberStyles.Float, CultureInfo.InvariantCulture, out double risultato))
        {
            throw new ArgumentException($"Il valore di {nomeArgomento} deve essere un numero decimale.");
        }

        return risultato;
    }

    private static decimal LeggiDecimal(string[] args, ref int indice, string nomeArgomento)
    {
        string valore = NormalizzaSeparatoreDecimale(LeggiValore(args, ref indice, nomeArgomento));
        if (!decimal.TryParse(valore, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal risultato))
        {
            throw new ArgumentException($"Il valore di {nomeArgomento} deve essere un importo decimale.");
        }

        return risultato;
    }

    private static string NormalizzaSeparatoreDecimale(string valore) => valore.Replace(',', '.');

    private static string LeggiValore(string[] args, ref int indice, string nomeArgomento)
    {
        int indiceValore = indice + 1;
        if (indiceValore >= args.Length)
        {
            throw new ArgumentException($"Manca il valore dopo {nomeArgomento}.");
        }

        indice = indiceValore;
        return args[indiceValore];
    }
}
