using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Probability.Counting;

public enum DirezioneIndiceHiLoBlackjack
{
    DeviazioneDaIndiceInSu = 0,
    DeviazioneDaIndiceInGiu = 1
}

public enum MetodoConversioneTrueCountBlackjack
{
    TroncamentoVersoZero = 0
}

public enum PreferenzaEvIndiceHiLoBlackjack
{
    AzioneBase = 0,
    Equivalenti = 1,
    AzioneDeviazione = 2
}

public enum StatoPuntoIndiceHiLoBlackjack
{
    Valutato = 0,
    Incompatibile = 1
}

public enum StatoGenerazioneIndiceHiLoBlackjack
{
    Generato = 0,
    NessunIncrocioNellIntervallo = 1,
    AndamentoNonMonotono = 2,
    DatiInsufficienti = 3
}

public enum AffidabilitaIndiceHiLoBlackjack
{
    Esatta = 0,
    ConfermataStatisticamente = 1,
    Incerta = 2,
    NonApplicabile = 3
}

public sealed class RichiestaGenerazioneIndiceHiLoBlackjack
{
    public RichiestaGenerazioneIndiceHiLoBlackjack(
        ComposizioneSabotBlackjack composizioneIniziale,
        ComposizioneSabotBlackjack carteVisibiliConosciute,
        int carteRimanenti,
        ManoProbabilitaBlackjack manoGiocatore,
        CategoriaCartaBlackjack cartaScopertaBanco,
        RegoleBancoBlackjack regoleBanco,
        AzioneGiocatoreBlackjack azioneBase,
        AzioneGiocatoreBlackjack azioneDeviazione,
        DirezioneIndiceHiLoBlackjack direzione,
        int trueCountMinimo,
        int trueCountMassimo,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno,
        decimal moltiplicatoreVincitaBlackjack = RegoleRoundBlackjack.MoltiplicatoreBlackjackStandard,
        bool doubleAfterSplitConsentito = true,
        int massimoManiSplit = 4,
        bool resplitAssiConsentito = false,
        bool unaCartaDopoSplitAssi = true,
        MetodoConversioneTrueCountBlackjack metodoConversione = MetodoConversioneTrueCountBlackjack.TroncamentoVersoZero,
        int? indiceRiferimento = null,
        string? etichettaRiferimento = null)
    {
        ArgumentNullException.ThrowIfNull(composizioneIniziale);
        ArgumentNullException.ThrowIfNull(carteVisibiliConosciute);
        ArgumentNullException.ThrowIfNull(manoGiocatore);
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (carteRimanenti is <= 0 || carteRimanenti > composizioneIniziale.TotaleCarte)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            if (carteVisibiliConosciute[categoria] > composizioneIniziale[categoria])
            {
                throw new ArgumentException(
                    $"Le carte visibili della categoria {categoria} superano la composizione iniziale.",
                    nameof(carteVisibiliConosciute));
            }
        }

        if (!Enum.IsDefined(cartaScopertaBanco))
        {
            throw new ArgumentOutOfRangeException(nameof(cartaScopertaBanco));
        }

        if (!Enum.IsDefined(azioneBase))
        {
            throw new ArgumentOutOfRangeException(nameof(azioneBase));
        }

        if (!Enum.IsDefined(azioneDeviazione))
        {
            throw new ArgumentOutOfRangeException(nameof(azioneDeviazione));
        }

        if (azioneBase == azioneDeviazione)
        {
            throw new ArgumentException("Le due azioni confrontate devono essere differenti.", nameof(azioneDeviazione));
        }

        if (!Enum.IsDefined(direzione))
        {
            throw new ArgumentOutOfRangeException(nameof(direzione));
        }

        if (!Enum.IsDefined(condizionamentoPeek))
        {
            throw new ArgumentOutOfRangeException(nameof(condizionamentoPeek));
        }

        if (!Enum.IsDefined(metodoConversione))
        {
            throw new ArgumentOutOfRangeException(nameof(metodoConversione));
        }

        if (trueCountMinimo < -20 || trueCountMassimo > 20 || trueCountMinimo >= trueCountMassimo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(trueCountMinimo),
                "L'intervallo deve contenere almeno due true count interi ed essere compreso tra -20 e +20.");
        }

        if (moltiplicatoreVincitaBlackjack <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatoreVincitaBlackjack));
        }

        if (massimoManiSplit is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoManiSplit));
        }

        bool richiedePeek = cartaScopertaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci;
        if (richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.BlackjackEscluso)
        {
            throw new ArgumentException(
                "Contro Asso o carta da dieci la decisione avviene dopo un peek negativo.",
                nameof(condizionamentoPeek));
        }

        if (!richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.Nessuno)
        {
            throw new ArgumentException(
                "Il condizionamento del peek e applicabile soltanto contro Asso o carta da dieci.",
                nameof(condizionamentoPeek));
        }

        int[] richiesteVisibili = new int[10];
        foreach (CategoriaCartaBlackjack carta in manoGiocatore.Carte)
        {
            richiesteVisibili[carta.Indice()]++;
        }

        richiesteVisibili[cartaScopertaBanco.Indice()]++;
        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            if (carteVisibiliConosciute[categoria] < richiesteVisibili[categoria.Indice()])
            {
                throw new ArgumentException(
                    "Le carte visibili note devono includere la mano e la carta scoperta del banco.",
                    nameof(carteVisibiliConosciute));
            }
        }

        bool richiedeSplit = azioneBase == AzioneGiocatoreBlackjack.Split ||
            azioneDeviazione == AzioneGiocatoreBlackjack.Split;
        bool coppia = manoGiocatore.NumeroCarte == 2 &&
            manoGiocatore.Carte[0] == manoGiocatore.Carte[1];
        if (richiedeSplit && !coppia)
        {
            throw new ArgumentException("Il confronto con Split richiede una coppia iniziale.", nameof(manoGiocatore));
        }

        if (richiedeSplit &&
            manoGiocatore.Carte[0] == CategoriaCartaBlackjack.Dieci &&
            massimoManiSplit > 2)
        {
            throw new ArgumentException(
                "Il resplit delle carte di valore dieci non e modellabile per rango.",
                nameof(massimoManiSplit));
        }

        ComposizioneIniziale = composizioneIniziale;
        CarteVisibiliConosciute = carteVisibiliConosciute;
        CarteRimanenti = carteRimanenti;
        ManoGiocatore = manoGiocatore;
        CartaScopertaBanco = cartaScopertaBanco;
        RegoleBanco = regoleBanco;
        AzioneBase = azioneBase;
        AzioneDeviazione = azioneDeviazione;
        Direzione = direzione;
        TrueCountMinimo = trueCountMinimo;
        TrueCountMassimo = trueCountMassimo;
        CondizionamentoPeek = condizionamentoPeek;
        MoltiplicatoreVincitaBlackjack = moltiplicatoreVincitaBlackjack;
        DoubleAfterSplitConsentito = doubleAfterSplitConsentito;
        MassimoManiSplit = massimoManiSplit;
        ResplitAssiConsentito = resplitAssiConsentito;
        UnaCartaDopoSplitAssi = unaCartaDopoSplitAssi;
        MetodoConversione = metodoConversione;
        IndiceRiferimento = indiceRiferimento;
        EtichettaRiferimento = string.IsNullOrWhiteSpace(etichettaRiferimento)
            ? null
            : etichettaRiferimento.Trim();
    }

    public ComposizioneSabotBlackjack ComposizioneIniziale { get; }

    public ComposizioneSabotBlackjack CarteVisibiliConosciute { get; }

    public int CarteRimanenti { get; }

    public ManoProbabilitaBlackjack ManoGiocatore { get; }

    public CategoriaCartaBlackjack CartaScopertaBanco { get; }

    public RegoleBancoBlackjack RegoleBanco { get; }

    public AzioneGiocatoreBlackjack AzioneBase { get; }

    public AzioneGiocatoreBlackjack AzioneDeviazione { get; }

    public DirezioneIndiceHiLoBlackjack Direzione { get; }

    public int TrueCountMinimo { get; }

    public int TrueCountMassimo { get; }

    public CondizionamentoPeekBancoBlackjack CondizionamentoPeek { get; }

    public decimal MoltiplicatoreVincitaBlackjack { get; }

    public bool DoubleAfterSplitConsentito { get; }

    public int MassimoManiSplit { get; }

    public bool ResplitAssiConsentito { get; }

    public bool UnaCartaDopoSplitAssi { get; }

    public MetodoConversioneTrueCountBlackjack MetodoConversione { get; }

    public int? IndiceRiferimento { get; }

    public string? EtichettaRiferimento { get; }
}

public sealed class VincoliGenerazioneIndiceHiLoBlackjack
{
    public VincoliGenerazioneIndiceHiLoBlackjack(
        VincoliValoreAttesoCondizionatoHiLoBlackjack vincoliEv,
        double tolleranzaParitaEv = 1e-6)
    {
        ArgumentNullException.ThrowIfNull(vincoliEv);
        if (!double.IsFinite(tolleranzaParitaEv) || tolleranzaParitaEv < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(tolleranzaParitaEv));
        }

        VincoliEv = vincoliEv;
        TolleranzaParitaEv = tolleranzaParitaEv;
    }

    public VincoliValoreAttesoCondizionatoHiLoBlackjack VincoliEv { get; }

    public double TolleranzaParitaEv { get; }
}

public sealed record ValutazionePuntoIndiceHiLoBlackjack(
    StatoPuntoIndiceHiLoBlackjack Stato,
    MetodoIntegrazioneEvCondizionatoHiLoBlackjack? Metodo,
    double? EvAzioneBase,
    double? EvAzioneDeviazione,
    double? ErroreStandardDifferenza,
    double? IntervalloConfidenza95DifferenzaInferiore,
    double? IntervalloConfidenza95DifferenzaSuperiore,
    string? MotivoIncompatibilita)
{
    public static ValutazionePuntoIndiceHiLoBlackjack Incompatibile(string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ArgumentException("Il motivo di incompatibilita e obbligatorio.", nameof(motivo));
        }

        return new ValutazionePuntoIndiceHiLoBlackjack(
            StatoPuntoIndiceHiLoBlackjack.Incompatibile,
            null,
            null,
            null,
            null,
            null,
            null,
            motivo.Trim());
    }
}

public interface IValutatorePuntoIndiceHiLoBlackjack
{
    ValutazionePuntoIndiceHiLoBlackjack Valuta(
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
        VincoliGenerazioneIndiceHiLoBlackjack vincoli,
        int trueCountIntero,
        int runningCountRappresentativo,
        int seedPunto);
}

public sealed record PuntoCurvaIndiceHiLoBlackjack(
    int TrueCountIntero,
    int RunningCountRappresentativo,
    double TrueCountEffettivo,
    StatoPuntoIndiceHiLoBlackjack Stato,
    MetodoIntegrazioneEvCondizionatoHiLoBlackjack? Metodo,
    double? EvAzioneBase,
    double? EvAzioneDeviazione,
    double? DifferenzaEvDeviazioneMenoBase,
    double? ErroreStandardDifferenza,
    double? IntervalloConfidenza95DifferenzaInferiore,
    double? IntervalloConfidenza95DifferenzaSuperiore,
    PreferenzaEvIndiceHiLoBlackjack? Preferenza,
    string? MotivoIncompatibilita);

public sealed record CostoArrotondamentoIndiceHiLoBlackjack(
    int PuntiValutati,
    double PerditaMediaUniformePerUnita,
    double PerditaMassimaPerUnita,
    double PerditaMassimaVicinoIndicePerUnita);

public sealed record ConfrontoIndiceRiferimentoHiLoBlackjack(
    int IndiceRiferimento,
    int IndiceGenerato,
    int ScartoIntero,
    string? Etichetta);

public sealed class RisultatoGenerazioneIndiceHiLoBlackjack
{
    internal RisultatoGenerazioneIndiceHiLoBlackjack(
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        StatoGenerazioneIndiceHiLoBlackjack stato,
        int? indiceGenerato,
        AffidabilitaIndiceHiLoBlackjack affidabilita,
        CostoArrotondamentoIndiceHiLoBlackjack? costoArrotondamento,
        ConfrontoIndiceRiferimentoHiLoBlackjack? confrontoRiferimento)
    {
        Richiesta = richiesta;
        Punti = new ReadOnlyCollection<PuntoCurvaIndiceHiLoBlackjack>(punti.ToArray());
        Stato = stato;
        IndiceGenerato = indiceGenerato;
        Affidabilita = affidabilita;
        CostoArrotondamento = costoArrotondamento;
        ConfrontoRiferimento = confrontoRiferimento;
    }

    public const string VersioneSchema = "blackjack-hilo-index-generation-v1";

    public RichiestaGenerazioneIndiceHiLoBlackjack Richiesta { get; }

    public IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> Punti { get; }

    public StatoGenerazioneIndiceHiLoBlackjack Stato { get; }

    public int? IndiceGenerato { get; }

    public AffidabilitaIndiceHiLoBlackjack Affidabilita { get; }

    public CostoArrotondamentoIndiceHiLoBlackjack? CostoArrotondamento { get; }

    public ConfrontoIndiceRiferimentoHiLoBlackjack? ConfrontoRiferimento { get; }
}

public sealed record RiferimentoIndiceHiLoM6Blackjack(
    string Id,
    int TotaleHardGiocatore,
    CategoriaCartaBlackjack CartaScopertaBanco,
    AzioneGiocatoreBlackjack AzioneBase,
    AzioneGiocatoreBlackjack AzioneDeviazione,
    DirezioneIndiceHiLoBlackjack Direzione,
    int IndiceTrueCount,
    string Nota);
