using System.Globalization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal sealed class ConsoleInterfacciaPartitaBlackjack : IInterfacciaPartitaBlackjack
{
    public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni)
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }

        Console.WriteLine("BLACKJACK - PARTITA INTERATTIVA ASSISTITA M13.2");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"Giocatore: {informazioni.NomeGiocatore} | Seed: {informazioni.Seed}");
        Console.WriteLine($"Sabot: {informazioni.NumeroMazzi} mazzi | Penetrazione: {informazioni.Penetrazione:P0}");
        Console.WriteLine($"Banco: {informazioni.RegolaSoft17} | Blackjack: {informazioni.MoltiplicatoreBlackjack}:1");
        Console.WriteLine($"Capitale: {informazioni.SaldoIniziale:0.00} | Puntata proposta: {informazioni.PuntataPredefinita:0.00}");
        Console.WriteLine($"Assistente: {DescriviModalita(informazioni.ModalitaAssistente)} | Riferimento: {DescriviProfilo(informazioni.ProfiloAssistente)}");
        Console.WriteLine("Comandi: H carta, S stai, D raddoppia, P dividi, R resa.");
        if (informazioni.ModalitaAssistente == ModalitaAssistenteBlackjack.Suggerimento)
        {
            Console.WriteLine("Durante una decisione usa ? per chiedere il suggerimento.");
        }
        else if (informazioni.ModalitaAssistente == ModalitaAssistenteBlackjack.Esame)
        {
            Console.WriteLine("Modalita esame: nessun aiuto prima della scelta; revisione al termine del round.");
        }

        Console.WriteLine("L'uscita e disponibile tra un round e il successivo, non durante una mano attiva.");
        Console.WriteLine();
    }

    public void MostraMescolamento(int numeroMescolamento, int carteTotali)
    {
        Console.WriteLine();
        Console.WriteLine($"--- SABOT MESCOLATO #{numeroMescolamento} ({carteTotali} carte) ---");
    }

    public void MostraRimescolamentoScarti(int carteRimanenti)
    {
        Console.WriteLine();
        Console.WriteLine($"--- SABOT FINITO: SCARTI RIMESCOLATI ({carteRimanenti} carte), il conteggio riparte dalle carte sul tavolo ---");
    }

    public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto)
    {
        Console.WriteLine();
        Console.WriteLine($"ROUND {contesto.NumeroRound} | Saldo {contesto.Saldo:0.00} | Carte nel sabot {contesto.CarteRimanenti}");
        while (true)
        {
            Console.Write($"Puntata [{contesto.PuntataPredefinita:0.00}] oppure Q per uscire: ");
            string? input = Console.ReadLine();
            if (input is null || input.Trim().Equals("q", StringComparison.OrdinalIgnoreCase) ||
                input.Trim().Equals("esci", StringComparison.OrdinalIgnoreCase))
            {
                return SceltaPuntataInterattivaBlackjack.Esci();
            }

            if (string.IsNullOrWhiteSpace(input))
            {
                return SceltaPuntataInterattivaBlackjack.Conferma(contesto.PuntataPredefinita);
            }

            if (ProvaLeggereImporto(input, out decimal puntata) && puntata > 0m && puntata <= contesto.Saldo)
            {
                return SceltaPuntataInterattivaBlackjack.Conferma(puntata);
            }

            Console.WriteLine($"Inserire un importo positivo non superiore a {contesto.Saldo:0.00}.");
        }
    }

    public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
        ContestoAssicurazioneInterattivaBlackjack contesto,
        ContestoAssistenteAssicurazioneBlackjack assistente)
    {
        Console.WriteLine();
        Console.WriteLine("Il banco mostra un Asso. Assicurazione disponibile.");
        ConsoleCartaWriter.WriteMano([contesto.CartaScopertaBanco], conCartaCoperta: true);
        Console.WriteLine("La tua mano:");
        ConsoleCartaWriter.WriteMano(contesto.CarteGiocatore);
        Console.WriteLine($"Massimo assicurabile: {contesto.PuntataMassima:0.00} | Saldo disponibile: {contesto.SaldoDisponibile:0.00}");

        bool suggerimentoRichiesto = false;
        if (assistente.Modalita == ModalitaAssistenteBlackjack.Assistito &&
            assistente.SuggerimentoDisponibile is not null)
        {
            StampaSuggerimentoAssicurazione(assistente.SuggerimentoDisponibile);
        }

        while (true)
        {
            string indicazioneAiuto = assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento ? " oppure ? per aiuto" : string.Empty;
            Console.Write($"Importo assicurazione [0 = no]{indicazioneAiuto}: ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return new SceltaAssicurazioneInterattivaBlackjack(0m, suggerimentoRichiesto);
            }

            string comando = input.Trim();
            if (comando is "?" or "help" or "aiuto")
            {
                if (assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                    assistente.SuggerimentoDisponibile is not null)
                {
                    StampaSuggerimentoAssicurazione(assistente.SuggerimentoDisponibile);
                    suggerimentoRichiesto = true;
                }
                else
                {
                    Console.WriteLine("Il suggerimento assicurativo non e disponibile in questa modalita.");
                }

                continue;
            }

            if (ProvaLeggereImporto(input, out decimal importo) &&
                importo >= 0m && importo <= contesto.PuntataMassima)
            {
                return new SceltaAssicurazioneInterattivaBlackjack(importo, suggerimentoRichiesto);
            }

            Console.WriteLine($"Inserire un importo tra 0 e {contesto.PuntataMassima:0.00}.");
        }
    }

    public SceltaAzioneInterattivaBlackjack RichiediAzione(
        ContestoTurnoInterattivoBlackjack contesto,
        ContestoAssistenteDecisioneBlackjack assistente)
    {
        bool suggerimentoRichiesto = false;
        bool statoStampato = false;
        while (true)
        {
            if (!statoStampato)
            {
                StampaStatoTurno(contesto);
                if (assistente.Modalita == ModalitaAssistenteBlackjack.Assistito &&
                    assistente.SuggerimentoDisponibile is not null)
                {
                    StampaSuggerimentoDecisione(assistente.SuggerimentoDisponibile);
                }

                statoStampato = true;
            }

            Console.Write("Azione: ");
            string? input = Console.ReadLine();
            if (input is null)
            {
                throw new EndOfStreamException("Input della console terminato durante una mano attiva.");
            }

            string comando = input.Trim().ToLowerInvariant();
            if (comando is "?" or "help" or "aiuto")
            {
                if (assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                    assistente.SuggerimentoDisponibile is not null)
                {
                    StampaSuggerimentoDecisione(assistente.SuggerimentoDisponibile);
                    suggerimentoRichiesto = true;
                }
                else if (assistente.Modalita == ModalitaAssistenteBlackjack.Assistito &&
                         assistente.SuggerimentoDisponibile is not null)
                {
                    StampaSuggerimentoDecisione(assistente.SuggerimentoDisponibile);
                }
                else
                {
                    StampaAiutoAzioni(contesto.AzioniConsentite);
                }

                continue;
            }

            if (comando is "q" or "esci")
            {
                Console.WriteLine("Per mantenere il round consistente, l'uscita e disponibile dopo la sua conclusione.");
                continue;
            }

            if (ProvaMappareAzione(comando, out AzioneGiocatoreBlackjack azione) &&
                contesto.AzioniConsentite.Contains(azione))
            {
                return new SceltaAzioneInterattivaBlackjack(azione, suggerimentoRichiesto);
            }

            Console.WriteLine("Comando non valido o azione non consentita nella situazione corrente.");
            StampaAiutoAzioni(contesto.AzioniConsentite);
        }
    }

    public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback)
    {
        if (feedback.SceltaConforme)
        {
            Console.WriteLine($"Valutazione: scelta coerente con il consiglio ({DescriviAzioneBreve(feedback.AzioneScelta)}).");
        }
        else
        {
            Console.WriteLine($"Valutazione: hai scelto {DescriviAzioneBreve(feedback.AzioneScelta)}; il riferimento indicava {DescriviAzioneBreve(feedback.Suggerimento.AzioneConsigliata)}.");
        }

        double? perditaEv = feedback.Suggerimento.SupportoEv?.PerditaEv(feedback.AzioneScelta);
        if (perditaEv.HasValue)
        {
            Console.WriteLine($"Perdita EV della scelta: {perditaEv.Value:0.000000} unita per puntata originaria.");
        }
    }

    public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo)
    {
        Console.WriteLine();
        Console.WriteLine(new string('-', 70));
        Console.WriteLine($"Banco -> {riepilogo.TotaleBanco}{(riepilogo.BancoSoft ? " soft" : string.Empty)}" +
                          $"{(riepilogo.BancoSballato ? " SBALLATO" : string.Empty)}");
        ConsoleCartaWriter.WriteMano(riepilogo.CarteBanco);

        foreach (RiepilogoManoTerminataBlackjack mano in riepilogo.Mani)
        {
            Console.WriteLine($"Mano {mano.IndiceMano + 1} -> {mano.Totale}{(mano.IsSoft ? " soft" : string.Empty)} | " +
                              $"{DescriviEsito(mano.Esito)} ({DescriviCausa(mano.Causa)}) | " +
                              $"{FormattaConSegno(mano.VariazioneNetta)}");
            ConsoleCartaWriter.WriteMano(mano.Carte);
        }

        if (riepilogo.PuntataAssicurazione > 0m)
        {
            Console.WriteLine($"Assicurazione: {FormattaConSegno(riepilogo.VariazioneAssicurazione)}");
        }

        Console.WriteLine($"Round {riepilogo.NumeroRound}: puntato {riepilogo.TotalePuntato:0.00}, " +
                          $"risultato {FormattaConSegno(riepilogo.VariazioneNetta)}");
        Console.WriteLine($"Saldo: {riepilogo.SaldoFinale:0.00}");
    }

    public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo)
    {
        Console.WriteLine();
        Console.WriteLine("REVISIONE MODALITA ESAME");
        Console.WriteLine(new string('-', 70));
        if (riepilogo.Assicurazione is not null)
        {
            Console.WriteLine(riepilogo.Assicurazione.SceltaConforme
                ? "Assicurazione: scelta corretta."
                : $"Assicurazione: scelta da correggere. {riepilogo.Assicurazione.Suggerimento.Motivazione}");
        }

        foreach (FeedbackDecisioneBlackjack decisione in riepilogo.Decisioni)
        {
            Console.Write($"Decisione {decisione.NumeroDecisione}, mano {decisione.IndiceMano + 1}: ");
            if (decisione.SceltaConforme)
            {
                Console.WriteLine($"corretta ({DescriviAzioneBreve(decisione.AzioneScelta)}).");
            }
            else
            {
                Console.WriteLine($"scelto {DescriviAzioneBreve(decisione.AzioneScelta)}, consigliato {DescriviAzioneBreve(decisione.Suggerimento.AzioneConsigliata)}.");
                Console.WriteLine($"  {decisione.Suggerimento.Motivazione}");
            }

            double? perditaEv = decisione.Suggerimento.SupportoEv?.PerditaEv(decisione.AzioneScelta);
            if (perditaEv.HasValue)
            {
                Console.WriteLine($"  Perdita EV: {perditaEv.Value:0.000000} unita.");
            }
        }

        Console.WriteLine($"Decisioni corrette: {riepilogo.DecisioniCorrette}/{riepilogo.DecisioniTotali}");
    }

    public bool RichiediNuovoRound(int prossimoRound, decimal saldo)
    {
        while (true)
        {
            Console.Write($"Giocare il round {prossimoRound}? Saldo {saldo:0.00} [S/n]: ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return true;
            }

            switch (input.Trim().ToLowerInvariant())
            {
                case "s":
                case "si":
                case "sì":
                case "y":
                case "yes":
                    return true;
                case "n":
                case "no":
                case "q":
                case "esci":
                    return false;
                default:
                    Console.WriteLine("Rispondere con S oppure N.");
                    break;
            }
        }
    }

    public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo)
    {
        Console.WriteLine();
        Console.WriteLine("FINE SESSIONE");
        Console.WriteLine(new string('=', 70));
        Console.WriteLine($"Round giocati: {riepilogo.RoundGiocati}");
        Console.WriteLine($"Mescolamenti: {riepilogo.Mescolamenti}");
        Console.WriteLine($"Saldo iniziale/finale: {riepilogo.SaldoIniziale:0.00} / {riepilogo.SaldoFinale:0.00}");
        Console.WriteLine($"Variazione netta: {FormattaConSegno(riepilogo.VariazioneNetta)}");
        if (riepilogo.SaldoEsaurito)
        {
            Console.WriteLine("La sessione termina per saldo esaurito.");
        }
        else if (riepilogo.LimiteRoundRaggiunto)
        {
            Console.WriteLine("La sessione termina per raggiungimento del limite di round.");
        }
        else if (riepilogo.UscitaRichiesta)
        {
            Console.WriteLine("Sessione terminata su richiesta del giocatore.");
        }
    }

    private static void StampaSuggerimentoDecisione(SuggerimentoDecisioneBlackjack suggerimento)
    {
        Console.WriteLine();
        Console.WriteLine($"CONSIGLIO: {DescriviAzioneBreve(suggerimento.AzioneConsigliata)}");
        if (suggerimento.DeviazioneHiLoApplicata)
        {
            Console.WriteLine($"Strategia base: {DescriviAzioneBreve(suggerimento.AzioneStrategiaBase)} | Deviazione Hi-Lo applicata.");
        }

        if (suggerimento.UsaConteggio)
        {
            Console.WriteLine($"Conteggio osservabile: RC {suggerimento.RunningCount:+0;-0;0} | TC {suggerimento.TrueCount:0.00} (intero {suggerimento.TrueCountIntero:+0;-0;0})");
        }

        Console.WriteLine($"Motivo: {suggerimento.Motivazione}");
        if (suggerimento.SupportoEv is null)
        {
            Console.WriteLine("Nota: riferimento tabellare M10, senza differenze EV numeriche.");
        }
        else if (suggerimento.SupportoEv.EvDisponibile)
        {
            Console.WriteLine("EV netti per unita di puntata originaria:");
            foreach (KeyValuePair<AzioneGiocatoreBlackjack, double> voce in suggerimento.SupportoEv.ValoriAttesi.OrderBy(voce => voce.Key))
            {
                Console.WriteLine($"  {DescriviAzioneBreve(voce.Key),-12} {voce.Value,9:+0.000000;-0.000000;0.000000}{(suggerimento.SupportoEv.EvApprossimato(voce.Key) ? "  (approssimato)" : string.Empty)}");
            }

            Console.WriteLine("Nota: l'EV e un profitto medio atteso, non la probabilita di vincere la singola mano.");
        }
        else
        {
            Console.WriteLine($"Fallback EV: {suggerimento.SupportoEv.MotivoFallback}.");
            if (suggerimento.SupportoEv.HaEvParziali)
            {
                Console.WriteLine("EV netti disponibili (elenco incompleto):");
                foreach (KeyValuePair<AzioneGiocatoreBlackjack, double> voce in suggerimento.SupportoEv.ValoriAttesi.OrderBy(voce => voce.Key))
                {
                    Console.WriteLine($"  {DescriviAzioneBreve(voce.Key),-12} {voce.Value,9:+0.000000;-0.000000;0.000000}");
                }
            }
        }
    }

    private static void StampaSuggerimentoAssicurazione(SuggerimentoAssicurazioneBlackjack suggerimento)
    {
        Console.WriteLine();
        Console.WriteLine(suggerimento.AssicurazioneConsigliata
            ? $"CONSIGLIO ASSICURAZIONE: SI, importo {suggerimento.ImportoConsigliato:0.00}"
            : "CONSIGLIO ASSICURAZIONE: NO");
        if (suggerimento.UsaConteggio)
        {
            Console.WriteLine($"Conteggio osservabile: RC {suggerimento.RunningCount:+0;-0;0} | TC {suggerimento.TrueCount:0.00} (intero {suggerimento.TrueCountIntero:+0;-0;0})");
        }

        Console.WriteLine($"Motivo: {suggerimento.Motivazione}");
        if (suggerimento.SupportoEv?.EvDisponibile == true)
        {
            Console.WriteLine($"Probabilita Blackjack banco: {suggerimento.SupportoEv.ProbabilitaBlackjackBanco!.Value:P4}");
            Console.WriteLine($"EV per unita assicurata: {suggerimento.SupportoEv.EvPerUnitaAssicurata!.Value:+0.000000;-0.000000;0.000000}");
            Console.WriteLine($"EV rispetto alla puntata principale: {suggerimento.SupportoEv.EvRispettoPuntataPrincipale!.Value:+0.000000;-0.000000;0.000000}");
        }
        else if (suggerimento.SupportoEv is not null)
        {
            Console.WriteLine($"Fallback EV: {suggerimento.SupportoEv.MotivoFallback}.");
        }
    }

    private static void StampaStatoTurno(ContestoTurnoInterattivoBlackjack contesto)
    {
        Console.WriteLine();
        Console.WriteLine($"ROUND {contesto.NumeroRound} - MANO {contesto.IndiceMano + 1}/{contesto.NumeroMani}");
        Console.WriteLine("Banco:");
        ConsoleCartaWriter.WriteMano([contesto.CartaScopertaBanco], conCartaCoperta: true);

        foreach (RiepilogoManoInCorsoBlackjack mano in contesto.Mani)
        {
            Console.Write(mano.Attiva ? "> " : "  ");
            // Dopo uno split si disegna solo la mano attiva, per far stare il tavolo in una schermata.
            string carteCompatte = mano.Attiva
                ? string.Empty
                : $" {PresentatoreTavoloTuiBlackjack.FormattaCarte(mano.Carte)}";
            Console.WriteLine($"Mano {mano.IndiceMano + 1}:{carteCompatte} -> {mano.Totale}" +
                              $"{(mano.IsSoft ? " soft" : string.Empty)} | puntata {mano.Puntata:0.00}");
            if (mano.Attiva)
            {
                ConsoleCartaWriter.WriteMano(mano.Carte);
            }
        }

        Console.WriteLine($"Saldo non impegnato: {contesto.SaldoDisponibile:0.00}");
        Console.WriteLine("Azioni consentite: " + string.Join(", ", contesto.AzioniConsentite.Select(DescriviAzione)));
    }

    private static void StampaAiutoAzioni(IEnumerable<AzioneGiocatoreBlackjack> consentite)
    {
        Console.WriteLine("Comandi: H/Hit/Carta, S/Stand/Stai, D/Double/Raddoppia, P/Split/Dividi, R/Resa.");
        Console.WriteLine("Disponibili ora: " + string.Join(", ", consentite.Select(DescriviAzione)));
    }

    private static bool ProvaMappareAzione(string comando, out AzioneGiocatoreBlackjack azione)
    {
        switch (comando)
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
            case "raddoppio":
                azione = AzioneGiocatoreBlackjack.DoubleDown;
                return true;
            case "p":
            case "split":
            case "dividi":
                azione = AzioneGiocatoreBlackjack.Split;
                return true;
            case "r":
            case "resa":
            case "surrender":
                azione = AzioneGiocatoreBlackjack.Surrender;
                return true;
            default:
                azione = default;
                return false;
        }
    }

    private static string DescriviAzione(AzioneGiocatoreBlackjack azione) => azione switch
    {
        AzioneGiocatoreBlackjack.Hit => "H=Carta",
        AzioneGiocatoreBlackjack.Stand => "S=Stai",
        AzioneGiocatoreBlackjack.DoubleDown => "D=Raddoppia",
        AzioneGiocatoreBlackjack.Split => "P=Dividi",
        AzioneGiocatoreBlackjack.Surrender => "R=Resa",
        _ => azione.ToString()
    };

    private static string DescriviAzioneBreve(AzioneGiocatoreBlackjack azione) => azione switch
    {
        AzioneGiocatoreBlackjack.Hit => "HIT",
        AzioneGiocatoreBlackjack.Stand => "STAND",
        AzioneGiocatoreBlackjack.DoubleDown => "DOUBLE DOWN",
        AzioneGiocatoreBlackjack.Split => "SPLIT",
        AzioneGiocatoreBlackjack.Surrender => "RESA",
        _ => azione.ToString().ToUpperInvariant()
    };

    private static string DescriviModalita(ModalitaAssistenteBlackjack modalita) => modalita switch
    {
        ModalitaAssistenteBlackjack.Disattivato => "Disattivato",
        ModalitaAssistenteBlackjack.Suggerimento => "Suggerimento su richiesta",
        ModalitaAssistenteBlackjack.Assistito => "Assistito",
        ModalitaAssistenteBlackjack.Esame => "Esame",
        _ => modalita.ToString()
    };

    private static string DescriviProfilo(ProfiloAssistenteBlackjack profilo) => profilo switch
    {
        ProfiloAssistenteBlackjack.StrategiaBase => "Strategia base coerente con S17/H17",
        ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo => "Strategia base + deviazioni Hi-Lo",
        ProfiloAssistenteBlackjack.ValoreAttesoEsatto => "EV esatto sulla composizione osservabile (fallback M10)",
        _ => profilo.ToString()
    };

    private static string DescriviEsito(EsitoRoundBlackjack esito) => esito switch
    {
        EsitoRoundBlackjack.VittoriaGiocatore => "VINTA",
        EsitoRoundBlackjack.VittoriaBanco => "PERSA",
        EsitoRoundBlackjack.Push => "PUSH",
        EsitoRoundBlackjack.Misto => "MISTA",
        _ => esito.ToString().ToUpperInvariant()
    };

    private static string DescriviCausa(CausaEsitoRoundBlackjack causa) => causa switch
    {
        CausaEsitoRoundBlackjack.BlackjackGiocatore => "Blackjack",
        CausaEsitoRoundBlackjack.BlackjackBanco => "Blackjack banco",
        CausaEsitoRoundBlackjack.EntrambiBlackjack => "entrambi Blackjack",
        CausaEsitoRoundBlackjack.GiocatoreSballato => "sballato",
        CausaEsitoRoundBlackjack.BancoSballato => "banco sballato",
        CausaEsitoRoundBlackjack.PunteggioGiocatoreSuperiore => "punteggio superiore",
        CausaEsitoRoundBlackjack.PunteggioBancoSuperiore => "punteggio banco superiore",
        CausaEsitoRoundBlackjack.PunteggioPari => "punteggio pari",
        CausaEsitoRoundBlackjack.ResaGiocatore => "resa",
        CausaEsitoRoundBlackjack.RisultatiMultipli => "risultati multipli",
        _ => causa.ToString()
    };

    private static bool ProvaLeggereImporto(string testo, out decimal importo) =>
        decimal.TryParse(
            testo.Trim().Replace(',', '.'),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out importo);

    private static string FormattaConSegno(decimal valore) =>
        valore > 0m ? $"+{valore:0.00}" : valore.ToString("0.00", CultureInfo.CurrentCulture);
}
