using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Strategies;

public static class EsecutoreStrategiaBlackjack
{
    public const int NumeroMassimoDecisioniPerRound = 100;

    public static void GiocaTurniGiocatore(
        RoundBlackjack round,
        IStrategiaGiocoBlackjack strategia,
        Func<StatoConteggioHiLo?>? fornitoreConteggio = null)
    {
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(strategia);

        int decisioni = 0;
        while (round.Stato == StatoRoundBlackjack.TurnoGiocatore)
        {
            if (decisioni >= NumeroMassimoDecisioniPerRound)
            {
                throw new InvalidOperationException(
                    "La strategia ha superato il limite di decisioni consentite per un round.");
            }

            StatoConteggioHiLo? statoConteggio = fornitoreConteggio?.Invoke();
            ContestoDecisioneBlackjack contesto = ContestoDecisioneBlackjack.DaRound(
                round,
                statoConteggio);
            AzioneGiocatoreBlackjack azione = strategia.ScegliAzione(contesto);
            if (!contesto.AzioniConsentite.Contains(azione))
            {
                throw new InvalidOperationException(
                    $"La strategia {strategia.Nome} ha scelto l'azione non consentita {azione}.");
            }

            round.Esegui(azione);
            decisioni++;
        }
    }
}
