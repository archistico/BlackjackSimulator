namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Stima rischio di rovina e drawdown usando i momenti M15.1.
/// Gli incrementi simulati sono gaussiani, indipendenti e stazionari: il risultato
/// e un modello di rischio dichiarato, non una previsione esatta o una raccomandazione.
/// </summary>
public sealed class CalcolatoreRischioBankrollHiLoBlackjack
{
    private const double Z95 = 1.959963984540054d;
    private const double SogliaCoda = 3d;
    private const string IpotesiModello =
        "Monte Carlo con incrementi gaussiani indipendenti e stazionari derivati dai primi due momenti M15.1; " +
        "rovina osservata a passi discreti e assorbente. Le stime browniane sono approssimazioni continue, " +
        "non includono dipendenza seriale, code reali o garanzie e non sono raccomandazioni finanziarie.";

    public RisultatoRischioBankrollHiLoBlackjack Calcola(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        RichiestaAnalisiRischioBankrollHiLoBlackjack richiesta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spread);
        ArgumentNullException.ThrowIfNull(richiesta);
        VerificaSpread(spread);

        var generatoreSeed = new Random(richiesta.Seed);
        var bankrollFinali = new double[richiesta.NumeroSimulazioni];
        var drawdownMassimi = new double[richiesta.NumeroSimulazioni];
        int rovine = 0;
        long sommaTempiRovina = 0;
        int chiusureInProfitto = 0;
        double deviazione = spread.DeviazioneStandardProfittoPerOsservazione;

        for (int simulazione = 0; simulazione < richiesta.NumeroSimulazioni; simulazione++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var casuale = new Random(generatoreSeed.Next());
            double bankroll = richiesta.BankrollIniziale;
            double picco = bankroll;
            double drawdownMassimo = 0d;

            for (int osservazione = 1; osservazione <= richiesta.NumeroOsservazioni; osservazione++)
            {
                double incremento = spread.ProfittoAttesoPerOsservazione;
                if (deviazione > 0d)
                {
                    incremento += deviazione * ProssimoNormaleStandard(casuale);
                }

                bankroll += incremento;
                if (bankroll <= richiesta.SogliaRovina)
                {
                    bankroll = richiesta.SogliaRovina;
                    drawdownMassimo = Math.Max(drawdownMassimo, picco - bankroll);
                    rovine++;
                    sommaTempiRovina += osservazione;
                    break;
                }

                picco = Math.Max(picco, bankroll);
                drawdownMassimo = Math.Max(drawdownMassimo, picco - bankroll);
            }

            bankrollFinali[simulazione] = bankroll;
            drawdownMassimi[simulazione] = drawdownMassimo;
            if (bankroll > richiesta.BankrollIniziale)
            {
                chiusureInProfitto++;
            }
        }

        Array.Sort(bankrollFinali);
        Array.Sort(drawdownMassimi);
        double probabilitaRovina = (double)rovine / richiesta.NumeroSimulazioni;
        double erroreStandard = Math.Sqrt(
            probabilitaRovina * (1d - probabilitaRovina) / richiesta.NumeroSimulazioni);
        double margine = Z95 * erroreStandard;

        return new RisultatoRischioBankrollHiLoBlackjack(
            spread.NomeSpread,
            richiesta,
            probabilitaRovina,
            erroreStandard,
            Math.Max(0d, probabilitaRovina - margine),
            Math.Min(1d, probabilitaRovina + margine),
            CalcolaRischioBrownianoOrizzonte(spread, richiesta),
            CalcolaRischioBrownianoAsintotico(spread, richiesta),
            (double)chiusureInProfitto / richiesta.NumeroSimulazioni,
            bankrollFinali.Average(),
            Percentile(bankrollFinali, 0.5d),
            drawdownMassimi.Average(),
            Percentile(drawdownMassimi, 0.5d),
            Percentile(drawdownMassimi, 0.95d),
            rovine == 0 ? null : (double)sommaTempiRovina / rovine,
            IpotesiModello);
    }

    public RisultatoConfrontoRischioBankrollHiLoBlackjack Confronta(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        IReadOnlyList<RichiestaAnalisiRischioBankrollHiLoBlackjack> richieste,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spread);
        ArgumentNullException.ThrowIfNull(richieste);
        if (richieste.Count == 0)
        {
            throw new ArgumentException("E richiesto almeno uno scenario di bankroll.", nameof(richieste));
        }

        if (richieste.Select(richiesta => richiesta.BankrollIniziale).Distinct().Count() != richieste.Count)
        {
            throw new ArgumentException("I bankroll iniziali degli scenari devono essere univoci.", nameof(richieste));
        }

        var risultati = new List<RisultatoRischioBankrollHiLoBlackjack>(richieste.Count);
        foreach (RichiestaAnalisiRischioBankrollHiLoBlackjack richiesta in richieste)
        {
            risultati.Add(Calcola(spread, richiesta, cancellationToken));
        }

        return new RisultatoConfrontoRischioBankrollHiLoBlackjack(spread, risultati);
    }

    internal static double CalcolaRischioBrownianoOrizzonte(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        RichiestaAnalisiRischioBankrollHiLoBlackjack richiesta)
    {
        double distanza = richiesta.BankrollIniziale - richiesta.SogliaRovina;
        double media = spread.ProfittoAttesoPerOsservazione;
        double varianza = spread.VarianzaProfittoPerOsservazione;
        double orizzonte = richiesta.NumeroOsservazioni;
        if (varianza == 0d)
        {
            return media < 0d && distanza + (media * orizzonte) <= 0d ? 1d : 0d;
        }

        double scala = Math.Sqrt(varianza * orizzonte);
        double primo = DistribuzioneNormaleStandard((-distanza - (media * orizzonte)) / scala);
        double zSecondo = (-distanza + (media * orizzonte)) / scala;
        double logSecondo = (-2d * media * distanza / varianza) + LogDistribuzioneNormaleStandard(zSecondo);
        double secondo = logSecondo >= 0d ? 1d : Math.Exp(logSecondo);
        return Math.Clamp(primo + secondo, 0d, 1d);
    }

    internal static double CalcolaRischioBrownianoAsintotico(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        RichiestaAnalisiRischioBankrollHiLoBlackjack richiesta)
    {
        double media = spread.ProfittoAttesoPerOsservazione;
        double varianza = spread.VarianzaProfittoPerOsservazione;
        if (varianza == 0d)
        {
            return media < 0d ? 1d : 0d;
        }

        if (media <= 0d)
        {
            return 1d;
        }

        double distanza = richiesta.BankrollIniziale - richiesta.SogliaRovina;
        return Math.Exp(-2d * media * distanza / varianza);
    }

    private static void VerificaSpread(RisultatoVarianzaSpreadHiLoBlackjack spread)
    {
        if (string.IsNullOrWhiteSpace(spread.NomeSpread) ||
            !double.IsFinite(spread.ProfittoAttesoPerOsservazione) ||
            !double.IsFinite(spread.VarianzaProfittoPerOsservazione) ||
            spread.VarianzaProfittoPerOsservazione < 0d ||
            !double.IsFinite(spread.DeviazioneStandardProfittoPerOsservazione) ||
            spread.DeviazioneStandardProfittoPerOsservazione < 0d ||
            Math.Abs(
                spread.DeviazioneStandardProfittoPerOsservazione *
                spread.DeviazioneStandardProfittoPerOsservazione -
                spread.VarianzaProfittoPerOsservazione) > 1e-9 * Math.Max(1d, spread.VarianzaProfittoPerOsservazione))
        {
            throw new ArgumentException("I momenti dello spread non sono validi o coerenti.", nameof(spread));
        }
    }

    private static double ProssimoNormaleStandard(Random casuale)
    {
        double u1 = 1d - casuale.NextDouble();
        double u2 = casuale.NextDouble();
        return Math.Sqrt(-2d * Math.Log(u1)) * Math.Cos(2d * Math.PI * u2);
    }

    private static double Percentile(IReadOnlyList<double> ordinati, double probabilita)
    {
        double posizione = (ordinati.Count - 1) * probabilita;
        int inferiore = (int)Math.Floor(posizione);
        int superiore = (int)Math.Ceiling(posizione);
        if (inferiore == superiore)
        {
            return ordinati[inferiore];
        }

        double pesoSuperiore = posizione - inferiore;
        return ordinati[inferiore] + ((ordinati[superiore] - ordinati[inferiore]) * pesoSuperiore);
    }

    private static double DistribuzioneNormaleStandard(double valore)
    {
        // Le code si calcolano direttamente: 1 - (1 - coda) perderebbe ogni cifra significativa.
        if (valore < -SogliaCoda)
        {
            return Densita(valore) * RapportoDiMills(-valore);
        }

        if (valore > SogliaCoda)
        {
            return 1d - (Densita(valore) * RapportoDiMills(valore));
        }

        // Serie di Marsaglia: Phi(x) = 1/2 + phi(x) * (x + x^3/3 + x^5/(3*5) + ...).
        double termine = valore;
        double somma = valore;
        for (int divisore = 3; Math.Abs(termine) > 1e-17; divisore += 2)
        {
            termine *= valore * valore / divisore;
            somma += termine;
        }

        return 0.5d + (Densita(valore) * somma);
    }

    private static double LogDistribuzioneNormaleStandard(double valore) =>
        valore < -SogliaCoda
            ? (-0.5d * valore * valore) - (0.5d * Math.Log(2d * Math.PI)) + Math.Log(RapportoDiMills(-valore))
            : Math.Log(DistribuzioneNormaleStandard(valore));

    private static double Densita(double valore) =>
        Math.Exp(-0.5d * valore * valore) / Math.Sqrt(2d * Math.PI);

    /// <summary>Coda superiore divisa per la densita, con frazione continua; valida oltre la soglia.</summary>
    private static double RapportoDiMills(double valore)
    {
        double denominatore = valore;
        for (int indice = 100; indice >= 1; indice--)
        {
            denominatore = valore + (indice / denominatore);
        }

        return 1d / denominatore;
    }
}
