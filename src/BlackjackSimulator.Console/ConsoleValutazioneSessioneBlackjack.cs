using System.Globalization;
using BlackjackSimulator.Training;

namespace BlackjackSimulator.ConsoleApp;

internal static class ConsoleValutazioneSessioneBlackjack
{
    public static void Mostra(ValutazioneSessioneBlackjack valutazione)
    {
        ArgumentNullException.ThrowIfNull(valutazione);

        Console.WriteLine();
        Console.WriteLine("VALUTAZIONE POST-SESSIONE M13.3");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"Decisioni corrette:       {valutazione.DecisioniCorrette}/{valutazione.DecisioniTotali} " +
                          $"({valutazione.AderenzaComplessivaPercentuale:0.0}%)");
        Console.WriteLine($"Aderenza strategia base:  {valutazione.AderenzaStrategiaBasePercentuale:0.0}%");
        Console.WriteLine($"Decisioni autonome:       {valutazione.DecisioniAutonome}");
        Console.WriteLine($"Decisioni assistite:      {valutazione.DecisioniAssistite} " +
                          $"({valutazione.PercentualeDecisioniAssistite:0.0}%)");
        Console.WriteLine($"Aderenza autonoma:        {FormattaPercentualeOpzionale(valutazione.AderenzaAutonomaPercentuale)}");
        Console.WriteLine($"Indice di autonomia:      {valutazione.IndiceAutonomia:0.0}/100 ({DescriviLivello(valutazione.Livello)})");
        Console.WriteLine($"Risultato economico:      {valutazione.VariazioneEconomica:+0.00;-0.00;0.00}");
        Console.WriteLine("Il saldo non influenza il voto: una sessione sfortunata puo essere giocata bene.");


        if (valutazione.ValoreAtteso is { } ev)
        {
            Console.WriteLine();
            Console.WriteLine("COSTO EV M13.3");
            Console.WriteLine($"  Decisioni valutate:     {ev.DecisioniValutate}/{valutazione.DecisioniTotali} " +
                              $"({ev.CoperturaPercentuale:0.0}% di copertura)");
            Console.WriteLine($"  Ottimali:               {ev.DecisioniOttimali}");
            Console.WriteLine($"  Quasi equivalenti:      {ev.DecisioniQuasiEquivalenti} " +
                              $"(tolleranza {ev.TolleranzaQuasiEquivalentePerUnita:0.0000} per unita)");
            Console.WriteLine($"  Errori EV rilevanti:    {ev.ErroriRilevanti}");
            Console.WriteLine($"  Perdita EV cumulativa:  {ev.PerditaEvCumulativa:0.0000} unita attese");
            Console.WriteLine($"  Perdita EV media:       {ev.PerditaEvMediaPerDecisioneValutata:0.0000} per decisione valutata");
            if (ev.DecisioniNonValutabili > 0)
            {
                Console.WriteLine($"  Non valutabili:         {ev.DecisioniNonValutabili} (nessuna penalizzazione numerica)");
            }
        }

        if (valutazione.PerCategoria.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("PER CATEGORIA");
            foreach (RiepilogoGruppoValutazioneBlackjack gruppo in valutazione.PerCategoria)
            {
                Console.WriteLine($"  {gruppo.Chiave,-20} {gruppo.Corrette,3}/{gruppo.Decisioni,-3} " +
                                  $"{gruppo.AderenzaPercentuale,6:0.0}%");
            }
        }

        if (valutazione.ErroriRicorrenti.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("PRIORITA DI RIPASSO");
            foreach (ErroreRicorrenteBlackjack errore in valutazione.ErroriRicorrenti.Take(5))
            {
                string costoEv = errore.DecisioniEvValutate > 0
                    ? $", costo EV cumulativo {errore.PerditaEvCumulativa:0.0000}"
                    : ", costo EV non disponibile";
                Console.WriteLine($"  - {errore.Situazione} ({errore.Occorrenze} errore/i{costoEv}): " +
                                  $"{errore.SceltaEffettuata} -> {errore.SceltaConsigliata}");
            }
        }
        else if (valutazione.DecisioniTotali > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Nessun errore rilevato nelle decisioni registrate.");
        }

        if (valutazione.Conteggio.DecisioniConConteggio > 0)
        {
            Console.WriteLine();
            Console.WriteLine("CONTEGGIO HI-LO");
            Console.WriteLine($"  Decisioni osservate:    {valutazione.Conteggio.DecisioniConConteggio}");
            Console.WriteLine($"  Deviazioni seguite:     {valutazione.Conteggio.DeviazioniHiLoSeguite}/" +
                              $"{valutazione.Conteggio.DeviazioniHiLoDisponibili}");
            Console.WriteLine($"  True count medio:       {valutazione.Conteggio.TrueCountMedio.GetValueOrDefault():0.00}");
        }

        Console.WriteLine();
        Console.WriteLine(valutazione.NotaValoreAtteso);
        if (valutazione.SituazioniAllenamento.Count > 0)
        {
            Console.WriteLine($"Esercizi mirati disponibili: {valutazione.SituazioniAllenamento.Count}. " +
                              "Usare --allenamento-errori per svolgerli subito.");
        }
    }

    private static string FormattaPercentualeOpzionale(double? valore) =>
        valore.HasValue
            ? valore.Value.ToString("0.0", CultureInfo.CurrentCulture) + "%"
            : "non disponibile (tutte le decisioni erano assistite)";

    private static string DescriviLivello(LivelloValutazioneBlackjack livello) => livello switch
    {
        LivelloValutazioneBlackjack.NessunaDecisione => "nessuna decisione valutabile",
        LivelloValutazioneBlackjack.DaRivedere => "da rivedere",
        LivelloValutazioneBlackjack.InCrescita => "in crescita",
        LivelloValutazioneBlackjack.Solida => "solida",
        LivelloValutazioneBlackjack.Eccellente => "eccellente",
        _ => throw new ArgumentOutOfRangeException(nameof(livello))
    };
}
