namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;

public sealed record RisultatoSplitApprossimatoBlackjack(double ValoreAttesoSplit, long StatiMemorizzati);

/// <summary>
/// Stima l'EV dello Split valutando ogni mano con la sua strategia ottimale, senza sfruttare
/// le carte viste nelle altre mani. Per linearita del valore atteso e scambiabilita delle carte,
/// con due mani e senza resplit il valore di questa strategia e esatto ed e un limite inferiore
/// dell'EV ottimo. Con il resplit si aggiunge un'approssimazione: delle altre mani si considerano
/// rimosse le carte della coppia, ma non il rango delle rimanenti.
/// </summary>
public sealed class CalcolatoreSplitApprossimatoBlackjack
{
    private static readonly CategoriaCartaBlackjack[] Categorie = Enum.GetValues<CategoriaCartaBlackjack>();

    /// <param name="richiesta">Composizione e regole, come per il calcolo esatto.</param>
    /// <param name="copieStessoRango">
    /// Carte residue che permettono un nuovo split. Coincide con la categoria, tranne per 10, J, Q e K.
    /// </param>
    /// <param name="maniPresenti">Mani gia in gioco prima di questo split.</param>
    /// <param name="vincoli">Limite di stati e annullamento.</param>
    public RisultatoSplitApprossimatoBlackjack Calcola(
        RichiestaValoreAttesoSplitBlackjack richiesta,
        int copieStessoRango,
        int maniPresenti,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);
        ConteggiCategorieBlackjack conteggi = richiesta.ComposizioneResidua.CreaConteggiInterni();
        if (copieStessoRango < 0 || copieStessoRango > conteggi.Leggi(richiesta.CategoriaCoppia))
        {
            throw new ArgumentOutOfRangeException(nameof(copieStessoRango));
        }

        if (maniPresenti < 1 || maniPresenti >= richiesta.MassimoMani)
        {
            throw new ArgumentOutOfRangeException(nameof(maniPresenti));
        }

        var controllo = new ControlloCalcoloProbabilitaBlackjack(vincoli);
        controllo.VerificaAnnullamento();
        var calcolo = new Calcolo(richiesta, conteggi, copieStessoRango, controllo);
        return new RisultatoSplitApprossimatoBlackjack(calcolo.Valuta(maniPresenti + 1), calcolo.Stati);
    }

    private sealed class Calcolo
    {
        private readonly RichiestaValoreAttesoSplitBlackjack _richiesta;
        private readonly ConteggiCategorieBlackjack _conteggi;
        private readonly int _copieStessoRango;
        private readonly bool _unaSolaCarta;
        private readonly bool _resplitConsentito;
        private readonly CalcolatoreValoreAttesoGiocatoreBlackjack.ContestoCalcolo _contesto;
        private readonly Dictionary<int, ValoriMano> _valori = [];

        public Calcolo(
            RichiestaValoreAttesoSplitBlackjack richiesta,
            ConteggiCategorieBlackjack conteggi,
            int copieStessoRango,
            ControlloCalcoloProbabilitaBlackjack controllo)
        {
            _richiesta = richiesta;
            _conteggi = conteggi;
            _copieStessoRango = copieStessoRango;
            bool assi = richiesta.CategoriaCoppia == CategoriaCartaBlackjack.Asso;
            _unaSolaCarta = assi && richiesta.UnaCartaDopoSplitAssi;
            _resplitConsentito = !assi || richiesta.ResplitAssiConsentito;
            _contesto = new CalcolatoreValoreAttesoGiocatoreBlackjack.ContestoCalcolo(
                new RichiestaValoreAttesoGiocatoreBlackjack(
                    richiesta.ComposizioneResidua,
                    new ManoProbabilitaBlackjack(
                        [richiesta.CategoriaCoppia, richiesta.CategoriaCoppia],
                        idoneaAlBlackjackNaturale: false),
                    richiesta.CartaScopertaBanco,
                    richiesta.RegoleBanco,
                    richiesta.CondizionamentoPeek),
                controllo);
        }

        public long Stati => _contesto.StatiContinuazioneMemorizzati + _contesto.StatiBancoMemorizzatiTotali;

        public double Valuta(int mani)
        {
            _contesto.VerificaCondizionamentoPossibile(_conteggi);
            double senzaResplit = 2d * Valori(0).ConQualsiasiCarta;
            return _resplitConsentito && mani < _richiesta.MassimoMani && _copieStessoRango > 0
                ? Math.Max(senzaResplit, ConResplit(mani, incomplete: 2, complete: 0, coppieRimosse: 0))
                : senzaResplit;
        }

        /// <summary>Risolve una alla volta le seconde carte, dividendo ogni nuova coppia finche e consentito.</summary>
        private double ConResplit(int mani, int incomplete, int complete, int coppieRimosse)
        {
            if (incomplete == 0 || mani == _richiesta.MassimoMani || coppieRimosse == _copieStessoRango)
            {
                ValoriMano valori = Valori(coppieRimosse);
                return (complete * valori.SenzaNuovaCoppia) + (incomplete * valori.ConQualsiasiCarta);
            }

            // Le mani complete hanno tolto dal sabot carte che non formano una nuova coppia.
            double totale = _conteggi.Totale - coppieRimosse;
            double probabilitaCoppia = Math.Min(
                1d,
                Valori(coppieRimosse).ProbabilitaNuovaCoppia * totale / Math.Max(1d, totale - complete));
            return (probabilitaCoppia * ConResplit(mani + 1, incomplete + 1, complete, coppieRimosse + 1)) +
                ((1d - probabilitaCoppia) * ConResplit(mani, incomplete - 1, complete + 1, coppieRimosse));
        }

        private ValoriMano Valori(int coppieRimosse)
        {
            if (_valori.TryGetValue(coppieRimosse, out ValoriMano memorizzati))
            {
                return memorizzati;
            }

            CategoriaCartaBlackjack coppia = _richiesta.CategoriaCoppia;
            ConteggiCategorieBlackjack conteggi = _conteggi;
            for (int indice = 0; indice < coppieRimosse; indice++)
            {
                conteggi = conteggi.Rimuovi(coppia);
            }

            var iniziale = new StatoManoEvBlackjack(
                conteggi,
                (int)coppia,
                coppia == CategoriaCartaBlackjack.Asso,
                1,
                false);
            double tutte = 0d;
            double senzaCoppia = 0d;
            double probabilitaCoppia = 0d;
            foreach (CategoriaCartaBlackjack carta in Categorie)
            {
                double probabilita = _contesto.CalcolaProbabilitaCartaVisibile(conteggi, carta);
                if (probabilita <= 0d)
                {
                    continue;
                }

                double valore = ValutaMano(iniziale.Aggiungi(carta));
                double quotaCoppia = carta == coppia
                    ? (_copieStessoRango - coppieRimosse) / (double)conteggi.Leggi(coppia)
                    : 0d;
                tutte += probabilita * valore;
                senzaCoppia += probabilita * (1d - quotaCoppia) * valore;
                probabilitaCoppia += probabilita * quotaCoppia;
            }

            var risultato = new ValoriMano(
                tutte,
                probabilitaCoppia < 1d ? senzaCoppia / (1d - probabilitaCoppia) : 0d,
                probabilitaCoppia);
            _valori.Add(coppieRimosse, risultato);
            return risultato;
        }

        private double ValutaMano(StatoManoEvBlackjack mano)
        {
            if (_unaSolaCarta || !_contesto.PuoPescare(mano))
            {
                return _contesto.CalcolaStand(mano);
            }

            double migliore = _contesto.CalcolaContinuazioneOttimale(mano);
            return _richiesta.DoubleAfterSplitConsentito
                ? Math.Max(migliore, _contesto.CalcolaDoubleDown(mano))
                : migliore;
        }
    }

    private readonly record struct ValoriMano(
        double ConQualsiasiCarta,
        double SenzaNuovaCoppia,
        double ProbabilitaNuovaCoppia);
}
