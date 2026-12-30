namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;

public sealed class CalcolatoreValoreAttesoGiocatoreBlackjack
{
    public const double TolleranzaConfronto = 1e-12;
    public const double FrazioneAssicurazioneStandard = 0.5;
    public const double MoltiplicatoreAssicurazioneStandard = 2.0;

    private static readonly CategoriaCartaBlackjack[] Categorie =
    [
        CategoriaCartaBlackjack.Asso,
        CategoriaCartaBlackjack.Due,
        CategoriaCartaBlackjack.Tre,
        CategoriaCartaBlackjack.Quattro,
        CategoriaCartaBlackjack.Cinque,
        CategoriaCartaBlackjack.Sei,
        CategoriaCartaBlackjack.Sette,
        CategoriaCartaBlackjack.Otto,
        CategoriaCartaBlackjack.Nove,
        CategoriaCartaBlackjack.Dieci
    ];

    private static readonly AzioneGiocatoreBlackjack[] PrioritaSpareggio =
    [
        AzioneGiocatoreBlackjack.Stand,
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.DoubleDown,
        AzioneGiocatoreBlackjack.Surrender
    ];

    public RisultatoCalcoloValoreAttesoBlackjack Calcola(
        RichiestaValoreAttesoGiocatoreBlackjack richiesta) =>
        Calcola(richiesta, VincoliCalcoloProbabilitaBlackjack.NessunLimite);

    public RisultatoCalcoloValoreAttesoBlackjack Calcola(
        RichiestaValoreAttesoGiocatoreBlackjack richiesta,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);

        var controllo = new ControlloCalcoloProbabilitaBlackjack(vincoli);
        controllo.VerificaAnnullamento();
        var contesto = new ContestoCalcolo(richiesta, controllo);
        StatoManoEvBlackjack statoIniziale = richiesta.ManoGiocatore.CreaStatoInterno(
            richiesta.ComposizioneResidua.CreaConteggiInterni());

        contesto.VerificaCondizionamentoPossibile(statoIniziale.ConteggiResidui);

        var valori = new Dictionary<AzioneGiocatoreBlackjack, double>
        {
            [AzioneGiocatoreBlackjack.Stand] = contesto.CalcolaStand(statoIniziale)
        };

        if (contesto.PuoPescare(statoIniziale))
        {
            valori[AzioneGiocatoreBlackjack.Hit] = contesto.CalcolaHit(statoIniziale);
        }

        if (richiesta.RaddoppioConsentito &&
            statoIniziale.NumeroCarte == 2 &&
            statoIniziale.TotaleMigliore < 21 &&
            !statoIniziale.IsBlackjackNaturale &&
            contesto.PuoPescare(statoIniziale))
        {
            valori[AzioneGiocatoreBlackjack.DoubleDown] = contesto.CalcolaDoubleDown(statoIniziale);
        }

        if (richiesta.ResaTardivaConsentita &&
            statoIniziale.NumeroCarte == 2 &&
            !statoIniziale.IsBlackjackNaturale)
        {
            valori[AzioneGiocatoreBlackjack.Surrender] = -0.5;
        }

        double massimo = valori.Values.Max();
        IReadOnlyList<AzioneGiocatoreBlackjack> ottimali = PrioritaSpareggio
            .Where(azione =>
                valori.TryGetValue(azione, out double valore) &&
                Math.Abs(valore - massimo) <= TolleranzaConfronto)
            .ToArray();

        return new RisultatoCalcoloValoreAttesoBlackjack(
            valori,
            ottimali,
            contesto.StatiContinuazioneMemorizzati,
            contesto.CacheHitContinuazione,
            contesto.DistribuzioniBancoCalcolate,
            contesto.StatiBancoMemorizzatiTotali,
            contesto.CacheHitBancoTotali);
    }

    public RisultatoValoreAttesoAssicurazioneBlackjack CalcolaAssicurazione(
        ComposizioneSabotBlackjack composizioneResidua,
        CategoriaCartaBlackjack cartaScopertaBanco,
        double frazionePuntataAssicurazione = FrazioneAssicurazioneStandard,
        double moltiplicatoreVincitaAssicurazione = MoltiplicatoreAssicurazioneStandard)
    {
        ArgumentNullException.ThrowIfNull(composizioneResidua);

        if (cartaScopertaBanco != CategoriaCartaBlackjack.Asso)
        {
            throw new ArgumentException(
                "L'assicurazione standard e disponibile soltanto contro un Asso scoperto.",
                nameof(cartaScopertaBanco));
        }

        if (composizioneResidua.TotaleCarte == 0)
        {
            throw new ArgumentException(
                "La composizione residua deve contenere la possibile carta coperta.",
                nameof(composizioneResidua));
        }

        if (!double.IsFinite(frazionePuntataAssicurazione) ||
            frazionePuntataAssicurazione <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frazionePuntataAssicurazione),
                frazionePuntataAssicurazione,
                "La frazione della puntata assicurativa deve essere positiva e finita.");
        }

        if (!double.IsFinite(moltiplicatoreVincitaAssicurazione) ||
            moltiplicatoreVincitaAssicurazione <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(moltiplicatoreVincitaAssicurazione),
                moltiplicatoreVincitaAssicurazione,
                "Il pagamento dell'assicurazione deve essere positivo e finito.");
        }

        double probabilitaBlackjackBanco =
            composizioneResidua.CarteValoreDieci / (double)composizioneResidua.TotaleCarte;
        double evPerUnitaAssicurazione =
            (probabilitaBlackjackBanco * moltiplicatoreVincitaAssicurazione) -
            (1.0 - probabilitaBlackjackBanco);
        double evPerUnitaPuntataPrincipale =
            frazionePuntataAssicurazione * evPerUnitaAssicurazione;

        return new RisultatoValoreAttesoAssicurazioneBlackjack(
            probabilitaBlackjackBanco,
            frazionePuntataAssicurazione,
            moltiplicatoreVincitaAssicurazione,
            evPerUnitaAssicurazione,
            evPerUnitaPuntataPrincipale);
    }

    internal sealed class ContestoCalcolo
    {
        private readonly RichiestaValoreAttesoGiocatoreBlackjack _richiesta;
        private readonly CategoriaCartaBlackjack? _categoriaEsclusaComeHole;
        private readonly Dictionary<StatoManoEvBlackjack, double> _cacheStand = [];
        private readonly Dictionary<StatoManoEvBlackjack, double> _cacheHit = [];
        private readonly Dictionary<StatoManoEvBlackjack, double> _cacheContinuazione = [];
        private readonly Dictionary<ConteggiCategorieBlackjack, DistribuzioneEsitiBancoBlackjack>
            _cacheDistribuzioniBanco = [];
        private readonly CalcolatoreDistribuzioneBancoBlackjack _calcolatoreBanco = new();
        private readonly ControlloCalcoloProbabilitaBlackjack _controllo;

        public ContestoCalcolo(
            RichiestaValoreAttesoGiocatoreBlackjack richiesta,
            ControlloCalcoloProbabilitaBlackjack controllo)
        {
            _richiesta = richiesta;
            _controllo = controllo;
            _categoriaEsclusaComeHole = DeterminaCategoriaEsclusa(richiesta);
        }

        public int StatiContinuazioneMemorizzati => _cacheContinuazione.Count;

        public long CacheHitContinuazione { get; private set; }

        public int DistribuzioniBancoCalcolate => _cacheDistribuzioniBanco.Count;

        public long StatiBancoMemorizzatiTotali { get; private set; }

        public long CacheHitBancoTotali { get; private set; }

        public bool PuoPescare(StatoManoEvBlackjack stato) =>
            stato.TotaleMigliore < 21 &&
            stato.ConteggiResidui.Totale >= 2;

        public void VerificaCondizionamentoPossibile(ConteggiCategorieBlackjack conteggi)
        {
            int carteAmmesseComeHole = conteggi.Totale -
                (_categoriaEsclusaComeHole.HasValue
                    ? conteggi.Leggi(_categoriaEsclusaComeHole.Value)
                    : 0);

            if (carteAmmesseComeHole <= 0)
            {
                throw new InvalidOperationException(
                    "Il condizionamento del peek ha probabilita zero con la composizione fornita.");
            }
        }

        public double CalcolaStand(StatoManoEvBlackjack stato)
        {
            _controllo.VerificaAnnullamento();

            if (_cacheStand.TryGetValue(stato, out double memorizzato))
            {
                return memorizzato;
            }

            DistribuzioneEsitiBancoBlackjack distribuzione = CalcolaDistribuzioneBanco(
                stato.ConteggiResidui);

            if (distribuzione.SabotEsaurito > TolleranzaConfronto)
            {
                throw new InvalidOperationException(
                    "L'EV non e definito: il sabot puo esaurirsi prima che il banco raggiunga un esito finale.");
            }

            double valore;
            if (stato.IsBlackjackNaturale)
            {
                valore =
                    (1.0 - distribuzione.BlackjackNaturale) *
                    (double)_richiesta.MoltiplicatoreVincitaBlackjack;
            }
            else
            {
                valore = -distribuzione.BlackjackNaturale + distribuzione.Sballamento;
                valore += Confronta(stato.TotaleMigliore, 17) * distribuzione.Diciassette;
                valore += Confronta(stato.TotaleMigliore, 18) * distribuzione.Diciotto;
                valore += Confronta(stato.TotaleMigliore, 19) * distribuzione.Diciannove;
                valore += Confronta(stato.TotaleMigliore, 20) * distribuzione.Venti;
                valore += Confronta(stato.TotaleMigliore, 21) * distribuzione.VentunoNonNaturale;
            }

            _controllo.RegistraNuovoStato();
            _cacheStand.Add(stato, valore);
            return valore;
        }

        public double CalcolaHit(StatoManoEvBlackjack stato)
        {
            _controllo.VerificaAnnullamento();

            if (_cacheHit.TryGetValue(stato, out double memorizzato))
            {
                return memorizzato;
            }

            if (!PuoPescare(stato))
            {
                throw new InvalidOperationException("Non e disponibile una carta da pescare dopo la carta coperta.");
            }

            double valore = 0;
            double sommaProbabilita = 0;

            foreach (CategoriaCartaBlackjack carta in Categorie)
            {
                double probabilita = CalcolaProbabilitaCartaVisibile(stato.ConteggiResidui, carta);
                if (probabilita <= 0)
                {
                    continue;
                }

                sommaProbabilita += probabilita;
                StatoManoEvBlackjack successivo = stato.Aggiungi(carta);
                double valoreRamo = successivo.IsSballata
                    ? -1.0
                    : CalcolaContinuazioneOttimale(successivo);
                valore += probabilita * valoreRamo;
            }

            VerificaSommaProbabilita(sommaProbabilita);
            _controllo.RegistraNuovoStato();
            _cacheHit.Add(stato, valore);
            return valore;
        }

        public double CalcolaDoubleDown(StatoManoEvBlackjack stato)
        {
            _controllo.VerificaAnnullamento();

            if (!PuoPescare(stato))
            {
                throw new InvalidOperationException("Non e disponibile una carta per il raddoppio.");
            }

            double valore = 0;
            double sommaProbabilita = 0;

            foreach (CategoriaCartaBlackjack carta in Categorie)
            {
                double probabilita = CalcolaProbabilitaCartaVisibile(stato.ConteggiResidui, carta);
                if (probabilita <= 0)
                {
                    continue;
                }

                sommaProbabilita += probabilita;
                StatoManoEvBlackjack successivo = stato.Aggiungi(carta);
                double valoreRamo = successivo.IsSballata
                    ? -2.0
                    : 2.0 * CalcolaStand(successivo);
                valore += probabilita * valoreRamo;
            }

            VerificaSommaProbabilita(sommaProbabilita);
            return valore;
        }

        internal double CalcolaContinuazioneOttimale(StatoManoEvBlackjack stato)
        {
            _controllo.VerificaAnnullamento();

            if (_cacheContinuazione.TryGetValue(stato, out double memorizzato))
            {
                CacheHitContinuazione++;
                return memorizzato;
            }

            double stand = CalcolaStand(stato);
            double migliore = PuoPescare(stato)
                ? Math.Max(stand, CalcolaHit(stato))
                : stand;

            _controllo.RegistraNuovoStato();
            _cacheContinuazione.Add(stato, migliore);
            return migliore;
        }

        private DistribuzioneEsitiBancoBlackjack CalcolaDistribuzioneBanco(
            ConteggiCategorieBlackjack conteggi)
        {
            if (_cacheDistribuzioniBanco.TryGetValue(
                conteggi,
                out DistribuzioneEsitiBancoBlackjack? memorizzata))
            {
                return memorizzata;
            }

            var composizione = new ComposizioneSabotBlackjack(
                conteggi.Assi,
                conteggi.Due,
                conteggi.Tre,
                conteggi.Quattro,
                conteggi.Cinque,
                conteggi.Sei,
                conteggi.Sette,
                conteggi.Otto,
                conteggi.Nove,
                conteggi.Dieci);
            var richiestaBanco = new RichiestaDistribuzioneBancoBlackjack(
                composizione,
                _richiesta.CartaScopertaBanco,
                _richiesta.RegoleBanco,
                _richiesta.CondizionamentoPeek);

            RisultatoCalcoloDistribuzioneBancoBlackjack risultato =
                _calcolatoreBanco.CalcolaInterno(richiestaBanco, _controllo);
            StatiBancoMemorizzatiTotali += risultato.StatiMemorizzati;
            CacheHitBancoTotali += risultato.CacheHit;
            _controllo.RegistraNuovoStato();
            _cacheDistribuzioniBanco.Add(conteggi, risultato.Distribuzione);
            return risultato.Distribuzione;
        }

        internal double CalcolaProbabilitaCartaVisibile(
            ConteggiCategorieBlackjack conteggi,
            CategoriaCartaBlackjack carta)
        {
            int copie = conteggi.Leggi(carta);
            if (copie == 0)
            {
                return 0;
            }

            int totale = conteggi.Totale;
            if (totale < 2)
            {
                return 0;
            }

            if (!_categoriaEsclusaComeHole.HasValue)
            {
                return copie / (double)totale;
            }

            CategoriaCartaBlackjack esclusa = _categoriaEsclusaComeHole.Value;
            int carteAmmesseComeHole = totale - conteggi.Leggi(esclusa);
            if (carteAmmesseComeHole <= 0)
            {
                throw new InvalidOperationException(
                    "Il condizionamento del peek e diventato impossibile.");
            }

            if (carta == esclusa)
            {
                return copie / (double)(totale - 1);
            }

            return copie * (carteAmmesseComeHole - 1.0) /
                (carteAmmesseComeHole * (totale - 1.0));
        }

        private static CategoriaCartaBlackjack? DeterminaCategoriaEsclusa(
            RichiestaValoreAttesoGiocatoreBlackjack richiesta) =>
            richiesta.CondizionamentoPeek switch
            {
                CondizionamentoPeekBancoBlackjack.Nessuno => null,
                CondizionamentoPeekBancoBlackjack.BlackjackEscluso =>
                    richiesta.CartaScopertaBanco == CategoriaCartaBlackjack.Asso
                        ? CategoriaCartaBlackjack.Dieci
                        : CategoriaCartaBlackjack.Asso,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(richiesta),
                    richiesta.CondizionamentoPeek,
                    "Condizionamento non riconosciuto.")
            };

        private static int Confronta(int totaleGiocatore, int totaleBanco) =>
            totaleGiocatore > totaleBanco
                ? 1
                : totaleGiocatore < totaleBanco
                    ? -1
                    : 0;

        private static void VerificaSommaProbabilita(double somma)
        {
            if (Math.Abs(somma - 1.0) > TolleranzaConfronto)
            {
                throw new InvalidOperationException(
                    $"Le probabilita delle carte visibili non sono normalizzate: totale={somma:R}.");
            }
        }
    }
}
