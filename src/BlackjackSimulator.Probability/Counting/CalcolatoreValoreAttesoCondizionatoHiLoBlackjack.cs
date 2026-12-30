using System.Numerics;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Integra il motore composition-dependent M12 sulla distribuzione posteriore
/// compatibile con running count, profondita e carte correnti note.
/// </summary>
public sealed class CalcolatoreValoreAttesoCondizionatoHiLoBlackjack
{
    private const double TolleranzaConfronto = 1e-12;
    private const double Z95 = 1.959963984540054d;

    private static readonly AzioneGiocatoreBlackjack[] PrioritaSpareggio =
    [
        AzioneGiocatoreBlackjack.Stand,
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.DoubleDown,
        AzioneGiocatoreBlackjack.Split,
        AzioneGiocatoreBlackjack.Surrender
    ];

    private readonly CalcolatorePosterioriRangoHiLoBlackjack _calcolatorePosteriori = new();
    private readonly CalcolatoreValoreAttesoGiocatoreBlackjack _calcolatoreGiocatore = new();
    private readonly CalcolatoreValoreAttesoSplitBlackjack _calcolatoreSplit = new();

    public RisultatoValoreAttesoCondizionatoHiLoBlackjack Calcola(
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta,
        VincoliValoreAttesoCondizionatoHiLoBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);
        vincoli.CancellationToken.ThrowIfCancellationRequested();

        ModelloPosterioreCongiunto modello = _calcolatorePosteriori.CreaModello(
            richiesta.Posteriori,
            vincoli.CancellationToken);
        DistribuzionePosterioriRangoHiLoBlackjack posteriori = modello.CreaDistribuzioneMarginale();

        var cacheEv = new Dictionary<ChiaveComposizione, IReadOnlyDictionary<AzioneGiocatoreBlackjack, double>>();
        var accumulatori = new Dictionary<AzioneGiocatoreBlackjack, AccumulatoreMomenti>();
        Dictionary<(AzioneGiocatoreBlackjack, AzioneGiocatoreBlackjack), double>? erroriDifferenze = null;
        int numeroCampioni;
        double? massaEnumerata;

        if (vincoli.Metodo == MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto)
        {
            if (modello.NumeroStati > vincoli.MassimoStatiPosterioriEsatti)
            {
                throw new BudgetPosterioriRangoHiLoSuperatoException(
                    vincoli.MassimoStatiPosterioriEsatti,
                    modello.NumeroStati);
            }

            numeroCampioni = (int)modello.NumeroStati;
            double massaEsatta = 0d;
            modello.Enumera(
                vincoli.MassimoStatiPosterioriEsatti,
                (composizione, peso) =>
                {
                    vincoli.CancellationToken.ThrowIfCancellationRequested();
                    double probabilita = Rapporto(peso, modello.PesoTotale);
                    IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valori =
                        LeggiOCalcolaEv(composizione, richiesta, vincoli, cacheEv);
                    Aggiungi(accumulatori, valori, probabilita, ripetizioni: 1);
                    massaEsatta += probabilita;
                });
            massaEnumerata = massaEsatta;
        }
        else
        {
            numeroCampioni = vincoli.NumeroCampioni;
            massaEnumerata = null;
            var random = new Random(vincoli.Seed);
            var frequenze = new Dictionary<ChiaveComposizione, (ComposizioneSabotBlackjack Composizione, int Frequenza)>();

            for (int indice = 0; indice < numeroCampioni; indice++)
            {
                vincoli.CancellationToken.ThrowIfCancellationRequested();
                ComposizioneSabotBlackjack composizione = modello.Campiona(random);
                ChiaveComposizione chiave = ChiaveComposizione.Crea(composizione);
                if (frequenze.TryGetValue(chiave, out var esistente))
                {
                    frequenze[chiave] = (esistente.Composizione, checked(esistente.Frequenza + 1));
                }
                else
                {
                    frequenze.Add(chiave, (composizione, 1));
                }
            }

            var campioni = new List<(IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> Valori, int Frequenza)>(frequenze.Count);
            foreach ((ComposizioneSabotBlackjack composizione, int frequenza) in frequenze.Values)
            {
                IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valori =
                    LeggiOCalcolaEv(composizione, richiesta, vincoli, cacheEv);
                Aggiungi(accumulatori, valori, frequenza, frequenza);
                campioni.Add((valori, frequenza));
            }

            erroriDifferenze = CalcolaErroriDifferenze(campioni, numeroCampioni);
        }

        if (accumulatori.Count == 0)
        {
            throw new InvalidOperationException("Nessuna composizione posteriore e stata valutata.");
        }

        var statistiche = new Dictionary<AzioneGiocatoreBlackjack, StatisticaValoreAttesoCondizionatoHiLoBlackjack>();
        foreach ((AzioneGiocatoreBlackjack azione, AccumulatoreMomenti accumulatore) in accumulatori)
        {
            statistiche.Add(
                azione,
                accumulatore.CreaStatistica(
                    azione,
                    vincoli.Metodo,
                    numeroCampioni));
        }

        double massimo = statistiche.Values.Max(statistica => statistica.Media);
        IReadOnlyList<AzioneGiocatoreBlackjack> ottimali = PrioritaSpareggio
            .Where(azione =>
                statistiche.TryGetValue(azione, out StatisticaValoreAttesoCondizionatoHiLoBlackjack? statistica) &&
                statistica is not null &&
                Math.Abs(statistica.Media - massimo) <= TolleranzaConfronto)
            .ToArray();

        return new RisultatoValoreAttesoCondizionatoHiLoBlackjack(
            richiesta,
            vincoli.Metodo,
            posteriori,
            statistiche,
            ottimali,
            numeroCampioni,
            cacheEv.Count,
            modello.NumeroStati,
            massaEnumerata,
            erroriDifferenze);
    }

    private IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> LeggiOCalcolaEv(
        ComposizioneSabotBlackjack composizione,
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta,
        VincoliValoreAttesoCondizionatoHiLoBlackjack vincoli,
        IDictionary<ChiaveComposizione, IReadOnlyDictionary<AzioneGiocatoreBlackjack, double>> cache)
    {
        ChiaveComposizione chiave = ChiaveComposizione.Crea(composizione);
        if (cache.TryGetValue(chiave, out IReadOnlyDictionary<AzioneGiocatoreBlackjack, double>? memorizzato))
        {
            return memorizzato!;
        }

        var vincoliM12 = new VincoliCalcoloProbabilitaBlackjack(
            vincoli.MassimoStatiMotorePerComposizione,
            vincoli.CancellationToken);
        var richiestaM12 = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            richiesta.ManoGiocatore,
            richiesta.CartaScopertaBanco,
            richiesta.RegoleBanco,
            richiesta.CondizionamentoPeek,
            richiesta.MoltiplicatoreVincitaBlackjack,
            richiesta.RaddoppioConsentito,
            richiesta.ResaTardivaConsentita);
        RisultatoCalcoloValoreAttesoBlackjack risultato = _calcolatoreGiocatore.Calcola(
            richiestaM12,
            vincoliM12);
        var valori = new Dictionary<AzioneGiocatoreBlackjack, double>(risultato.ValoriAttesi);

        if (richiesta.SplitConsentito)
        {
            CategoriaCartaBlackjack coppia = richiesta.ManoGiocatore.Carte[0];
            var richiestaSplit = new RichiestaValoreAttesoSplitBlackjack(
                composizione,
                coppia,
                richiesta.CartaScopertaBanco,
                richiesta.RegoleBanco,
                richiesta.CondizionamentoPeek,
                richiesta.DoubleAfterSplitConsentito,
                richiesta.MassimoManiSplit,
                richiesta.ResplitAssiConsentito,
                richiesta.UnaCartaDopoSplitAssi);
            RisultatoCalcoloValoreAttesoSplitBlackjack split = _calcolatoreSplit.Calcola(
                richiestaSplit,
                vincoliM12);
            valori[AzioneGiocatoreBlackjack.Split] = split.ValoreAttesoSplit;
        }

        cache.Add(chiave, valori);
        return valori;
    }

    private static void Aggiungi(
        IDictionary<AzioneGiocatoreBlackjack, AccumulatoreMomenti> accumulatori,
        IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valori,
        double peso,
        int ripetizioni)
    {
        if (accumulatori.Count > 0 &&
            !accumulatori.Keys.OrderBy(azione => azione)
                .SequenceEqual(valori.Keys.OrderBy(azione => azione)))
        {
            throw new InvalidOperationException(
                "Le azioni disponibili cambiano tra composizioni posteriori: l'EV medio non e definito in modo uniforme.");
        }

        foreach ((AzioneGiocatoreBlackjack azione, double valore) in valori)
        {
            if (!double.IsFinite(valore))
            {
                throw new InvalidOperationException("Il motore M12 ha restituito un EV non finito.");
            }

            if (!accumulatori.TryGetValue(azione, out AccumulatoreMomenti? accumulatore))
            {
                accumulatore = new AccumulatoreMomenti();
                accumulatori.Add(azione, accumulatore);
            }

            accumulatore!.Aggiungi(valore, peso, ripetizioni);
        }
    }

    /// <summary>
    /// Errore standard della differenza media tra ogni coppia di azioni. Le azioni sono valutate
    /// sulle stesse composizioni, quindi conta la varianza delle differenze, non la somma delle varianze.
    /// </summary>
    private static Dictionary<(AzioneGiocatoreBlackjack, AzioneGiocatoreBlackjack), double> CalcolaErroriDifferenze(
        IReadOnlyList<(IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> Valori, int Frequenza)> campioni,
        int numeroCampioni)
    {
        var errori = new Dictionary<(AzioneGiocatoreBlackjack, AzioneGiocatoreBlackjack), double>();
        AzioneGiocatoreBlackjack[] azioni = campioni[0].Valori.Keys.ToArray();
        foreach (AzioneGiocatoreBlackjack prima in azioni)
        {
            foreach (AzioneGiocatoreBlackjack seconda in azioni)
            {
                double media = campioni.Sum(campione =>
                    campione.Frequenza * (campione.Valori[prima] - campione.Valori[seconda])) / numeroCampioni;
                double scarti = campioni.Sum(campione =>
                {
                    double scarto = campione.Valori[prima] - campione.Valori[seconda] - media;
                    return campione.Frequenza * scarto * scarto;
                });
                errori[(prima, seconda)] = numeroCampioni > 1
                    ? Math.Sqrt(scarti / (numeroCampioni - 1d) / numeroCampioni)
                    : 0d;
            }
        }

        return errori;
    }

    private static double Rapporto(BigInteger numeratore, BigInteger denominatore) =>
        (double)numeratore / (double)denominatore;

    private sealed class AccumulatoreMomenti
    {
        private double _massa;
        private double _somma;
        private double _sommaQuadrati;
        private double _minimo = double.PositiveInfinity;
        private double _massimo = double.NegativeInfinity;
        private int _osservazioni;

        public void Aggiungi(double valore, double peso, int ripetizioni)
        {
            _massa += peso;
            _somma += peso * valore;
            _sommaQuadrati += peso * valore * valore;
            _minimo = Math.Min(_minimo, valore);
            _massimo = Math.Max(_massimo, valore);
            _osservazioni = checked(_osservazioni + ripetizioni);
        }

        public StatisticaValoreAttesoCondizionatoHiLoBlackjack CreaStatistica(
            AzioneGiocatoreBlackjack azione,
            MetodoIntegrazioneEvCondizionatoHiLoBlackjack metodo,
            int numeroCampioni)
        {
            double media = _somma / _massa;
            double varianzaPopolazione = Math.Max(0d, (_sommaQuadrati / _massa) - (media * media));
            double deviazione = Math.Sqrt(varianzaPopolazione);
            double? erroreStandard = null;
            double? inferiore = null;
            double? superiore = null;

            if (metodo == MetodoIntegrazioneEvCondizionatoHiLoBlackjack.CampionamentoPosteriore)
            {
                double varianzaCampionaria = numeroCampioni > 1
                    ? Math.Max(0d, (_sommaQuadrati - ((_somma * _somma) / _massa)) / (numeroCampioni - 1d))
                    : 0d;
                erroreStandard = Math.Sqrt(varianzaCampionaria / numeroCampioni);
                inferiore = media - (Z95 * erroreStandard.Value);
                superiore = media + (Z95 * erroreStandard.Value);
            }

            return new StatisticaValoreAttesoCondizionatoHiLoBlackjack(
                azione,
                media,
                deviazione,
                _minimo,
                _massimo,
                _osservazioni,
                erroreStandard,
                inferiore,
                superiore);
        }
    }

    private readonly record struct ChiaveComposizione(
        int Assi,
        int Due,
        int Tre,
        int Quattro,
        int Cinque,
        int Sei,
        int Sette,
        int Otto,
        int Nove,
        int Dieci)
    {
        public static ChiaveComposizione Crea(ComposizioneSabotBlackjack composizione) => new(
            composizione.Assi,
            composizione.Due,
            composizione.Tre,
            composizione.Quattro,
            composizione.Cinque,
            composizione.Sei,
            composizione.Sette,
            composizione.Otto,
            composizione.Nove,
            composizione.CarteValoreDieci);
    }
}
