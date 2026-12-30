using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Strategies;

/// <summary>
/// Strategia base multi-deck (S17 o H17 secondo il tavolo) con un insieme didattico di deviazioni Hi-Lo.
/// Non include assicurazione, che verra modellata in una milestone successiva.
/// </summary>
public sealed class StrategiaConteggioHiLoBlackjack : IStrategiaGiocoBlackjack
{
    private readonly StrategiaBaseBlackjack _strategiaBase = new();

    public string Nome => "Hi-Lo con deviazioni principali";

    public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);

        AzioneGiocatoreBlackjack azioneBase = _strategiaBase.ScegliAzione(contesto);
        if (contesto.ConteggioHiLo is null ||
            azioneBase == AzioneGiocatoreBlackjack.Surrender ||
            contesto.IsSoft ||
            azioneBase == AzioneGiocatoreBlackjack.Split)
        {
            return azioneBase;
        }

        int tc = contesto.ConteggioHiLo.TrueCountIntero;
        int totale = contesto.Totale;
        int banco = ValoreBanco(contesto.CartaScopertaBanco);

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

        // Il troncamento accorpa a 0 tutti i true count tra -1 e +1: per l'indice zero
        // serve il valore reale, altrimenti si pescherebbe anche a conteggio positivo.
        if (totale == 12 && banco == 4 && contesto.ConteggioHiLo.TrueCount < 0d)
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

    private static int ValoreBanco(Carta carta) =>
        carta.Rango == Rango.Asso ? 11 : carta.Valore;

    private static AzioneGiocatoreBlackjack PrimaConsentita(
        ContestoDecisioneBlackjack contesto,
        AzioneGiocatoreBlackjack preferita,
        AzioneGiocatoreBlackjack fallback) =>
        contesto.AzioniConsentite.Contains(preferita) ? preferita : fallback;
}
