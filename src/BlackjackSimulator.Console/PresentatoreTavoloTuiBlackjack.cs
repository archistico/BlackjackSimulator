using System.Globalization;
using System.Text;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal static class PresentatoreTavoloTuiBlackjack
{
    public static string FormattaCarta(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);
        if (carta.IsJolly)
        {
            return "JOLLY";
        }

        string rango = carta.Rango switch
        {
            Rango.Asso => "A",
            Rango.Fante => "J",
            Rango.Donna => "Q",
            Rango.Re => "K",
            _ => ((int)carta.Rango).ToString(CultureInfo.InvariantCulture)
        };
        string seme = carta.Seme switch
        {
            Seme.Cuori => "♥",
            Seme.Quadri => "♦",
            Seme.Fiori => "♣",
            Seme.Picche => "♠",
            _ => "?"
        };
        return rango + seme;
    }

    public static string FormattaCarte(IEnumerable<Carta> carte)
    {
        ArgumentNullException.ThrowIfNull(carte);
        return string.Join(' ', carte.Select(FormattaCarta));
    }

    public static string CreaBarraInformazioni(
        StatoTavoloTuiBlackjack stato,
        ContestoTurnoInterattivoBlackjack contesto,
        SuggerimentoDecisioneBlackjack? suggerimento)
    {
        ArgumentNullException.ThrowIfNull(stato);
        ArgumentNullException.ThrowIfNull(contesto);
        string sabot = stato.UltimaPuntata is null
            ? "Sabot: n/d"
            : $"Sabot prima round: {stato.UltimaPuntata.CarteRimanenti} carte";
        string conteggio = suggerimento?.UsaConteggio == true
            ? Invariante($"RC {suggerimento.RunningCount:+0;-0;0} | TC {suggerimento.TrueCount:0.00}")
            : "Conteggio: non esposto";

        return Invariante(
                   $"Round {contesto.NumeroRound} | Mano {contesto.IndiceMano + 1}/{contesto.NumeroMani} | Saldo libero {contesto.SaldoDisponibile:0.00} | Puntata {contesto.PuntataMano:0.00}") +
               $"\n{sabot} | {conteggio}";
    }

    public static string CreaPannelloBanco(ContestoTurnoInterattivoBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return $"Carta scoperta: {FormattaCarta(contesto.CartaScopertaBanco)}\n" +
               $"Seconda carta: [COPERTA] | Regola: {(contesto.BancoPescaSuSoft17 ? "H17" : "S17")}";
    }

    public static string CreaPannelloMani(ContestoTurnoInterattivoBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return string.Join(
            '\n',
            contesto.Mani.OrderBy(mano => mano.IndiceMano).Select(mano =>
            {
                string attiva = mano.Attiva ? ">" : " ";
                string origine = mano.DerivataDaSplit ? " SPLIT" : string.Empty;
                string tipo = mano.IsSoft ? " soft" : string.Empty;
                return Invariante(
                    $"{attiva} Mano {mano.IndiceMano + 1}{origine}: {FormattaCarte(mano.Carte)} = {mano.Totale}{tipo} | {mano.Puntata:0.00}");
            }));
    }

    public static string CreaPannelloSuggerimento(SuggerimentoDecisioneBlackjack? suggerimento)
    {
        if (suggerimento is null)
        {
            return "Suggerimento non mostrato. In modalita su richiesta usare il pulsante CONSIGLIO.";
        }

        var testo = new StringBuilder();
        testo.Append("Azione: ")
            .AppendLine(CatalogoAzioniTavoloTuiBlackjack.Descrivi(suggerimento.AzioneConsigliata));
        if (suggerimento.DeviazioneHiLoApplicata)
        {
            testo.Append("Riferimento base: ")
                .AppendLine(CatalogoAzioniTavoloTuiBlackjack.Descrivi(suggerimento.AzioneStrategiaBase));
        }

        if (suggerimento.UsaConteggio)
        {
            testo.Append("Conteggio: RC ")
                .AppendFormat(CultureInfo.InvariantCulture, "{0:+0;-0;0}", suggerimento.RunningCount)
                .Append(" | TC ")
                .AppendFormat(CultureInfo.InvariantCulture, "{0:0.00}", suggerimento.TrueCount)
                .Append(" | intero ")
                .AppendFormat(CultureInfo.InvariantCulture, "{0:+0;-0;0}", suggerimento.TrueCountIntero)
                .AppendLine();
        }

        testo.Append("Motivo: ").AppendLine(suggerimento.Motivazione);
        if (suggerimento.SupportoEv?.EvDisponibile == true)
        {
            testo.AppendLine("EV netti per unita:");
            AggiungiValoriAttesi(testo, suggerimento.SupportoEv);
        }
        else if (suggerimento.SupportoEv is not null)
        {
            testo.Append("Fallback EV: ").Append(suggerimento.SupportoEv.MotivoFallback).AppendLine(".");
            if (suggerimento.SupportoEv.HaEvParziali)
            {
                testo.AppendLine("EV netti disponibili (elenco incompleto):");
                AggiungiValoriAttesi(testo, suggerimento.SupportoEv);
            }
        }
        else
        {
            testo.Append("Riferimento tabellare: nessun EV numerico.");
        }

        return testo.ToString().TrimEnd();
    }

    private static void AggiungiValoriAttesi(StringBuilder testo, SupportoEvDecisioneBlackjack supporto)
    {
        foreach (KeyValuePair<AzioneGiocatoreBlackjack, double> voce in supporto.ValoriAttesi.OrderBy(voce => voce.Key))
        {
            testo.Append("  ")
                .Append(CatalogoAzioniTavoloTuiBlackjack.Descrivi(voce.Key).PadRight(26))
                .AppendFormat(CultureInfo.InvariantCulture, " {0:+0.000000;-0.000000;0.000000}", voce.Value)
                .AppendLine(supporto.EvApprossimato(voce.Key) ? " (approssimato)" : string.Empty);
        }
    }

    public static string CreaPannelloSuggerimentoAssicurazione(
        SuggerimentoAssicurazioneBlackjack? suggerimento)
    {
        if (suggerimento is null)
        {
            return "Suggerimento assicurazione non mostrato.";
        }

        var testo = new StringBuilder();
        testo.Append(suggerimento.AssicurazioneConsigliata
            ? Invariante($"Consiglio: SI, importo {suggerimento.ImportoConsigliato:0.00}")
            : "Consiglio: NO");
        if (suggerimento.UsaConteggio)
        {
            testo.Append(Invariante(
                $"\nConteggio: RC {suggerimento.RunningCount:+0;-0;0} | TC {suggerimento.TrueCount:0.00}"));
        }

        testo.Append("\nMotivo: ").Append(suggerimento.Motivazione);
        if (suggerimento.SupportoEv?.EvDisponibile == true)
        {
            testo.AppendFormat(
                CultureInfo.InvariantCulture,
                "\nP(BJ banco) {0:P4} | EV/unita {1:+0.000000;-0.000000;0.000000}",
                suggerimento.SupportoEv.ProbabilitaBlackjackBanco,
                suggerimento.SupportoEv.EvPerUnitaAssicurata);
        }

        return testo.ToString();
    }

    public static string CreaRiepilogoRound(RiepilogoRoundInterattivoBlackjack riepilogo)
    {
        ArgumentNullException.ThrowIfNull(riepilogo);
        var testo = new StringBuilder();
        testo.Append("Banco: ")
            .Append(FormattaCarte(riepilogo.CarteBanco))
            .Append(" = ")
            .Append(riepilogo.TotaleBanco)
            .AppendLine(riepilogo.BancoSoft ? " soft" : string.Empty);

        foreach (RiepilogoManoTerminataBlackjack mano in riepilogo.Mani.OrderBy(mano => mano.IndiceMano))
        {
            testo.Append("Mano ")
                .Append(mano.IndiceMano + 1)
                .Append(": ")
                .Append(FormattaCarte(mano.Carte))
                .Append(" = ")
                .Append(mano.Totale)
                .Append(" | ")
                .Append(mano.Esito)
                .Append(" | ")
                .AppendFormat(CultureInfo.InvariantCulture, "{0:+0.00;-0.00;0.00}", mano.VariazioneNetta)
                .AppendLine();
        }

        if (riepilogo.PuntataAssicurazione > 0m)
        {
            testo.AppendFormat(
                CultureInfo.InvariantCulture,
                "Assicurazione: puntata {0:0.00} | variazione {1:+0.00;-0.00;0.00}\n",
                riepilogo.PuntataAssicurazione,
                riepilogo.VariazioneAssicurazione);
        }

        testo.AppendFormat(
            CultureInfo.InvariantCulture,
            "Round {0:+0.00;-0.00;0.00} | Saldo {1:0.00}",
            riepilogo.VariazioneNetta,
            riepilogo.SaldoFinale);
        return testo.ToString();
    }

    public static string CreaRiepilogoFine(RiepilogoFineSessioneBlackjack riepilogo)
    {
        ArgumentNullException.ThrowIfNull(riepilogo);
        string causa = riepilogo.SaldoEsaurito
            ? "saldo esaurito"
            : riepilogo.LimiteRoundRaggiunto
                ? "limite round raggiunto"
                : riepilogo.UscitaRichiesta
                    ? "uscita richiesta"
                    : "sessione conclusa";
        return string.Join(
            '\n',
            Invariante($"Round: {riepilogo.RoundGiocati}"),
            Invariante($"Mescolamenti: {riepilogo.Mescolamenti}"),
            Invariante($"Saldo iniziale/finale: {riepilogo.SaldoIniziale:0.00} / {riepilogo.SaldoFinale:0.00}"),
            Invariante($"Variazione: {riepilogo.VariazioneNetta:+0.00;-0.00;0.00}"),
            $"Conclusione: {causa}.");
    }

    private static string Invariante(FormattableString testo) =>
        testo.ToString(CultureInfo.InvariantCulture);
}
