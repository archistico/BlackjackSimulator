using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Blackjack;

public sealed class RoundBlackjack
{
    private readonly ISorgenteCarte _sorgenteCarte;
    private readonly ContoGiocatoreBlackjack _contoGiocatore;
    private readonly RegoleRoundBlackjack _regole;
    private readonly BancoBlackjack _banco;
    private readonly IOsservatoreCarteBlackjack? _osservatoreCarte;
    private bool _cartaCopertaBancoNotificata;
    private readonly List<ManoGiocatoreBlackjack> _maniGiocatore = [];
    private readonly IReadOnlyList<ManoGiocatoreBlackjack> _maniSolaLettura;
    private readonly List<AzioneGiocatoreBlackjack> _azioniGiocatore = [];
    private readonly IReadOnlyList<AzioneGiocatoreBlackjack> _azioniSolaLettura;
    private readonly List<DecisioneGiocatoreBlackjack> _decisioniGiocatore = [];
    private readonly IReadOnlyList<DecisioneGiocatoreBlackjack> _decisioniSolaLettura;

    public RoundBlackjack(
        ISorgenteCarte sorgenteCarte,
        ContoGiocatoreBlackjack contoGiocatore,
        RegoleRoundBlackjack regole,
        IOsservatoreCarteBlackjack? osservatoreCarte = null)
    {
        ArgumentNullException.ThrowIfNull(sorgenteCarte);
        ArgumentNullException.ThrowIfNull(contoGiocatore);
        ArgumentNullException.ThrowIfNull(regole);

        _sorgenteCarte = sorgenteCarte;
        _contoGiocatore = contoGiocatore;
        _regole = regole;
        _osservatoreCarte = osservatoreCarte;
        _banco = new BancoBlackjack(regole.RegoleBanco);
        _maniSolaLettura = _maniGiocatore.AsReadOnly();
        _azioniSolaLettura = _azioniGiocatore.AsReadOnly();
        _decisioniSolaLettura = _decisioniGiocatore.AsReadOnly();
    }

    public bool BancoPescaSuSoft17 => _regole.RegoleBanco.PescaSuSoft17;

    public bool RaddoppioDopoSplitConsentito => _regole.RaddoppioDopoSplitConsentito;

    public StatoRoundBlackjack Stato { get; private set; } = StatoRoundBlackjack.NonAvviato;

    public int CarteRimanenti => _sorgenteCarte.CarteRimanenti;

    /// <summary>Puntata originaria del round, prima di split o raddoppi.</summary>
    public decimal Puntata { get; private set; }

    public decimal PuntataTotale => _maniGiocatore.Sum(mano => mano.Puntata);

    public IReadOnlyList<ManoGiocatoreBlackjack> ManiGiocatore => _maniSolaLettura;

    public int? IndiceManoAttiva { get; private set; }

    public ManoGiocatoreBlackjack? ManoAttiva =>
        IndiceManoAttiva is int indice ? _maniGiocatore[indice] : null;

    // Proprieta di compatibilita M3: rappresentano la prima mano.
    public IReadOnlyList<Carta> CarteGiocatore => PrimaMano.Carte;

    public int TotaleGiocatore => PrimaMano.TotaleMigliore;

    public bool ManoGiocatoreSoft => PrimaMano.IsSoft;

    public bool GiocatoreHaBlackjack => PrimaMano.IsBlackjackNaturale;

    public bool GiocatoreSballato => PrimaMano.IsSballata;

    public IReadOnlyList<Carta> CarteBanco => _banco.Carte;

    public IReadOnlyList<Carta> CarteBancoVisibili =>
        Stato == StatoRoundBlackjack.NonAvviato
            ? Array.Empty<Carta>()
            : _banco.CarteVisibili();

    public Carta? CartaScopertaBanco => _banco.CartaScoperta;

    public int TotaleBanco => _banco.TotaleMigliore;

    public bool BancoSoft => _banco.IsSoft;

    public bool BancoHaBlackjack => _banco.IsBlackjackNaturale;

    public bool BancoSballato => _banco.IsSballato;

    public bool CartaCopertaBancoRivelata => _banco.CartaCopertaRivelata;

    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniGiocatore => _azioniSolaLettura;

    public IReadOnlyList<DecisioneGiocatoreBlackjack> DecisioniGiocatore => _decisioniSolaLettura;

    public IReadOnlyCollection<AzioneGiocatoreBlackjack> AzioniConsentite =>
        CalcolaAzioniConsentite();

    public RisultatoRoundBlackjack? Risultato { get; private set; }

    public void Avvia(decimal puntata)
    {
        if (Stato != StatoRoundBlackjack.NonAvviato)
        {
            throw new InvalidOperationException("Il round e gia stato avviato.");
        }

        if (puntata <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(puntata),
                puntata,
                "La puntata deve essere positiva.");
        }

        if (!_contoGiocatore.PuoPuntare(puntata))
        {
            throw new InvalidOperationException("Il saldo del giocatore non e sufficiente per la puntata.");
        }

        if (_sorgenteCarte.CarteRimanenti < 4)
        {
            throw new InvalidOperationException("Servono almeno quattro carte per avviare un round.");
        }

        VerificaRegolazioneEconomicaIniziale(puntata);

        Carta primaGiocatore = PescaCartaBlackjack();
        Carta scopertaBanco = PescaCartaBlackjack();
        Carta secondaGiocatore = PescaCartaBlackjack();
        Carta copertaBanco = PescaCartaBlackjack();

        _contoGiocatore.ImpegnaPuntata(puntata);
        Puntata = puntata;

        var mano = new ManoGiocatoreBlackjack(
            puntata,
            idoneaAlBlackjackNaturale: true,
            derivataDaSplit: false,
            StatoManoGiocatoreBlackjack.TurnoGiocatore);
        mano.Aggiungi(primaGiocatore);
        mano.Aggiungi(secondaGiocatore);
        _maniGiocatore.Add(mano);
        IndiceManoAttiva = 0;

        _banco.DistribuisciCarteIniziali(scopertaBanco, copertaBanco);
        NotificaCartaVisibile(primaGiocatore);
        NotificaCartaVisibile(scopertaBanco);
        NotificaCartaVisibile(secondaGiocatore);
        Stato = StatoRoundBlackjack.TurnoGiocatore;

        if (mano.IsBlackjackNaturale || _banco.IsBlackjackNaturale)
        {
            mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            IndiceManoAttiva = null;
            RivelaCartaCopertaBancoENotifica();
            Finalizza();
        }
    }

    public Carta Hit()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Hit);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indice = IndiceManoAttiva!.Value;

        Carta carta = PescaCartaBlackjack();
        mano.Aggiungi(carta);
        NotificaCartaVisibile(carta);
        mano.RegistraDecisione();
        RegistraDecisione(indice, AzioneGiocatoreBlackjack.Hit);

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
        int indice = IndiceManoAttiva!.Value;

        mano.RegistraDecisione();
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        RegistraDecisione(indice, AzioneGiocatoreBlackjack.Stand);
        AvanzaOFinalizza();
    }

    public Carta DoubleDown()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.DoubleDown);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indice = IndiceManoAttiva!.Value;
        decimal puntataAggiuntiva = mano.Puntata;

        VerificaRegolazioneEconomicaDopoPuntataAggiuntiva(puntataAggiuntiva);
        Carta carta = PescaCartaBlackjack();

        _contoGiocatore.ImpegnaPuntata(puntataAggiuntiva);
        mano.RaddoppiaPuntata();
        mano.Aggiungi(carta);
        NotificaCartaVisibile(carta);
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        RegistraDecisione(indice, AzioneGiocatoreBlackjack.DoubleDown);
        AvanzaOFinalizza();
        return carta;
    }

    public void Split()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Split);
        ManoGiocatoreBlackjack manoOriginale = ManoAttiva!;
        int indice = IndiceManoAttiva!.Value;
        decimal puntataAggiuntiva = manoOriginale.Puntata;

        VerificaRegolazioneEconomicaDopoPuntataAggiuntiva(puntataAggiuntiva);
        Carta cartaAggiuntivaPrimaMano = PescaCartaBlackjack();
        Carta cartaAggiuntivaSecondaMano = PescaCartaBlackjack();

        _contoGiocatore.ImpegnaPuntata(puntataAggiuntiva);

        Carta primaCarta = manoOriginale.Carte[0];
        Carta secondaCarta = manoOriginale.Carte[1];
        bool assiDivisi = primaCarta.Rango == Rango.Asso;

        var primaMano = CreaManoDaSplit(
            manoOriginale.Puntata,
            primaCarta,
            cartaAggiuntivaPrimaMano,
            assiDivisi);
        var secondaMano = CreaManoDaSplit(
            manoOriginale.Puntata,
            secondaCarta,
            cartaAggiuntivaSecondaMano,
            assiDivisi);

        _maniGiocatore[indice] = primaMano;
        _maniGiocatore.Insert(indice + 1, secondaMano);
        NotificaCartaVisibile(cartaAggiuntivaPrimaMano);
        NotificaCartaVisibile(cartaAggiuntivaSecondaMano);
        RegistraDecisione(indice, AzioneGiocatoreBlackjack.Split);

        if (assiDivisi && _regole.UnaCartaSuAssiDivisi)
        {
            primaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            secondaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
            IndiceManoAttiva = indice;
            AvanzaOFinalizza();
            return;
        }

        primaMano.Stato = StatoManoGiocatoreBlackjack.TurnoGiocatore;
        secondaMano.Stato = StatoManoGiocatoreBlackjack.InAttesaTurno;
        IndiceManoAttiva = indice;
    }

    public void Surrender()
    {
        VerificaAzioneConsentita(AzioneGiocatoreBlackjack.Surrender);
        ManoGiocatoreBlackjack mano = ManoAttiva!;
        int indice = IndiceManoAttiva!.Value;

        mano.SegnaResa();
        mano.Stato = StatoManoGiocatoreBlackjack.InAttesaBanco;
        RegistraDecisione(indice, AzioneGiocatoreBlackjack.Surrender);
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

    private ManoGiocatoreBlackjack PrimaMano =>
        _maniGiocatore.Count > 0
            ? _maniGiocatore[0]
            : throw new InvalidOperationException("Il round non e ancora stato avviato.");

    private IReadOnlyCollection<AzioneGiocatoreBlackjack> CalcolaAzioniConsentite()
    {
        if (Stato != StatoRoundBlackjack.TurnoGiocatore || ManoAttiva is null)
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

        if (PuoRaddoppiare(mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.DoubleDown);
        }

        if (PuoDividere(mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.Split);
        }

        if (PuoArrendersi(mano))
        {
            azioni.Add(AzioneGiocatoreBlackjack.Surrender);
        }

        return azioni.AsReadOnly();
    }

    private bool PuoRaddoppiare(ManoGiocatoreBlackjack mano) =>
        _regole.RaddoppioConsentito &&
        mano.NumeroCarte == 2 &&
        mano.TotaleMigliore < 21 &&
        mano.NumeroDecisioni == 0 &&
        (!mano.DerivataDaSplit || _regole.RaddoppioDopoSplitConsentito) &&
        _contoGiocatore.PuoPuntare(mano.Puntata) &&
        _sorgenteCarte.CarteRimanenti >= 1;

    private bool PuoDividere(ManoGiocatoreBlackjack mano) =>
        _regole.SplitConsentito &&
        mano.NumeroCarte == 2 &&
        mano.NumeroDecisioni == 0 &&
        mano.Carte[0].Rango == mano.Carte[1].Rango &&
        _maniGiocatore.Count < _regole.NumeroMassimoManiDopoSplit &&
        _contoGiocatore.PuoPuntare(mano.Puntata) &&
        _sorgenteCarte.CarteRimanenti >= 2;

    private bool PuoArrendersi(ManoGiocatoreBlackjack mano) =>
        _regole.ResaTardivaConsentita &&
        !mano.DerivataDaSplit &&
        _maniGiocatore.Count == 1 &&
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
            assiDivisi && _regole.UnaCartaSuAssiDivisi
                ? StatoManoGiocatoreBlackjack.InAttesaBanco
                : StatoManoGiocatoreBlackjack.InAttesaTurno);
        mano.Aggiungi(cartaOriginale);
        mano.Aggiungi(cartaAggiuntiva);
        return mano;
    }

    private void AvanzaOFinalizza()
    {
        int prossimoIndice = _maniGiocatore.FindIndex(
            mano => mano.Stato == StatoManoGiocatoreBlackjack.InAttesaTurno);

        if (prossimoIndice >= 0)
        {
            _maniGiocatore[prossimoIndice].Stato = StatoManoGiocatoreBlackjack.TurnoGiocatore;
            IndiceManoAttiva = prossimoIndice;
            return;
        }

        IndiceManoAttiva = null;
        bool bancoDeveGiocare = _maniGiocatore.Any(
            mano => !mano.Resa && !mano.IsSballata);

        RivelaCartaCopertaBancoENotifica();
        if (bancoDeveGiocare)
        {
            IReadOnlyList<Carta> cartePescateBanco = _banco.Gioca(_sorgenteCarte);
            foreach (Carta carta in cartePescateBanco)
            {
                NotificaCartaVisibile(carta);
            }
        }

        Finalizza();
    }

    private void Finalizza()
    {
        if (Stato == StatoRoundBlackjack.Terminato)
        {
            throw new InvalidOperationException("Il round e gia terminato.");
        }

        if (!_banco.CartaCopertaRivelata)
        {
            RivelaCartaCopertaBancoENotifica();
        }

        var risultati = new List<RisultatoManoBlackjack>(_maniGiocatore.Count);
        foreach (ManoGiocatoreBlackjack mano in _maniGiocatore)
        {
            RisultatoManoBlackjack risultato = CalcolatoreEsitoBlackjack.Calcola(
                mano,
                _banco,
                _regole);
            mano.Risultato = risultato;
            mano.Stato = StatoManoGiocatoreBlackjack.Terminata;
            risultati.Add(risultato);
        }

        RisultatoRoundBlackjack risultatoRound = RisultatoRoundBlackjack.Crea(risultati);
        Risultato = risultatoRound;
        _contoGiocatore.Regola(risultatoRound);
        Stato = StatoRoundBlackjack.Terminato;
        IndiceManoAttiva = null;
    }

    private void RivelaCartaCopertaBancoENotifica()
    {
        _banco.RivelaCartaCoperta();
        if (_cartaCopertaBancoNotificata)
        {
            return;
        }

        Carta cartaCoperta = _banco.CartaCoperta
            ?? throw new InvalidOperationException("La carta coperta del banco non e disponibile.");
        NotificaCartaVisibile(cartaCoperta);
        _cartaCopertaBancoNotificata = true;
    }

    private void NotificaCartaVisibile(Carta carta) =>
        _osservatoreCarte?.CartaDiventataVisibile(carta);

    private void VerificaAzioneConsentita(AzioneGiocatoreBlackjack azione)
    {
        VerificaTurnoGiocatore();
        if (!AzioniConsentite.Contains(azione))
        {
            throw new InvalidOperationException($"L'azione {azione} non e consentita nella situazione corrente.");
        }
    }

    private void VerificaRegolazioneEconomicaIniziale(decimal puntata)
    {
        decimal moltiplicatoreRestituzioneMassima = Math.Max(
            2m,
            1m + _regole.MoltiplicatoreVincitaBlackjack);

        _ = checked(
            (_contoGiocatore.Saldo - puntata) +
            (puntata * moltiplicatoreRestituzioneMassima));
    }

    private void VerificaRegolazioneEconomicaDopoPuntataAggiuntiva(decimal puntataAggiuntiva)
    {
        decimal puntataTotaleDopo = checked(PuntataTotale + puntataAggiuntiva);
        _ = checked(
            (_contoGiocatore.Saldo - puntataAggiuntiva) +
            (puntataTotaleDopo * 2m));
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

    private void RegistraDecisione(int indiceMano, AzioneGiocatoreBlackjack azione)
    {
        _azioniGiocatore.Add(azione);
        _decisioniGiocatore.Add(new DecisioneGiocatoreBlackjack(indiceMano, azione));
    }

    private void VerificaTurnoGiocatore()
    {
        if (Stato != StatoRoundBlackjack.TurnoGiocatore || ManoAttiva is null)
        {
            throw new InvalidOperationException("L'azione e consentita soltanto durante il turno del giocatore.");
        }
    }
}
