using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Play;

public enum ModalitaAssistenteBlackjack
{
    Disattivato,
    Suggerimento,
    Assistito,
    Esame
}

public enum ProfiloAssistenteBlackjack
{
    StrategiaBase,
    StrategiaBaseConDeviazioniHiLo,
    ValoreAttesoEsatto
}

public sealed record ConfigurazioneAssistenteBlackjack
{
    public ConfigurazioneAssistenteBlackjack(
        ModalitaAssistenteBlackjack modalita = ModalitaAssistenteBlackjack.Disattivato,
        ProfiloAssistenteBlackjack profilo = ProfiloAssistenteBlackjack.StrategiaBase)
    {
        if (!Enum.IsDefined(modalita))
        {
            throw new ArgumentOutOfRangeException(nameof(modalita));
        }

        if (!Enum.IsDefined(profilo))
        {
            throw new ArgumentOutOfRangeException(nameof(profilo));
        }

        Modalita = modalita;
        Profilo = profilo;
    }

    public ModalitaAssistenteBlackjack Modalita { get; }

    public ProfiloAssistenteBlackjack Profilo { get; }

    public static ConfigurazioneAssistenteBlackjack Disattivata { get; } = new();
}

public sealed record SuggerimentoDecisioneBlackjack(
    AzioneGiocatoreBlackjack AzioneStrategiaBase,
    AzioneGiocatoreBlackjack AzioneConsigliata,
    bool DeviazioneHiLoApplicata,
    string Motivazione,
    int? RunningCount,
    double? TrueCount,
    int? TrueCountIntero,
    SupportoEvDecisioneBlackjack? SupportoEv = null)
{
    public bool UsaConteggio => TrueCount.HasValue;
    public bool UsaValoreAtteso => SupportoEv is not null;
}

public sealed record SuggerimentoAssicurazioneBlackjack(
    bool AssicurazioneConsigliata,
    decimal ImportoConsigliato,
    string Motivazione,
    int? RunningCount,
    double? TrueCount,
    int? TrueCountIntero,
    SupportoEvAssicurazioneBlackjack? SupportoEv = null)
{
    public bool UsaConteggio => TrueCount.HasValue;
    public bool UsaValoreAtteso => SupportoEv is not null;
}

public readonly record struct SceltaAzioneInterattivaBlackjack(
    AzioneGiocatoreBlackjack Azione,
    bool SuggerimentoRichiesto);

public readonly record struct SceltaAssicurazioneInterattivaBlackjack(
    decimal Importo,
    bool SuggerimentoRichiesto);

public sealed record ContestoAssistenteDecisioneBlackjack(
    ModalitaAssistenteBlackjack Modalita,
    ProfiloAssistenteBlackjack Profilo,
    SuggerimentoDecisioneBlackjack? SuggerimentoDisponibile);

public sealed record ContestoAssistenteAssicurazioneBlackjack(
    ModalitaAssistenteBlackjack Modalita,
    ProfiloAssistenteBlackjack Profilo,
    SuggerimentoAssicurazioneBlackjack? SuggerimentoDisponibile);

public sealed record FeedbackDecisioneBlackjack(
    int NumeroDecisione,
    int IndiceMano,
    AzioneGiocatoreBlackjack AzioneScelta,
    SuggerimentoDecisioneBlackjack Suggerimento,
    bool SuggerimentoMostratoPrimaDellaScelta)
{
    public bool SceltaConforme => AzioneScelta == Suggerimento.AzioneConsigliata;
}

public sealed record FeedbackAssicurazioneBlackjack(
    decimal ImportoScelto,
    SuggerimentoAssicurazioneBlackjack Suggerimento,
    bool SuggerimentoMostratoPrimaDellaScelta)
{
    public bool SceltaConforme => (ImportoScelto > 0m) == Suggerimento.AssicurazioneConsigliata;
}

public sealed record RiepilogoCoachingRoundBlackjack(
    int NumeroRound,
    ModalitaAssistenteBlackjack Modalita,
    IReadOnlyList<FeedbackDecisioneBlackjack> Decisioni,
    FeedbackAssicurazioneBlackjack? Assicurazione)
{
    public int DecisioniCorrette => Decisioni.Count(decisione => decisione.SceltaConforme);

    public int DecisioniTotali => Decisioni.Count;
}

public sealed class MotoreAssistenteBlackjack
{
    private readonly StrategiaBaseBlackjack _strategiaBase = new();
    private readonly StrategiaConteggioHiLoBlackjack _strategiaHiLo = new();

    public SuggerimentoDecisioneBlackjack CreaSuggerimento(
        ContestoTurnoInterattivoBlackjack contesto,
        ProfiloAssistenteBlackjack profilo,
        StatoConteggioHiLo statoConteggio)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        ArgumentNullException.ThrowIfNull(statoConteggio);

        RiepilogoManoInCorsoBlackjack manoAttiva = contesto.Mani.Single(mano => mano.Attiva);
        var contestoStrategia = new ContestoDecisioneBlackjack(
            contesto.CarteGiocatore,
            contesto.CartaScopertaBanco,
            contesto.AzioniConsentite,
            manoAttiva.DerivataDaSplit,
            contesto.PuntataMano,
            contesto.IndiceMano,
            contesto.NumeroMani,
            statoConteggio);
        AzioneGiocatoreBlackjack azioneBase = contesto.BancoPescaSuSoft17
            ? ScegliAzioneBaseH17(contestoStrategia)
            : _strategiaBase.ScegliAzione(contestoStrategia);
        AzioneGiocatoreBlackjack azioneFinale = profilo == ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo
            ? contesto.BancoPescaSuSoft17
                ? ApplicaDeviazioniHiLo(contestoStrategia, azioneBase)
                : _strategiaHiLo.ScegliAzione(contestoStrategia)
            : azioneBase;
        bool deviazione = azioneFinale != azioneBase;
        bool mostraConteggio = profilo == ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo;

        return new SuggerimentoDecisioneBlackjack(
            azioneBase,
            azioneFinale,
            deviazione,
            CreaMotivazione(
                contestoStrategia,
                azioneBase,
                azioneFinale,
                deviazione,
                statoConteggio,
                contesto.BancoPescaSuSoft17),
            mostraConteggio ? statoConteggio.RunningCount : null,
            mostraConteggio ? statoConteggio.TrueCount : null,
            mostraConteggio ? statoConteggio.TrueCountIntero : null);
    }

    public SuggerimentoAssicurazioneBlackjack CreaSuggerimentoAssicurazione(
        ContestoAssicurazioneInterattivaBlackjack contesto,
        ProfiloAssistenteBlackjack profilo,
        StatoConteggioHiLo statoConteggio)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        ArgumentNullException.ThrowIfNull(statoConteggio);

        bool usaHiLo = profilo == ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo;
        bool consigliata = usaHiLo && statoConteggio.TrueCountIntero >= 3;
        string motivazione = consigliata
            ? $"La strategia Hi-Lo considera l'assicurazione soltanto da true count +3; il true count osservato e {statoConteggio.TrueCountIntero:+0;-0;0}."
            : usaHiLo
                ? $"Il true count osservato e {statoConteggio.TrueCountIntero:+0;-0;0}, inferiore alla soglia didattica +3: non assicurarsi."
                : "La strategia base non consiglia l'assicurazione: e una puntata separata con margine normalmente sfavorevole.";

        return new SuggerimentoAssicurazioneBlackjack(
            consigliata,
            consigliata ? contesto.PuntataMassima : 0m,
            motivazione,
            usaHiLo ? statoConteggio.RunningCount : null,
            usaHiLo ? statoConteggio.TrueCount : null,
            usaHiLo ? statoConteggio.TrueCountIntero : null);
    }

    private static string CreaMotivazione(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack azioneBase,
        AzioneGiocatoreBlackjack azioneFinale,
        bool deviazione,
        StatoConteggioHiLo conteggio,
        bool bancoPescaSuSoft17)
    {
        string tipoMano = contesto.IsCoppia
            ? $"coppia di {DescriviRango(contesto.CarteGiocatore[0].Rango)}"
            : contesto.IsSoft
                ? $"{contesto.Totale} soft"
                : $"{contesto.Totale} hard";
        string banco = DescriviCartaBanco(contesto.CartaScopertaBanco);
        string regolaBanco = bancoPescaSuSoft17 ? "H17" : "S17";

        if (deviazione)
        {
            return $"La strategia base {regolaBanco} indica {DescriviAzione(azioneBase)}, ma la deviazione Hi-Lo porta a {DescriviAzione(azioneFinale)} con true count {conteggio.TrueCountIntero:+0;-0;0}.";
        }

        return azioneFinale switch
        {
            AzioneGiocatoreBlackjack.Hit => $"Con {tipoMano} contro {banco} del banco, la tabella di strategia base {regolaBanco} indica di chiedere carta.",
            AzioneGiocatoreBlackjack.Stand => $"Con {tipoMano} contro {banco} del banco, la tabella di strategia base {regolaBanco} indica di stare.",
            AzioneGiocatoreBlackjack.DoubleDown => $"Con {tipoMano} contro {banco} del banco, la tabella di strategia base {regolaBanco} indica di raddoppiare quando disponibile.",
            AzioneGiocatoreBlackjack.Split => $"Con una {tipoMano} contro {banco} del banco, la tabella {regolaBanco} indica di dividere le carte.",
            AzioneGiocatoreBlackjack.Surrender => $"Con {tipoMano} contro {banco} del banco, la tabella di strategia base {regolaBanco} indica la resa tardiva quando disponibile.",
            _ => throw new ArgumentOutOfRangeException(nameof(azioneFinale))
        };
    }

    private AzioneGiocatoreBlackjack ScegliAzioneBaseH17(ContestoDecisioneBlackjack contesto)
    {
        int banco = ValoreStrategico(contesto.CartaScopertaBanco);

        if (contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Surrender) &&
            banco == 11 &&
            !contesto.IsSoft &&
            ((contesto.Totale == 17) ||
             (contesto.Totale == 15) ||
             (contesto.IsCoppia && contesto.CarteGiocatore[0].Rango == Rango.Otto)))
        {
            return AzioneGiocatoreBlackjack.Surrender;
        }

        if (!contesto.IsSoft && contesto.Totale == 11 && banco == 11)
        {
            return PrimaConsentita(
                contesto,
                AzioneGiocatoreBlackjack.DoubleDown,
                AzioneGiocatoreBlackjack.Hit);
        }

        if (contesto.IsSoft && contesto.Totale == 19 && banco == 6)
        {
            return PrimaConsentita(
                contesto,
                AzioneGiocatoreBlackjack.DoubleDown,
                AzioneGiocatoreBlackjack.Stand);
        }

        if (contesto.IsSoft && contesto.Totale == 18 && banco == 2)
        {
            return PrimaConsentita(
                contesto,
                AzioneGiocatoreBlackjack.DoubleDown,
                AzioneGiocatoreBlackjack.Stand);
        }

        return _strategiaBase.ScegliAzione(contesto);
    }

    private static AzioneGiocatoreBlackjack ApplicaDeviazioniHiLo(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack azioneBase)
    {
        if (contesto.ConteggioHiLo is null ||
            azioneBase == AzioneGiocatoreBlackjack.Surrender ||
            contesto.IsSoft ||
            azioneBase == AzioneGiocatoreBlackjack.Split)
        {
            return azioneBase;
        }

        int tc = contesto.ConteggioHiLo.TrueCountIntero;
        int totale = contesto.Totale;
        int banco = ValoreStrategico(contesto.CartaScopertaBanco);

        if (totale == 16 && banco == 10 && tc >= 0)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Stand, azioneBase);
        }

        if (totale == 15 && banco == 10 && tc >= 4)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Stand, azioneBase);
        }

        if (totale == 16 && banco == 9 && tc >= 5)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Stand, azioneBase);
        }

        if (totale == 12 && banco == 3 && tc >= 2)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Stand, azioneBase);
        }

        if (totale == 12 && banco == 2 && tc >= 3)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Stand, azioneBase);
        }

        if (totale == 13 && banco == 2 && tc <= -1)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Hit, azioneBase);
        }

        if (totale == 13 && banco == 3 && tc <= -2)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Hit, azioneBase);
        }

        if (totale == 12 && banco == 4 && tc <= 0)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Hit, azioneBase);
        }

        if (totale == 12 && banco == 5 && tc <= -2)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Hit, azioneBase);
        }

        if (totale == 12 && banco == 6 && tc <= -1)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.Hit, azioneBase);
        }

        if (totale == 11 && banco == 11 && tc >= 1)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.DoubleDown, azioneBase);
        }

        if (totale == 10 && banco == 10 && tc >= 4)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.DoubleDown, azioneBase);
        }

        if (totale == 10 && banco == 11 && tc >= 4)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.DoubleDown, azioneBase);
        }

        if (totale == 9 && banco == 2 && tc >= 1)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.DoubleDown, azioneBase);
        }

        if (totale == 9 && banco == 7 && tc >= 3)
        {
            return PrimaConsentita(contesto, AzioneGiocatoreBlackjack.DoubleDown, azioneBase);
        }

        return azioneBase;
    }

    private static AzioneGiocatoreBlackjack PrimaConsentita(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack preferita,
        AzioneGiocatoreBlackjack fallback) =>
        contesto.AzioniConsentite.Contains(preferita)
            ? preferita
            : contesto.AzioniConsentite.Contains(fallback)
                ? fallback
                : contesto.AzioniConsentite.First();

    private static int ValoreStrategico(Carta carta) =>
        carta.Rango == Rango.Asso ? 11 : carta.Valore;

    private static string DescriviAzione(AzioneGiocatoreBlackjack azione) => azione switch
    {
        AzioneGiocatoreBlackjack.Hit => "HIT",
        AzioneGiocatoreBlackjack.Stand => "STAND",
        AzioneGiocatoreBlackjack.DoubleDown => "DOUBLE DOWN",
        AzioneGiocatoreBlackjack.Split => "SPLIT",
        AzioneGiocatoreBlackjack.Surrender => "RESA",
        _ => azione.ToString().ToUpperInvariant()
    };

    private static string DescriviCartaBanco(Carta carta) => carta.Rango switch
    {
        Rango.Asso => "Asso",
        Rango.Fante or Rango.Donna or Rango.Re => "10",
        _ => carta.Valore.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };

    private static string DescriviRango(Rango rango) => rango switch
    {
        Rango.Asso => "Assi",
        Rango.Fante => "Fanti",
        Rango.Donna => "Donne",
        Rango.Re => "Re",
        _ => ((int)rango).ToString(System.Globalization.CultureInfo.InvariantCulture)
    };
}
