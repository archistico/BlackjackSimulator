using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Casino;

public sealed class RoundTavoloBlackjack
{
    public const int NumeroMassimoPostazioni = 7;

    private readonly ISorgenteCarte _sorgenteCarte;
    private readonly RegoleCasinoBlackjack _regole;
    private readonly BancoBlackjack _banco;
    private readonly IOsservatoreCarteBlackjack? _osservatoreCarte;
    private readonly List<PostazioneTavoloBlackjack> _postazioni;
    private readonly IReadOnlyList<PostazioneTavoloBlackjack> _postazioniSolaLettura;
    private bool _cartaCopertaBancoNotificata;
    private bool _assicurazioneChiusa;

    public RoundTavoloBlackjack(
        ISorgenteCarte sorgenteCarte,
        IEnumerable<PartecipanteTavoloBlackjack> partecipanti,
        RegoleCasinoBlackjack regole,
        IOsservatoreCarteBlackjack? osservatoreCarte = null)
    {
        ArgumentNullException.ThrowIfNull(sorgenteCarte);
        ArgumentNullException.ThrowIfNull(partecipanti);
        ArgumentNullException.ThrowIfNull(regole);

        PartecipanteTavoloBlackjack[] elenco = partecipanti.ToArray();
        if (elenco.Length is < 1 or > NumeroMassimoPostazioni)
        {
            throw new ArgumentOutOfRangeException(
                nameof(partecipanti),
                $"Il tavolo deve contenere da 1 a {NumeroMassimoPostazioni} postazioni.");
        }

        if (elenco.Select(partecipante => partecipante.Nome)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != elenco.Length)
        {
            throw new ArgumentException("I nomi delle postazioni devono essere univoci.", nameof(partecipanti));
        }

        foreach (PartecipanteTavoloBlackjack partecipante in elenco)
        {
            if (partecipante.PuntateAggiuntive.PerfectPairs > 0m && !regole.PerfectPairsConsentito)
            {
                throw new ArgumentException("E stata richiesta Perfect Pairs senza una paytable attiva.", nameof(partecipanti));
            }

            if (partecipante.PuntateAggiuntive.VentunoPiuTre > 0m && !regole.VentunoPiuTreConsentito)
            {
                throw new ArgumentException("E stata richiesta 21+3 senza una paytable attiva.", nameof(partecipanti));
            }
        }

        _sorgenteCarte = sorgenteCarte;
        _regole = regole;
        _banco = new BancoBlackjack(regole.RegoleRound.RegoleBanco);
        _osservatoreCarte = osservatoreCarte;
        _postazioni = elenco.Select(partecipante => new PostazioneTavoloBlackjack(partecipante)).ToList();
        _postazioniSolaLettura = _postazioni.AsReadOnly();
    }

    public StatoTavoloBlackjack Stato { get; private set; } = StatoTavoloBlackjack.NonAvviato;

    public IReadOnlyList<PostazioneTavoloBlackjack> Postazioni => _postazioniSolaLettura;

    public int? IndicePostazioneAttiva { get; private set; }

    public int? IndiceManoAttiva { get; private set; }

    public PostazioneTavoloBlackjack? PostazioneAttiva =>
        IndicePostazioneAttiva is int indice ? _postazioni[indice] : null;

    public ManoGiocatoreBlackjack? ManoAttiva =>
        PostazioneAttiva is not null && IndiceManoAttiva is int indice
            ? PostazioneAttiva.Mani[indice]
            : null;

    public Carta? CartaScopertaBanco => _banco.CartaScoperta;

    public IReadOnlyList<Carta> CarteBanco => _banco.Carte;

    public IReadOnlyList<Carta> CarteBancoVisibili =>
        Stato == StatoTavoloBlackjack.NonAvviato
            ? Array.Empty<Carta>()
            : _banco.CarteVisibili();

    public bool CartaCopertaBancoRivelata => _banco.CartaCopertaRivelata;

    public int TotaleBanco => _banco.TotaleMigliore;

    public bool BancoHaBlackjack => _banco.IsBlackjackNaturale;

    public bool BancoSballato => _banco.IsSballato;

    public bool AssicurazioneDisponibile => Stato == StatoTavoloBlackjack.OffertaAssicurazione;

    public IReadOnlyCollection<AzioneGiocatoreBlackjack> AzioniConsentite => CalcolaAzioniConsentite();

    public RisultatoTavoloBlackjack? Risultato { get; private set; }

    public void Avvia()
    {
        if (Stato != StatoTavoloBlackjack.NonAvviato)
        {
            throw new InvalidOperationException("Il round del tavolo e gia stato avviato.");
        }

        int carteInizialiRichieste = checked((_postazioni.Count * 2) + 2);
        if (_sorgenteCarte.CarteRimanenti < carteInizialiRichieste)
        {
            throw new InvalidOperationException(
                $"Servono almeno {carteInizialiRichieste} carte per avviare il tavolo.");
        }

        foreach (PostazioneTavoloBlackjack postazione in _postazioni)
        {
            decimal iniziale = checked(
                postazione.Partecipante.PuntataPrincipale +
                postazione.Partecipante.PuntateAggiuntive.Totale);
            if (!postazione.Partecipante.Conto.PuoPuntare(iniziale))
            {
                throw new InvalidOperationException(
                    $"Saldo insufficiente per la postazione {postazione.Nome}.");
            }
        }

        Carta[] primeCarte = new Carta[_postazioni.Count];
        Carta[] secondeCarte = new Carta[_postazioni.Count];
        for (int indice = 0; indice < _postazioni.Count; indice++)
        {
            primeCarte[indice] = PescaCartaBlackjack();
        }

        Carta scopertaBanco = PescaCartaBlackjack();
        for (int indice = 0; indice < _postazioni.Count; indice++)
        {
            secondeCarte[indice] = PescaCartaBlackjack();
        }

        Carta copertaBanco = PescaCartaBlackjack();

        for (int indice = 0; indice < _postazioni.Count; indice++)
        {
            PostazioneTavoloBlackjack postazione = _postazioni[indice];
            decimal iniziale = checked(
                postazione.Partecipante.PuntataPrincipale +
                postazione.Partecipante.PuntateAggiuntive.Totale);
            postazione.Partecipante.Conto.ImpegnaPuntata(iniziale);
            postazione.InizializzaMano(primeCarte[indice], secondeCarte[indice]);
        }

        _banco.DistribuisciCarteIniziali(scopertaBanco, copertaBanco);

        foreach (Carta carta in primeCarte)
        {
            NotificaCartaVisibile(carta);
        }

        NotificaCartaVisibile(scopertaBanco);
        foreach (Carta carta in secondeCarte)
        {
            NotificaCartaVisibile(carta);
        }

        ValutaPuntateAggiuntive(scopertaBanco);

        if (_regole.AssicurazioneConsentita && scopertaBanco.Rango == Rango.Asso)
        {
            Stato = StatoTavoloBlackjack.OffertaAssicurazione;
            return;
        }

        _assicurazioneChiusa = true;
        CompletaControlloBlackjackBanco();
    }

    public decimal PuntataMassimaAssicurazione(int indicePostazione)
    {
        VerificaIndicePostazione(indicePostazione);
        return checked(
            _postazioni[indicePostazione].Partecipante.PuntataPrincipale *
            _regole.FrazioneMassimaAssicurazione);
    }

    public void PuntaAssicurazione(int indicePostazione, decimal puntata)
    {
        if (Stato != StatoTavoloBlackjack.OffertaAssicurazione)
        {
            throw new InvalidOperationException("L'assicurazione non e attualmente disponibile.");
        }

        VerificaIndicePostazione(indicePostazione);
        PostazioneTavoloBlackjack postazione = _postazioni[indicePostazione];
        if (postazione.PuntataAssicurazione > 0m)
        {
            throw new InvalidOperationException("La postazione ha gia effettuato la puntata assicurativa.");
        }

        decimal massimo = PuntataMassimaAssicurazione(indicePostazione);
        if (puntata <= 0m || puntata > massimo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(puntata),
                puntata,
                $"La puntata assicurativa deve essere positiva e non superiore a {massimo}.");
        }

        if (!postazione.Partecipante.Conto.PuoPuntare(puntata))
        {
            throw new InvalidOperationException("Saldo insufficiente per l'assicurazione.");
        }

        postazione.Partecipante.Conto.ImpegnaPuntata(puntata);
        postazione.PuntataAssicurazione = puntata;
    }

    public void ChiudiOffertaAssicurazione()
    {
        if (Stato != StatoTavoloBlackjack.OffertaAssicurazione)
        {
            throw new InvalidOperationException("Non esiste un'offerta assicurativa da chiudere.");
        }

        _assicurazioneChiusa = true;
        CompletaControlloBlackjackBanco();
    }

    public ContestoDecisioneBlackjack CreaContestoDecisione(
        StatoConteggioHiLo? conteggioHiLo = null)
    {
        if (Stato != StatoTavoloBlackjack.TurniGiocatori ||
            PostazioneAttiva is null ||
            ManoAttiva is null ||
            IndiceManoAttiva is null)
        {
            throw new InvalidOperationException("Il tavolo non ha una mano attiva.");
        }

        Carta scoperta = _banco.CartaScoperta
            ?? throw new InvalidOperationException("La carta scoperta del banco non e disponibile.");
        return new ContestoDecisioneBlackjack(
            ManoAttiva.Carte,
            scoperta,
            AzioniConsentite,
            ManoAttiva.DerivataDaSplit,
            ManoAttiva.Puntata,
            IndiceManoAttiva.Value,
            PostazioneAttiva.Mani.Count,
            conteggioHiLo,
            _regole.RegoleRound.RegoleBanco.PescaSuSoft17,
            _regole.RegoleRound.RaddoppioDopoSplitConsentito);
    }

    public Carta Hit()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Hit);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indiceMano = IndiceManoAttiva!.Value;
        Carta carta = PescaCartaBlackjack();
        mano.Aggiungi(carta);
        mano.RegistraDecisione();
        PostazioneAttiva!.AggiungiDecisione(indiceMano, AzioneGiocatoreBlackjack.Hit);
        NotificaCartaVisibile(carta);

        if (mano.IsSballata)
        {
            mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            AvanzaOFinalizza();
        }

        return carta;
    }

    public void Stand()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Stand);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indiceMano = IndiceManoAttiva!.Value;
        mano.RegistraDecisione();
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        PostazioneAttiva!.AggiungiDecisione(indiceMano, AzioneGiocatoreBlackjack.Stand);
        AvanzaOFinalizza();
    }

    public Carta DoubleDown()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.DoubleDown);
        PostazioneTavoloBlackjack postazione = PostazioneAttiva!;
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indiceMano = IndiceManoAttiva!.Value;
        decimal aggiuntiva = mano.Puntata;
        Carta carta = PescaCartaBlackjack();

        postazione.Partecipante.Conto.ImpegnaPuntata(aggiuntiva);
        mano.RaddoppiaPuntata();
        mano.Aggiungi(carta);
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        postazione.AggiungiDecisione(indiceMano, AzioneGiocatoreBlackjack.DoubleDown);
        NotificaCartaVisibile(carta);
        AvanzaOFinalizza();
        return carta;
    }

    public void Split()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Split);
        PostazioneTavoloBlackjack postazione = PostazioneAttiva!;
        ManoGiocatoreBlackjack originale = ManoAttiva!;
        int indiceMano = IndiceManoAttiva!.Value;
        decimal aggiuntiva = originale.Puntata;
        Carta aggiuntivaPrima = PescaCartaBlackjack();
        Carta aggiuntivaSeconda = PescaCartaBlackjack();

        postazione.Partecipante.Conto.ImpegnaPuntata(aggiuntiva);
        Carta prima = originale.Carte[0];
        Carta seconda = originale.Carte[1];
        bool assi = prima.Rango == Rango.Asso;
        ManoGiocatoreBlackjack primaMano = CreaManoDaSplit(originale.Puntata, prima, aggiuntivaPrima, assi);
        ManoGiocatoreBlackjack secondaMano = CreaManoDaSplit(originale.Puntata, seconda, aggiuntivaSeconda, assi);

        postazione.ManiModificabili[indiceMano] = primaMano;
        postazione.ManiModificabili.Insert(indiceMano + 1, secondaMano);
        postazione.AggiungiDecisione(indiceMano, AzioneGiocatoreBlackjack.Split);
        NotificaCartaVisibile(aggiuntivaPrima);
        NotificaCartaVisibile(aggiuntivaSeconda);

        if (assi && _regole.RegoleRound.UnaCartaSuAssiDivisi)
        {
            primaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            secondaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            AvanzaOFinalizza();
            return;
        }

        primaMano.Stato = StatoManoGiocatoreBlackjack.TurnoGiocatore;
        secondaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaTurno;
    }

    public void Surrender()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Surrender);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indiceMano = IndiceManoAttiva!.Value;
        mano.SegnaResa();
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        PostazioneAttiva!.AggiungiDecisione(indiceMano, AzioneGiocatoreBlackjack.Surrender);
        AvanzaOFinalizza();
    }

    public void Esegui(AzioneGiocatoreBlackjack azione)
    {
        switch (azione)
        {
            case AzioneGiocatoreBlackjack.Hit:
                Hit();
                break;
            case AzioneGiocatoreBlackjack.Stand:
                Stand();
                break;
            case AzioneGiocatoreBlackjack.DoubleDown:
                DoubleDown();
                break;
            case AzioneGiocatoreBlackjack.Split:
                Split();
                break;
            case AzioneGiocatoreBlackjack.Surrender:
                Surrender();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(azione), azione, "Azione non riconosciuta.");
        }
    }

    private void CompletaControlloBlackjackBanco()
    {
        if (!_assicurazioneChiusa)
        {
            throw new InvalidOperationException("L'offerta assicurativa deve essere chiusa prima del controllo del banco.");
        }

        if (_banco.IsBlackjackNaturale)
        {
            RivelaCartaCopertaBancoENotifica();
            Finalizza();
            return;
        }

        foreach (PostazioneTavoloBlackjack postazione in _postazioni)
        {
            ManoGiocatoreBlackjack mano = postazione.ManiModificabili[0];
            mano.Stato = mano.IsBlackjackNaturale
                ? StatoManoGiocatoreBlackjack.InAttesaBanco
                : StatoManoGiocatoreBlackjack.InAttesaTurno;
        }

        Stato = StatoTavoloBlackjack.TurniGiocatori;
        if (!AttivaProssimaMano())
        {
            RivelaCartaCopertaBancoENotifica();
            Finalizza();
        }
    }

    private bool AttivaProssimaMano()
    {
        for (int indicePostazione = 0; indicePostazione < _postazioni.Count; indicePostazione++)
        {
            PostazioneTavoloBlackjack postazione = _postazioni[indicePostazione];
            for (int indiceMano = 0; indiceMano < postazione.Mani.Count; indiceMano++)
            {
                ManoGiocatoreBlackjack mano = postazione.Mani[indiceMano];
                if (mano.Stato != StatoManoGiocatoreBlackjack.InAttesaTurno)
                {
                    continue;
                }

                mano.Stato = StatoManoGiocatoreBlackjack.TurnoGiocatore;
                IndicePostazioneAttiva = indicePostazione;
                IndiceManoAttiva = indiceMano;
                return true;
            }
        }

        IndicePostazioneAttiva = null;
        IndiceManoAttiva = null;
        return false;
    }

    private void AvanzaOFinalizza()
    {
        IndicePostazioneAttiva = null;
        IndiceManoAttiva = null;
        if (AttivaProssimaMano())
        {
            return;
        }

        RivelaCartaCopertaBancoENotifica();
        bool bancoDeveGiocare = _postazioni
            .SelectMany(postazione => postazione.Mani)
            .Any(mano => !mano.Resa && !mano.IsSballata && !mano.IsBlackjackNaturale);
        if (bancoDeveGiocare)
        {
            IReadOnlyList<Carta> pescate = _banco.Gioca(_sorgenteCarte);
            foreach (Carta carta in pescate)
            {
                NotificaCartaVisibile(carta);
            }
        }

        Finalizza();
    }

    private IReadOnlyCollection<AzioneGiocatoreBlackjack> CalcolaAzioniConsentite()
    {
        if (Stato != StatoTavoloBlackjack.TurniGiocatori ||
            PostazioneAttiva is null ||
            ManoAttiva is null)
        {
            return Array.Empty<AzioneGiocatoreBlackjack>();
        }

        ManoGiocatoreBlackjack mano = ManoAttiva;
        var azioni = new List<AzioneGiocatoreBlackjack>(5);
        if (mano.TotaleMigliore < 21)
        {
            azioni.Add(AzioneGiocatoreBlackjack.Hit);
        }

        azioni.Add(AzioneGiocatoreBlackjack.Stand);
        if (PuoRaddoppiare(PostazioneAttiva, mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.DoubleDown);
        }

        if (PuoDividere(PostazioneAttiva, mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.Split);
        }

        if (PuoArrendersi(PostazioneAttiva, mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.Surrender);
        }

        return azioni.AsReadOnly();
    }

    private bool PuoRaddoppiare(PostazioneTavoloBlackjack postazione, ManoGiocatoreBlackjack mano) =>
        _regole.RegoleRound.RaddoppioConsentito &&
        mano.NumeroCarte == 2 &&
        mano.TotaleMigliore < 21 &&
        mano.NumeroDecisioni == 0 &&
        (!mano.DerivataDaSplit || _regole.RegoleRound.RaddoppioDopoSplitConsentito) &&
        postazione.Partecipante.Conto.PuoPuntare(mano.Puntata) &&
        _sorgenteCarte.CarteRimanenti >= 1;

    private bool PuoDividere(PostazioneTavoloBlackjack postazione, ManoGiocatoreBlackjack mano) =>
        _regole.RegoleRound.SplitConsentito &&
        mano.NumeroCarte == 2 &&
        mano.NumeroDecisioni == 0 &&
        mano.Carte[0].Rango == mano.Carte[1].Rango &&
        postazione.Mani.Count < _regole.RegoleRound.NumeroMassimoManiDopoSplit &&
        postazione.Partecipante.Conto.PuoPuntare(mano.Puntata) &&
        _sorgenteCarte.CarteRimanenti >= 2;

    private bool PuoArrendersi(PostazioneTavoloBlackjack postazione, ManoGiocatoreBlackjack mano) =>
        _regole.RegoleRound.ResaTardivaConsentita &&
        !mano.DerivataDaSplit &&
        postazione.Mani.Count == 1 &&
        mano.NumeroCarte == 2 &&
        mano.NumeroDecisioni == 0;

    private ManoGiocatoreBlackjack CreaManoDaSplit(
        decimal puntata,
        Carta cartaOriginale,
        Carta cartaAggiuntiva,
        bool assiDivisi)
    {
        var mano = new ManoGiocatoreBlackjack(
            puntata,
            idoneaAlBlackjackNaturale: false,
            derivataDaSplit: true,
            assiDivisi && _regole.RegoleRound.UnaCartaSuAssiDivisi
                ? StatoManoGiocatoreBlackjack.InAttesaBanco
                : StatoManoGiocatoreBlackjack.InAttesaTurno);
        mano.Aggiungi(cartaOriginale);
        mano.Aggiungi(cartaAggiuntiva);
        return mano;
    }

    private void ValutaPuntateAggiuntive(Carta scopertaBanco)
    {
        foreach (PostazioneTavoloBlackjack postazione in _postazioni)
        {
            Carta prima = postazione.Mani[0].Carte[0];
            Carta seconda = postazione.Mani[0].Carte[1];
            decimal puntataPerfectPairs = postazione.Partecipante.PuntateAggiuntive.PerfectPairs;
            RisultatoPuntataCasinoBlackjack perfectPairs = puntataPerfectPairs == 0m
                ? RisultatoPuntataCasinoBlackjack.NonPuntata(CategoriaPuntataCasinoBlackjack.PerfectPairs)
                : RisultatoPuntataCasinoBlackjack.RisolviPerfectPairs(
                    puntataPerfectPairs,
                    ValutatorePuntateAggiuntiveBlackjack.ValutaPerfectPairs(prima, seconda),
                    _regole.PaytablePerfectPairs!);
            postazione.AggiungiRisultatoAggiuntivo(perfectPairs);

            decimal puntataVentunoPiuTre = postazione.Partecipante.PuntateAggiuntive.VentunoPiuTre;
            RisultatoPuntataCasinoBlackjack ventunoPiuTre = puntataVentunoPiuTre == 0m
                ? RisultatoPuntataCasinoBlackjack.NonPuntata(CategoriaPuntataCasinoBlackjack.VentunoPiuTre)
                : RisultatoPuntataCasinoBlackjack.RisolviVentunoPiuTre(
                    puntataVentunoPiuTre,
                    ValutatorePuntateAggiuntiveBlackjack.ValutaVentunoPiuTre(prima, seconda, scopertaBanco),
                    _regole.PaytableVentunoPiuTre!);
            postazione.AggiungiRisultatoAggiuntivo(ventunoPiuTre);
        }
    }

    private void Finalizza()
    {
        if (Stato == StatoTavoloBlackjack.Terminato)
        {
            throw new InvalidOperationException("Il round del tavolo e gia terminato.");
        }

        RivelaCartaCopertaBancoENotifica();
        var risultatiPostazioni = new List<RisultatoPostazioneTavoloBlackjack>(_postazioni.Count);
        foreach (PostazioneTavoloBlackjack postazione in _postazioni)
        {
            var risultatiMani = new List<RisultatoManoBlackjack>(postazione.Mani.Count);
            foreach (ManoGiocatoreBlackjack mano in postazione.Mani)
            {
                RisultatoManoBlackjack risultatoMano = CalcolatoreEsitoBlackjack.Calcola(
                    mano,
                    _banco,
                    _regole.RegoleRound);
                mano.Risultato = risultatoMano;
                mano.Stato = StatoManoGiocatoreBlackjack.Terminata;
                risultatiMani.Add(risultatoMano);
            }

            RisultatoPuntataCasinoBlackjack assicurazione = postazione.PuntataAssicurazione == 0m
                ? RisultatoPuntataCasinoBlackjack.NonPuntata(CategoriaPuntataCasinoBlackjack.Assicurazione)
                : RisultatoPuntataCasinoBlackjack.RisolviAssicurazione(
                    postazione.PuntataAssicurazione,
                    _banco.IsBlackjackNaturale,
                    _regole.MoltiplicatoreProfittoAssicurazione);
            postazione.AggiungiRisultatoAggiuntivo(assicurazione);

            RisultatoRoundBlackjack principale = RisultatoRoundBlackjack.Crea(risultatiMani);
            var risultatoPostazione = new RisultatoPostazioneTavoloBlackjack(
                postazione.Nome,
                principale,
                postazione.RisultatiPuntateAggiuntive);
            postazione.Risultato = risultatoPostazione;
            postazione.Partecipante.Conto.Regola(risultatoPostazione.RestituzioneTotale);
            risultatiPostazioni.Add(risultatoPostazione);
        }

        Risultato = new RisultatoTavoloBlackjack(risultatiPostazioni);
        Stato = StatoTavoloBlackjack.Terminato;
        IndicePostazioneAttiva = null;
        IndiceManoAttiva = null;
    }

    private void RivelaCartaCopertaBancoENotifica()
    {
        _banco.RivelaCartaCoperta();
        if (_cartaCopertaBancoNotificata)
        {
            return;
        }

        Carta carta = _banco.CartaCoperta
            ?? throw new InvalidOperationException("La carta coperta del banco non e disponibile.");
        NotificaCartaVisibile(carta);
        _cartaCopertaBancoNotificata = true;
    }

    private void VerificaAzioneConsentita(AzioneGiocatoreBlackjack azione)
    {
        if (Stato != StatoTavoloBlackjack.TurniGiocatori || ManoAttiva is null)
        {
            throw new InvalidOperationException("Non esiste un turno giocatore attivo.");
        }

        if (!AzioniConsentite.Contains(azione))
        {
            throw new InvalidOperationException($"L'azione {azione} non e consentita nella situazione corrente.");
        }
    }

    private void VerificaIndicePostazione(int indicePostazione)
    {
        if (indicePostazione < 0 || indicePostazione >= _postazioni.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(indicePostazione));
        }
    }

    private Carta PescaCartaBlackjack()
    {
        Carta carta = _sorgenteCarte.Pesca();
        if (carta.IsJolly)
        {
            throw new InvalidOperationException("Il sabot del Blackjack standard non puo contenere jolly.");
        }

        return carta;
    }

    private void NotificaCartaVisibile(Carta carta) =>
        _osservatoreCarte?.CartaDiventataVisibile(carta);
}
