using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Training;

public interface IInterfacciaAllenamentoBlackjack
{
    void MostraInizio(int numeroEsercizi);

    AzioneGiocatoreBlackjack RichiediAzione(
        SituazioneAllenamentoBlackjack situazione,
        int indice,
        int totale);

    bool RichiediAssicurazione(
        SituazioneAllenamentoBlackjack situazione,
        int indice,
        int totale);

    void MostraCorrezione(EsitoEsercizioBlackjack esito);

    void MostraFine(RiepilogoAllenamentoBlackjack riepilogo);
}

public sealed record EsitoEsercizioBlackjack(
    SituazioneAllenamentoBlackjack Situazione,
    bool Corretto,
    string Risposta,
    string RispostaCorretta);

public sealed record RiepilogoAllenamentoBlackjack(
    int Esercizi,
    int Corretti,
    int Errori,
    IReadOnlyList<EsitoEsercizioBlackjack> Esiti)
{
    public double PercentualeCorretta => Esercizi == 0 ? 0d : Corretti * 100d / Esercizi;
}

public sealed class SessioneAllenamentoBlackjack
{
    public RiepilogoAllenamentoBlackjack Esegui(
        IEnumerable<SituazioneAllenamentoBlackjack> situazioni,
        IInterfacciaAllenamentoBlackjack interfaccia)
    {
        ArgumentNullException.ThrowIfNull(situazioni);
        ArgumentNullException.ThrowIfNull(interfaccia);
        SituazioneAllenamentoBlackjack[] elenco = situazioni.ToArray();
        interfaccia.MostraInizio(elenco.Length);
        var esiti = new List<EsitoEsercizioBlackjack>(elenco.Length);

        for (int indice = 0; indice < elenco.Length; indice++)
        {
            SituazioneAllenamentoBlackjack situazione = elenco[indice];
            EsitoEsercizioBlackjack esito;
            if (situazione.Tipo == TipoDecisioneValutataBlackjack.Assicurazione)
            {
                bool risposta = interfaccia.RichiediAssicurazione(situazione, indice + 1, elenco.Length);
                bool corretta = situazione.AssicurazioneConsigliata
                    ?? throw new InvalidOperationException("L'esercizio assicurativo non dispone della risposta corretta.");
                esito = new EsitoEsercizioBlackjack(
                    situazione,
                    risposta == corretta,
                    risposta ? "Assicurazione" : "No assicurazione",
                    corretta ? "Assicurazione" : "No assicurazione");
            }
            else
            {
                AzioneGiocatoreBlackjack risposta = interfaccia.RichiediAzione(situazione, indice + 1, elenco.Length);
                if (!situazione.AzioniConsentite.Contains(risposta))
                {
                    throw new InvalidOperationException("L'interfaccia di allenamento ha restituito un'azione non consentita.");
                }

                AzioneGiocatoreBlackjack corretta = situazione.AzioneConsigliata
                    ?? throw new InvalidOperationException("L'esercizio non dispone dell'azione corretta.");
                esito = new EsitoEsercizioBlackjack(
                    situazione,
                    risposta == corretta,
                    risposta.ToString(),
                    corretta.ToString());
            }

            esiti.Add(esito);
            interfaccia.MostraCorrezione(esito);
        }

        var riepilogo = new RiepilogoAllenamentoBlackjack(
            esiti.Count,
            esiti.Count(esito => esito.Corretto),
            esiti.Count(esito => !esito.Corretto),
            Array.AsReadOnly(esiti.ToArray()));
        interfaccia.MostraFine(riepilogo);
        return riepilogo;
    }
}
