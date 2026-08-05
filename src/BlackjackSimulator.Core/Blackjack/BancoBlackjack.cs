using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Blackjack;

public sealed class BancoBlackjack
{
    private readonly ManoBlackjack _mano = new();

    public BancoBlackjack(RegoleBancoBlackjack regole)
    {
        ArgumentNullException.ThrowIfNull(regole);
        Regole = regole;
    }

    public RegoleBancoBlackjack Regole { get; }

    public Carta? CartaScoperta { get; private set; }

    public Carta? CartaCoperta { get; private set; }

    public bool CartaCopertaRivelata { get; private set; }

    public bool HaCarteIniziali => CartaScoperta is not null && CartaCoperta is not null;

    public IReadOnlyList<Carta> Carte => _mano.Carte;

    public int TotaleMigliore => _mano.TotaleMigliore;

    public bool IsSoft => _mano.IsSoft;

    public bool IsBlackjackNaturale => _mano.IsBlackjackNaturale;

    public bool IsSballato => _mano.IsSballata;

    public void DistribuisciCarteIniziali(Carta cartaScoperta, Carta cartaCoperta)
    {
        ArgumentNullException.ThrowIfNull(cartaScoperta);
        ArgumentNullException.ThrowIfNull(cartaCoperta);

        if (HaCarteIniziali)
        {
            throw new InvalidOperationException("Le carte iniziali del banco sono gia state distribuite.");
        }

        VerificaCartaBlackjack(cartaScoperta, nameof(cartaScoperta));
        VerificaCartaBlackjack(cartaCoperta, nameof(cartaCoperta));

        CartaScoperta = cartaScoperta;
        CartaCoperta = cartaCoperta;
        _mano.Aggiungi(cartaScoperta);
        _mano.Aggiungi(cartaCoperta);
    }

    public IReadOnlyList<Carta> CarteVisibili()
    {
        VerificaCarteInizialiDistribuite();

        if (!CartaCopertaRivelata)
        {
            return [CartaScoperta!];
        }

        return _mano.Carte;
    }

    public void RivelaCartaCoperta()
    {
        VerificaCarteInizialiDistribuite();
        CartaCopertaRivelata = true;
    }

    public bool DevePescare()
    {
        VerificaCarteInizialiDistribuite();

        if (_mano.IsSballata || _mano.IsBlackjackNaturale)
        {
            return false;
        }

        if (_mano.TotaleMigliore < 17)
        {
            return true;
        }

        return _mano.TotaleMigliore == 17 &&
               _mano.IsSoft &&
               Regole.PescaSuSoft17;
    }

    public IReadOnlyList<Carta> Gioca(ISorgenteCarte sorgenteCarte)
    {
        ArgumentNullException.ThrowIfNull(sorgenteCarte);
        VerificaCarteInizialiDistribuite();

        RivelaCartaCoperta();
        var cartePescate = new List<Carta>();

        while (DevePescare())
        {
            Carta carta = sorgenteCarte.Pesca();
            VerificaCartaBlackjack(carta, nameof(sorgenteCarte));
            _mano.Aggiungi(carta);
            cartePescate.Add(carta);
        }

        return cartePescate.AsReadOnly();
    }

    private static void VerificaCartaBlackjack(Carta carta, string nomeParametro)
    {
        if (carta.IsJolly)
        {
            throw new ArgumentException(
                "Il jolly non e ammesso nel Blackjack standard.",
                nomeParametro);
        }
    }

    private void VerificaCarteInizialiDistribuite()
    {
        if (!HaCarteIniziali)
        {
            throw new InvalidOperationException("Le carte iniziali del banco non sono ancora state distribuite.");
        }
    }
}
