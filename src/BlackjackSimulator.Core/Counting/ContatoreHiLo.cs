using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Counting;

/// <summary>
/// Conteggio bilanciato Hi-Lo: 2-6 = +1, 7-9 = 0, 10-Assi = -1.
/// Conta esclusivamente le carte segnalate come visibili.
/// </summary>
public sealed class ContatoreHiLo : IOsservatoreCarteBlackjack
{
    private int _runningCountScarti;
    private int _carteScarti;

    public int RunningCount { get; private set; }

    public int CarteVisibiliConteggiate { get; private set; }

    public void CartaDiventataVisibile(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);
        if (carta.IsJolly)
        {
            throw new ArgumentException("Il sistema Hi-Lo non supporta i jolly.", nameof(carta));
        }

        RunningCount = checked(RunningCount + ValoreHiLo(carta.Rango));
        CarteVisibiliConteggiate = checked(CarteVisibiliConteggiate + 1);
    }

    public void Reset()
    {
        RunningCount = 0;
        CarteVisibiliConteggiate = 0;
        IniziaRound();
    }

    /// <summary>Segna le carte contate finora come scarti dei round precedenti.</summary>
    public void IniziaRound()
    {
        _runningCountScarti = RunningCount;
        _carteScarti = CarteVisibiliConteggiate;
    }

    /// <summary>Gli scarti sono tornati nel sabot: restano contate solo le carte del round in corso.</summary>
    public void DimenticaScarti()
    {
        RunningCount -= _runningCountScarti;
        CarteVisibiliConteggiate -= _carteScarti;
        _runningCountScarti = 0;
        _carteScarti = 0;
    }

    public StatoConteggioHiLo CreaStato(int carteRimanenti, int carteTotali)
    {
        if (carteTotali <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteTotali));
        }

        if (carteRimanenti is < 0 || carteRimanenti > carteTotali)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        double mazziResidui = carteRimanenti / 52d;
        double divisore = Math.Max(0.25d, mazziResidui);
        double trueCount = RunningCount / divisore;
        int trueCountIntero = checked((int)Math.Truncate(trueCount));
        double penetrazione = (carteTotali - carteRimanenti) / (double)carteTotali;

        return new StatoConteggioHiLo(
            RunningCount,
            trueCount,
            trueCountIntero,
            CarteVisibiliConteggiate,
            carteRimanenti,
            carteTotali,
            mazziResidui,
            penetrazione);
    }

    public static int ValoreHiLo(Rango rango) => rango switch
    {
        Rango.Due or Rango.Tre or Rango.Quattro or Rango.Cinque or Rango.Sei => 1,
        Rango.Sette or Rango.Otto or Rango.Nove => 0,
        Rango.Dieci or Rango.Fante or Rango.Donna or Rango.Re or Rango.Asso => -1,
        Rango.Jolly => throw new ArgumentOutOfRangeException(nameof(rango), "Il jolly non appartiene al Blackjack standard."),
        _ => throw new ArgumentOutOfRangeException(nameof(rango))
    };
}
