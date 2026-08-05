namespace BlackjackSimulator.Probability.Player;

using System.Globalization;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;

/// <summary>
/// Calcola con enumerazione esaustiva l'EV complessivo delle mani nate da uno Split.
/// Le mani condividono composizione residua e carta coperta; non vengono trattate come eventi indipendenti.
/// </summary>
public sealed class CalcolatoreValoreAttesoSplitBlackjack
{
    public const double Tolleranza = 1e-12;

    private static readonly CategoriaCartaBlackjack[] Categorie = Enum.GetValues<CategoriaCartaBlackjack>();

    public RisultatoCalcoloValoreAttesoSplitBlackjack Calcola(
        RichiestaValoreAttesoSplitBlackjack richiesta) =>
        Calcola(richiesta, VincoliCalcoloProbabilitaBlackjack.NessunLimite);

    public RisultatoCalcoloValoreAttesoSplitBlackjack Calcola(
        RichiestaValoreAttesoSplitBlackjack richiesta,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);
        var controllo = new ControlloCalcoloProbabilitaBlackjack(vincoli);
        controllo.VerificaAnnullamento();
        var contesto = new Contesto(richiesta, controllo);
        double valore = contesto.Calcola();
        return new RisultatoCalcoloValoreAttesoSplitBlackjack(
            valore,
            contesto.StatiMemorizzati,
            contesto.CacheHit,
            contesto.DistribuzioniBancoCalcolate,
            contesto.StatiBancoMemorizzatiTotali,
            contesto.CacheHitBancoTotali);
    }

    private sealed class Contesto
    {
        private readonly RichiestaValoreAttesoSplitBlackjack _richiesta;
        private readonly CategoriaCartaBlackjack? _categoriaEsclusaComeHole;
        private readonly Dictionary<string, double> _cache = new(StringComparer.Ordinal);
        private readonly Dictionary<ConteggiCategorieBlackjack, DistribuzioneEsitiBancoBlackjack> _cacheBanco = [];
        private readonly CalcolatoreDistribuzioneBancoBlackjack _calcolatoreBanco = new();
        private readonly ControlloCalcoloProbabilitaBlackjack _controllo;

        public Contesto(
            RichiestaValoreAttesoSplitBlackjack richiesta,
            ControlloCalcoloProbabilitaBlackjack controllo)
        {
            _richiesta = richiesta;
            _controllo = controllo;
            _categoriaEsclusaComeHole = richiesta.CondizionamentoPeek == CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                ? richiesta.CartaScopertaBanco == CategoriaCartaBlackjack.Asso
                    ? CategoriaCartaBlackjack.Dieci
                    : CategoriaCartaBlackjack.Asso
                : null;
        }

        public int StatiMemorizzati => _cache.Count;
        public long CacheHit { get; private set; }
        public int DistribuzioniBancoCalcolate => _cacheBanco.Count;
        public long StatiBancoMemorizzatiTotali { get; private set; }
        public long CacheHitBancoTotali { get; private set; }

        public double Calcola()
        {
            _controllo.VerificaAnnullamento();
            ConteggiCategorieBlackjack conteggi = _richiesta.ComposizioneResidua.CreaConteggiInterni();
            VerificaPeek(conteggi);
            var mano = ManoSplit.Singola(_richiesta.CategoriaCoppia);
            ManoSplit[] pendenti = [mano, mano];
            return Valuta(conteggi, pendenti, [], 2);
        }

        private double Valuta(
            ConteggiCategorieBlackjack conteggi,
            IReadOnlyList<ManoSplit> pendenti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate)
        {
            _controllo.VerificaAnnullamento();

            if (pendenti.Count == 0)
            {
                return RegolaControBanco(conteggi, completate);
            }

            string chiave = CreaChiave(conteggi, pendenti, completate, maniCreate);
            if (_cache.TryGetValue(chiave, out double memorizzato))
            {
                CacheHit++;
                return memorizzato;
            }

            ManoSplit corrente = pendenti[0];
            ManoSplit[] restanti = pendenti.Skip(1).ToArray();
            double valore = corrente.NumeroCarte == 1
                ? PescaCartaIniziale(conteggi, corrente, restanti, completate, maniCreate)
                : ScegliAzioneOttimale(conteggi, corrente, restanti, completate, maniCreate);

            _controllo.RegistraNuovoStato();
            _cache.Add(chiave, valore);
            return valore;
        }

        private double PescaCartaIniziale(
            ConteggiCategorieBlackjack conteggi,
            ManoSplit corrente,
            IReadOnlyList<ManoSplit> restanti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate)
        {
            return MediaSuCartaVisibile(conteggi, carta =>
            {
                ManoSplit aggiornata = corrente.Aggiungi(carta);
                ConteggiCategorieBlackjack dopo = conteggi.Rimuovi(carta);

                bool coppiaNuova = carta == _richiesta.CategoriaCoppia;
                bool puoResplittare = coppiaNuova &&
                    maniCreate < _richiesta.MassimoMani &&
                    (_richiesta.CategoriaCoppia != CategoriaCartaBlackjack.Asso || _richiesta.ResplitAssiConsentito);

                if (_richiesta.CategoriaCoppia == CategoriaCartaBlackjack.Asso &&
                    _richiesta.UnaCartaDopoSplitAssi)
                {
                    double standForzato = CompletaMano(dopo, aggiornata, restanti, completate, maniCreate);
                    if (!puoResplittare)
                    {
                        return standForzato;
                    }

                    return Math.Max(
                        standForzato,
                        Resplit(dopo, restanti, completate, maniCreate));
                }

                double giocoNormale = Valuta(
                    dopo, [aggiornata, .. restanti], completate, maniCreate);
                return puoResplittare
                    ? Math.Max(giocoNormale, Resplit(dopo, restanti, completate, maniCreate))
                    : giocoNormale;
            });
        }

        private double Resplit(
            ConteggiCategorieBlackjack conteggi,
            IReadOnlyList<ManoSplit> restanti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate)
        {
            var nuova = ManoSplit.Singola(_richiesta.CategoriaCoppia);
            ManoSplit[] nuovePendenti = [nuova, nuova, .. restanti];
            return Valuta(conteggi, nuovePendenti, completate, maniCreate + 1);
        }

        private double ScegliAzioneOttimale(
            ConteggiCategorieBlackjack conteggi,
            ManoSplit corrente,
            IReadOnlyList<ManoSplit> restanti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate)
        {
            _controllo.VerificaAnnullamento();

            if (corrente.IsSballata)
            {
                return Valuta(conteggi, restanti,
                    [.. completate, new ManoCompletata(0, corrente.Puntata, true)], maniCreate);
            }

            double migliore = CompletaMano(conteggi, corrente, restanti, completate, maniCreate);
            if (corrente.TotaleMigliore < 21 && conteggi.Totale >= 2)
            {
                migliore = Math.Max(migliore,
                    MediaSuCartaVisibile(conteggi, carta =>
                    {
                        ManoSplit dopoCarta = corrente.Aggiungi(carta);
                        return Valuta(
                            conteggi.Rimuovi(carta),
                            [dopoCarta, .. restanti],
                            completate,
                            maniCreate);
                    }));

                if (_richiesta.DoubleAfterSplitConsentito && corrente.NumeroCarte == 2)
                {
                    migliore = Math.Max(migliore,
                        MediaSuCartaVisibile(conteggi, carta =>
                        {
                            ManoSplit dopoCarta = corrente.Aggiungi(carta) with { Puntata = 2.0 };
                            return CompletaMano(
                                conteggi.Rimuovi(carta), dopoCarta, restanti, completate, maniCreate);
                        }));
                }
            }

            return migliore;
        }

        private double CompletaMano(
            ConteggiCategorieBlackjack conteggi,
            ManoSplit mano,
            IReadOnlyList<ManoSplit> restanti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate) =>
            Valuta(conteggi, restanti,
                [.. completate, new ManoCompletata(mano.TotaleMigliore, mano.Puntata, mano.IsSballata)],
                maniCreate);

        private double RegolaControBanco(
            ConteggiCategorieBlackjack conteggi,
            IReadOnlyList<ManoCompletata> mani)
        {
            _controllo.VerificaAnnullamento();

            double totale = -mani
                .Where(mano => mano.Sballata)
                .Sum(mano => mano.Puntata);
            if (mani.All(mano => mano.Sballata))
            {
                return totale;
            }

            DistribuzioneEsitiBancoBlackjack distribuzione = DistribuzioneBanco(conteggi);
            if (distribuzione.SabotEsaurito > Tolleranza)
            {
                throw new InvalidOperationException(
                    "L'EV dello Split non e definito: il sabot puo esaurirsi prima dell'esito del banco.");
            }

            foreach (ManoCompletata mano in mani)
            {
                if (mano.Sballata)
                {
                    continue;
                }

                double evUnita = -distribuzione.BlackjackNaturale + distribuzione.Sballamento;
                evUnita += Confronta(mano.Totale, 17) * distribuzione.Diciassette;
                evUnita += Confronta(mano.Totale, 18) * distribuzione.Diciotto;
                evUnita += Confronta(mano.Totale, 19) * distribuzione.Diciannove;
                evUnita += Confronta(mano.Totale, 20) * distribuzione.Venti;
                evUnita += Confronta(mano.Totale, 21) * distribuzione.VentunoNonNaturale;
                totale += mano.Puntata * evUnita;
            }

            return totale;
        }

        private DistribuzioneEsitiBancoBlackjack DistribuzioneBanco(ConteggiCategorieBlackjack conteggi)
        {
            if (_cacheBanco.TryGetValue(conteggi, out DistribuzioneEsitiBancoBlackjack? valore))
            {
                return valore;
            }

            var composizione = new ComposizioneSabotBlackjack(
                conteggi.Assi, conteggi.Due, conteggi.Tre, conteggi.Quattro, conteggi.Cinque,
                conteggi.Sei, conteggi.Sette, conteggi.Otto, conteggi.Nove, conteggi.Dieci);
            var richiestaBanco = new RichiestaDistribuzioneBancoBlackjack(
                composizione, _richiesta.CartaScopertaBanco, _richiesta.RegoleBanco,
                _richiesta.CondizionamentoPeek);
            RisultatoCalcoloDistribuzioneBancoBlackjack risultato =
                _calcolatoreBanco.CalcolaInterno(richiestaBanco, _controllo);
            StatiBancoMemorizzatiTotali += risultato.StatiMemorizzati;
            CacheHitBancoTotali += risultato.CacheHit;
            _controllo.RegistraNuovoStato();
            _cacheBanco.Add(conteggi, risultato.Distribuzione);
            return risultato.Distribuzione;
        }

        private double MediaSuCartaVisibile(
            ConteggiCategorieBlackjack conteggi,
            Func<CategoriaCartaBlackjack, double> valuta)
        {
            double somma = 0;
            double probabilitaTotale = 0;
            foreach (CategoriaCartaBlackjack carta in Categorie)
            {
                _controllo.VerificaAnnullamento();
                double probabilita = ProbabilitaCartaVisibile(conteggi, carta);
                if (probabilita <= 0)
                {
                    continue;
                }

                probabilitaTotale += probabilita;
                somma += probabilita * valuta(carta);
            }

            if (Math.Abs(probabilitaTotale - 1.0) > Tolleranza)
            {
                throw new InvalidOperationException(
                    $"Probabilita visibili non normalizzate: {probabilitaTotale:R}.");
            }

            return somma;
        }

        private double ProbabilitaCartaVisibile(
            ConteggiCategorieBlackjack conteggi,
            CategoriaCartaBlackjack carta)
        {
            int copie = conteggi.Leggi(carta);
            int totale = conteggi.Totale;
            if (copie == 0 || totale < 2)
            {
                return 0;
            }

            if (!_categoriaEsclusaComeHole.HasValue)
            {
                return copie / (double)totale;
            }

            CategoriaCartaBlackjack esclusa = _categoriaEsclusaComeHole.Value;
            int holeAmmesse = totale - conteggi.Leggi(esclusa);
            if (holeAmmesse <= 0)
            {
                throw new InvalidOperationException("Il condizionamento del peek e diventato impossibile.");
            }

            return carta == esclusa
                ? copie / (double)(totale - 1)
                : copie * (holeAmmesse - 1.0) / (holeAmmesse * (totale - 1.0));
        }

        private void VerificaPeek(ConteggiCategorieBlackjack conteggi)
        {
            if (_categoriaEsclusaComeHole.HasValue &&
                conteggi.Totale - conteggi.Leggi(_categoriaEsclusaComeHole.Value) <= 0)
            {
                throw new InvalidOperationException(
                    "Il condizionamento del peek ha probabilita zero con la composizione fornita.");
            }
        }

        private static int Confronta(int giocatore, int banco) => giocatore.CompareTo(banco);

        private static string CreaChiave(
            ConteggiCategorieBlackjack c,
            IReadOnlyList<ManoSplit> pendenti,
            IReadOnlyList<ManoCompletata> completate,
            int maniCreate)
        {
            string p = string.Join(';', pendenti.Select(m => m.Chiave));
            string f = string.Join(';', completate.Select(m => m.Chiave).Order(StringComparer.Ordinal));
            return string.Create(CultureInfo.InvariantCulture,
                $"{c.Assi},{c.Due},{c.Tre},{c.Quattro},{c.Cinque},{c.Sei},{c.Sette},{c.Otto},{c.Nove},{c.Dieci}|{maniCreate}|{p}|{f}");
        }
    }

    private readonly record struct ManoSplit(
        int TotaleMinimo,
        bool ContieneAsso,
        int NumeroCarte,
        CategoriaCartaBlackjack PrimaCarta,
        CategoriaCartaBlackjack? SecondaCarta,
        double Puntata)
    {
        public static ManoSplit Singola(CategoriaCartaBlackjack carta) =>
            new((int)carta, carta == CategoriaCartaBlackjack.Asso, 1, carta, null, 1.0);

        public int TotaleMigliore => ManoProbabilitaBlackjack.CalcolaTotaleMigliore(TotaleMinimo, ContieneAsso);
        public bool IsSballata => TotaleMigliore > 21;
        public string Chiave => $"{TotaleMinimo},{ContieneAsso},{NumeroCarte},{(int)PrimaCarta},{(int?)SecondaCarta},{Puntata:R}";

        public ManoSplit Aggiungi(CategoriaCartaBlackjack carta) => new(
            checked(TotaleMinimo + (int)carta),
            ContieneAsso || carta == CategoriaCartaBlackjack.Asso,
            checked(NumeroCarte + 1),
            PrimaCarta,
            NumeroCarte == 1 ? carta : SecondaCarta,
            Puntata);
    }

    private readonly record struct ManoCompletata(int Totale, double Puntata, bool Sballata)
    {
        public string Chiave => $"{Totale},{Puntata:R},{Sballata}";
    }
}
