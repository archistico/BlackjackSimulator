using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Strategies;

/// <summary>
/// Strategia base tabellare educativa per tavoli multi-deck, con o senza DAS.
/// La tabella di partenza e S17; con H17 si applicano le differenze di <see cref="ScegliDifferenzaH17"/>.
/// La strategia usa soltanto le azioni offerte dal motore e applica fallback
/// conservativi quando una regola del tavolo disabilita split, double o surrender.
/// </summary>
public sealed class StrategiaBaseBlackjack : IStrategiaGiocoBlackjack
{
    public string Nome => "Base tabellare multi-deck";

    public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);

        int valoreBanco = ValoreStrategico(contesto.CartaScopertaBanco);
        if (contesto.BancoPescaSuSoft17 &&
            ScegliDifferenzaH17(contesto, valoreBanco) is { } azioneH17)
        {
            return azioneH17;
        }

        bool splitDisponibile = Consente(contesto, AzioneGiocatoreBlackjack.Split);
        bool coppiaOtto = contesto.IsCoppia && contesto.CarteGiocatore[0].Rango == Rango.Otto;

        // Otto-Otto conserva la priorita dello split rispetto alla resa.
        if (coppiaOtto && splitDisponibile)
        {
            return AzioneGiocatoreBlackjack.Split;
        }

        if (Consente(contesto, AzioneGiocatoreBlackjack.Surrender) &&
            DeveArrendersi(contesto.Totale, contesto.IsSoft, valoreBanco))
        {
            return AzioneGiocatoreBlackjack.Surrender;
        }

        if (contesto.IsCoppia && splitDisponibile && DeveDividere(
                contesto.CarteGiocatore[0].Rango,
                valoreBanco,
                contesto.RaddoppioDopoSplitConsentito &&
                Consente(contesto, AzioneGiocatoreBlackjack.DoubleDown)))
        {
            return AzioneGiocatoreBlackjack.Split;
        }

        return contesto.IsSoft
            ? ScegliPerManoSoft(contesto, valoreBanco)
            : ScegliPerManoHard(contesto, valoreBanco);
    }

    private static AzioneGiocatoreBlackjack? ScegliDifferenzaH17(
        ContestoDecisioneBlackjack contesto,
        int banco)
    {
        if (!contesto.IsSoft && banco == 11)
        {
            bool coppiaOtto = contesto.IsCoppia && contesto.CarteGiocatore[0].Rango == Rango.Otto;
            if ((contesto.Totale is 15 or 17 || coppiaOtto) &&
                Consente(contesto, AzioneGiocatoreBlackjack.Surrender))
            {
                return AzioneGiocatoreBlackjack.Surrender;
            }

            return contesto.Totale == 11 ? DoubleOppureHit(contesto) : null;
        }

        bool raddoppioSoft = contesto.IsSoft &&
            ((contesto.Totale == 19 && banco == 6) ||
             (contesto.Totale == 18 && banco == 2));
        return raddoppioSoft ? DoubleOppureStand(contesto) : null;
    }

    private static AzioneGiocatoreBlackjack ScegliPerManoHard(
        ContestoDecisioneBlackjack contesto,
        int banco)
    {
        int totale = contesto.Totale;

        if (totale >= 17)
        {
            return PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand);
        }

        if (totale is >= 13 and <= 16)
        {
            return banco is >= 2 and <= 6
                ? PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand)
                : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);
        }

        if (totale == 12)
        {
            return banco is >= 4 and <= 6
                ? PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand)
                : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);
        }

        if (totale == 11 && banco <= 10)
        {
            return DoubleOppureHit(contesto);
        }

        if (totale == 10 && banco is >= 2 and <= 9)
        {
            return DoubleOppureHit(contesto);
        }

        if (totale == 9 && banco is >= 3 and <= 6)
        {
            return DoubleOppureHit(contesto);
        }

        return PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);
    }

    private static AzioneGiocatoreBlackjack ScegliPerManoSoft(
        ContestoDecisioneBlackjack contesto,
        int banco)
    {
        int totale = contesto.Totale;

        if (totale >= 19)
        {
            return PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand);
        }

        if (totale == 18)
        {
            if (banco is >= 3 and <= 6)
            {
                return DoubleOppureStand(contesto);
            }

            return banco is 2 or 7 or 8
                ? PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand)
                : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);
        }

        bool deveRaddoppiare = totale switch
        {
            17 => banco is >= 3 and <= 6,
            15 or 16 => banco is >= 4 and <= 6,
            13 or 14 => banco is 5 or 6,
            _ => false
        };

        return deveRaddoppiare
            ? DoubleOppureHit(contesto)
            : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);
    }

    private static bool DeveArrendersi(int totale, bool soft, int banco) =>
        !soft &&
        ((totale == 16 && banco is 9 or 10 or 11) ||
         (totale == 15 && banco == 10));

    private static bool DeveDividere(Rango rango, int banco, bool dasDisponibile) =>
        rango switch
        {
            Rango.Asso or Rango.Otto => true,
            Rango.Dieci or Rango.Fante or Rango.Donna or Rango.Re => false,
            Rango.Nove => (banco >= 2 && banco <= 6) || banco is 8 or 9,
            Rango.Sette => banco is >= 2 and <= 7,
            Rango.Sei => dasDisponibile
                ? banco is >= 2 and <= 6
                : banco is >= 3 and <= 6,
            Rango.Quattro => dasDisponibile && (banco is 5 or 6),
            Rango.Due or Rango.Tre => dasDisponibile
                ? banco is >= 2 and <= 7
                : banco is >= 4 and <= 7,
            _ => false
        };

    private static int ValoreStrategico(Carta carta) =>
        carta.Rango == Rango.Asso ? 11 : carta.Valore;

    private static AzioneGiocatoreBlackjack DoubleOppureHit(ContestoDecisioneBlackjack contesto) =>
        Consente(contesto, AzioneGiocatoreBlackjack.DoubleDown)
            ? AzioneGiocatoreBlackjack.DoubleDown
            : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Hit);

    private static AzioneGiocatoreBlackjack DoubleOppureStand(ContestoDecisioneBlackjack contesto) =>
        Consente(contesto, AzioneGiocatoreBlackjack.DoubleDown)
            ? AzioneGiocatoreBlackjack.DoubleDown
            : PrimaDisponibile(contesto, AzioneGiocatoreBlackjack.Stand);

    private static bool Consente(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack azione) =>
        contesto.AzioniConsentite.Contains(azione);

    private static AzioneGiocatoreBlackjack PrimaDisponibile(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack preferita)
    {
        if (Consente(contesto, preferita))
        {
            return preferita;
        }

        if (Consente(contesto, AzioneGiocatoreBlackjack.Stand))
        {
            return AzioneGiocatoreBlackjack.Stand;
        }

        return contesto.AzioniConsentite.First();
    }
}
