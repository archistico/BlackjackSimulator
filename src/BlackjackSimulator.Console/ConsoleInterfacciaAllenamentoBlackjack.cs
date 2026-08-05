using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Training;

namespace BlackjackSimulator.ConsoleApp;

internal sealed class ConsoleInterfacciaAllenamentoBlackjack : IInterfacciaAllenamentoBlackjack
{
    public void MostraInizio(int numeroEsercizi)
    {
        Console.WriteLine();
        Console.WriteLine("ALLENAMENTO MIRATO SUGLI ERRORI");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"Esercizi: {numeroEsercizi}");
    }

    public AzioneGiocatoreBlackjack RichiediAzione(
        SituazioneAllenamentoBlackjack situazione,
        int indice,
        int totale)
    {
        ArgumentNullException.ThrowIfNull(situazione);
        MostraSituazione(situazione, indice, totale);
        Console.WriteLine("Azioni disponibili: " + string.Join(", ", situazione.AzioniConsentite.Select(DescriviAzione)));

        while (true)
        {
            Console.Write("Scelta: ");
            string? testo = Console.ReadLine();
            if (testo is null)
            {
                throw new InvalidOperationException("Input terminato durante l'allenamento.");
            }

            if (ProvaLeggereAzione(testo, out AzioneGiocatoreBlackjack azione) &&
                situazione.AzioniConsentite.Contains(azione))
            {
                return azione;
            }

            Console.WriteLine("Azione non valida per questo esercizio.");
        }
    }

    public bool RichiediAssicurazione(
        SituazioneAllenamentoBlackjack situazione,
        int indice,
        int totale)
    {
        ArgumentNullException.ThrowIfNull(situazione);
        MostraSituazione(situazione, indice, totale);
        while (true)
        {
            Console.Write("Prendere assicurazione? [s/N]: ");
            string? testo = Console.ReadLine();
            if (testo is null)
            {
                throw new InvalidOperationException("Input terminato durante l'allenamento.");
            }

            if (string.IsNullOrWhiteSpace(testo))
            {
                return false;
            }

            switch (testo.Trim().ToLowerInvariant())
            {
                case "s":
                case "si":
                case "sì":
                case "y":
                case "yes":
                    return true;
                case "n":
                case "no":
                    return false;
                default:
                    Console.WriteLine("Rispondere con S oppure N.");
                    break;
            }
        }
    }

    public void MostraCorrezione(EsitoEsercizioBlackjack esito)
    {
        ArgumentNullException.ThrowIfNull(esito);
        Console.WriteLine(esito.Corretto
            ? $"Corretto: {esito.RispostaCorretta}."
            : $"Da rivedere: hai scelto {esito.Risposta}; riferimento {esito.RispostaCorretta}.");
        Console.WriteLine(esito.Situazione.Motivazione);
        if (esito.Situazione.PerditaEvStimata.HasValue)
        {
            Console.WriteLine($"Costo EV della scelta originale: {esito.Situazione.PerditaEvStimata.Value:0.0000} unita attese " +
                              $"({esito.Situazione.ClassificazioneEv}).");
        }
        else
        {
            Console.WriteLine("Costo EV della scelta originale: non disponibile; nessuna penalizzazione numerica.");
        }
        Console.WriteLine();
    }

    public void MostraFine(RiepilogoAllenamentoBlackjack riepilogo)
    {
        ArgumentNullException.ThrowIfNull(riepilogo);
        Console.WriteLine("RIEPILOGO ALLENAMENTO");
        Console.WriteLine($"Corrette: {riepilogo.Corretti}/{riepilogo.Esercizi} ({riepilogo.PercentualeCorretta:0.0}%)");
    }

    private static void MostraSituazione(
        SituazioneAllenamentoBlackjack situazione,
        int indice,
        int totale)
    {
        Console.WriteLine();
        Console.WriteLine($"ESERCIZIO {indice}/{totale} - {situazione.Descrizione}");
        if (situazione.CarteGiocatore.Count > 0)
        {
            Console.Write("Giocatore: ");
            ScriviCarte(situazione.CarteGiocatore);
            Console.WriteLine();
        }

        Carta? cartaBanco = situazione.CartaScopertaBanco;
        if (cartaBanco is not null)
        {
            Console.Write("Banco:     ");
            ConsoleCartaWriter.Write(cartaBanco);
            Console.WriteLine();
        }

        if (situazione.TrueCountIntero.HasValue)
        {
            string etichetta = situazione.DeviazioneHiLoApplicata
                ? "Conteggio della deviazione"
                : "Conteggio osservato";
            Console.WriteLine(
                $"{etichetta}: RC {situazione.RunningCount.GetValueOrDefault():+0;-0;0}, " +
                $"TC {situazione.TrueCount.GetValueOrDefault():+0.00;-0.00;0.00} " +
                $"(indice {situazione.TrueCountIntero.GetValueOrDefault():+0;-0;0})");
        }

        if (situazione.Occorrenze > 1)
        {
            Console.WriteLine($"Questa situazione ha prodotto {situazione.Occorrenze} errori nella sessione.");
        }

        if (situazione.PerditaEvCumulativa > 0m)
        {
            Console.WriteLine($"Priorita EV cumulativa: {situazione.PerditaEvCumulativa:0.0000} unita attese.");
        }
    }

    private static void ScriviCarte(IEnumerable<Carta> carte)
    {
        bool prima = true;
        foreach (Carta carta in carte)
        {
            if (!prima)
            {
                Console.Write(" | ");
            }

            ConsoleCartaWriter.Write(carta);
            prima = false;
        }
    }

    private static bool ProvaLeggereAzione(string? testo, out AzioneGiocatoreBlackjack azione)
    {
        switch (testo?.Trim().ToLowerInvariant())
        {
            case "h":
            case "hit":
            case "carta":
                azione = AzioneGiocatoreBlackjack.Hit;
                return true;
            case "s":
            case "stand":
            case "stai":
                azione = AzioneGiocatoreBlackjack.Stand;
                return true;
            case "d":
            case "double":
            case "raddoppia":
                azione = AzioneGiocatoreBlackjack.DoubleDown;
                return true;
            case "p":
            case "split":
            case "dividi":
                azione = AzioneGiocatoreBlackjack.Split;
                return true;
            case "r":
            case "surrender":
            case "resa":
                azione = AzioneGiocatoreBlackjack.Surrender;
                return true;
            default:
                azione = default;
                return false;
        }
    }

    private static string DescriviAzione(AzioneGiocatoreBlackjack azione) => azione switch
    {
        AzioneGiocatoreBlackjack.Hit => "H/carta",
        AzioneGiocatoreBlackjack.Stand => "S/stai",
        AzioneGiocatoreBlackjack.DoubleDown => "D/raddoppia",
        AzioneGiocatoreBlackjack.Split => "P/dividi",
        AzioneGiocatoreBlackjack.Surrender => "R/resa",
        _ => throw new ArgumentOutOfRangeException(nameof(azione))
    };
}
