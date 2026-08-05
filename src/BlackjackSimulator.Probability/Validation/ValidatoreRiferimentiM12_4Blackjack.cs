namespace BlackjackSimulator.Probability.Validation;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;

public sealed record EsitoRiferimentoNumericoBlackjack(
    string Id,
    string Tipo,
    string Descrizione,
    string Origine,
    bool Superato,
    double ErroreMassimo,
    string Dettaglio);

public sealed class RapportoValidazioneNumericaBlackjack
{
    internal RapportoValidazioneNumericaBlackjack(
        IEnumerable<EsitoRiferimentoNumericoBlackjack> esiti)
    {
        ArgumentNullException.ThrowIfNull(esiti);
        Esiti = Array.AsReadOnly(esiti.ToArray());
    }

    public string VersioneSchema => CatalogoRiferimentiM12_4Blackjack.VersioneSchema;

    public IReadOnlyList<EsitoRiferimentoNumericoBlackjack> Esiti { get; }

    public int Totale => Esiti.Count;

    public int Superati => Esiti.Count(esito => esito.Superato);

    public bool TuttiSuperati => Totale > 0 && Superati == Totale;

    public double ErroreMassimo => Esiti.Count == 0 ? 0.0 : Esiti.Max(esito => esito.ErroreMassimo);
}

public sealed class ValidatoreRiferimentiM12_4Blackjack
{
    public RapportoValidazioneNumericaBlackjack Valida(
        double tolleranza = CatalogoRiferimentiM12_4Blackjack.Tolleranza,
        VincoliCalcoloProbabilitaBlackjack? vincoli = null)
    {
        if (!double.IsFinite(tolleranza) || tolleranza <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tolleranza));
        }

        vincoli ??= VincoliCalcoloProbabilitaBlackjack.NessunLimite;
        var esiti = new List<EsitoRiferimentoNumericoBlackjack>();
        ValidaBanco(esiti, tolleranza, vincoli);
        ValidaGiocatore(esiti, tolleranza, vincoli);
        ValidaSplit(esiti, tolleranza, vincoli);
        return new RapportoValidazioneNumericaBlackjack(esiti);
    }

    private static void ValidaBanco(
        ICollection<EsitoRiferimentoNumericoBlackjack> esiti,
        double tolleranza,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        var calcolatore = new CalcolatoreDistribuzioneBancoBlackjack();
        foreach (ScenarioRiferimentoBancoBlackjack scenario in CatalogoRiferimentiM12_4Blackjack.Banco)
        {
            DistribuzioneEsitiBancoBlackjack ottenuta =
                calcolatore.Calcola(scenario.Richiesta, vincoli).Distribuzione;
            DistribuzioneAttesaBancoBlackjack attesa = scenario.Atteso;
            double errore = MassimoErrore(
                (ottenuta.BlackjackNaturale, attesa.BlackjackNaturale),
                (ottenuta.Diciassette, attesa.Diciassette),
                (ottenuta.Diciotto, attesa.Diciotto),
                (ottenuta.Diciannove, attesa.Diciannove),
                (ottenuta.Venti, attesa.Venti),
                (ottenuta.VentunoNonNaturale, attesa.VentunoNonNaturale),
                (ottenuta.Sballamento, attesa.Sballamento),
                (ottenuta.SabotEsaurito, attesa.SabotEsaurito));

            esiti.Add(new(
                scenario.Id,
                "banco",
                scenario.Descrizione,
                scenario.Origine,
                errore <= tolleranza && ottenuta.IsCompleta,
                errore,
                $"totale={ottenuta.Totale:R}; completa={ottenuta.IsCompleta}"));
        }
    }

    private static void ValidaGiocatore(
        ICollection<EsitoRiferimentoNumericoBlackjack> esiti,
        double tolleranza,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        var calcolatore = new CalcolatoreValoreAttesoGiocatoreBlackjack();
        foreach (ScenarioRiferimentoGiocatoreBlackjack scenario in CatalogoRiferimentiM12_4Blackjack.Giocatore)
        {
            RisultatoCalcoloValoreAttesoBlackjack ottenuto =
                calcolatore.Calcola(scenario.Richiesta, vincoli);
            ValoriAttesiGiocatoreBlackjack atteso = scenario.Atteso;
            var coppie = new List<(double Ottenuto, double Atteso)>
            {
                (ottenuto.EvStand, atteso.Stand)
            };
            AggiungiSeDefinito(coppie, ottenuto.EvHit, atteso.Hit);
            AggiungiSeDefinito(coppie, ottenuto.EvDoubleDown, atteso.DoubleDown);
            AggiungiSeDefinito(coppie, ottenuto.EvResa, atteso.Resa);

            double errore = MassimoErrore(coppie.ToArray());
            bool azioneCorretta = ottenuto.AzioneMigliore == atteso.AzioneMigliore;
            bool relazioneTabellare =
                (ottenuto.AzioneMigliore == scenario.AzioneTabellareM10) ==
                scenario.ConcordanzaTabellareAttesa;

            esiti.Add(new(
                scenario.Id,
                "giocatore",
                scenario.Descrizione,
                scenario.Origine,
                errore <= tolleranza && azioneCorretta && relazioneTabellare,
                errore,
                $"azioneEV={ottenuto.AzioneMigliore}; tabellaM10={scenario.AzioneTabellareM10}; " +
                $"concordanzaAttesa={scenario.ConcordanzaTabellareAttesa}"));
        }
    }

    private static void ValidaSplit(
        ICollection<EsitoRiferimentoNumericoBlackjack> esiti,
        double tolleranza,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        foreach (ScenarioRiferimentoSplitBlackjack scenario in CatalogoRiferimentiM12_4Blackjack.Split)
        {
            RisultatoCalcoloValoreAttesoSplitBlackjack ottenuto =
                calcolatore.Calcola(scenario.Richiesta, vincoli);
            double errore = Math.Abs(ottenuto.ValoreAttesoSplit - scenario.ValoreAttesoSplit);

            esiti.Add(new(
                scenario.Id,
                "split",
                scenario.Descrizione,
                scenario.Origine,
                errore <= tolleranza,
                errore,
                $"EV={ottenuto.ValoreAttesoSplit:R}; stati={ottenuto.StatiMemorizzati}"));
        }
    }

    private static void AggiungiSeDefinito(
        ICollection<(double Ottenuto, double Atteso)> coppie,
        double? ottenuto,
        double? atteso)
    {
        if (!atteso.HasValue)
        {
            return;
        }

        if (!ottenuto.HasValue)
        {
            coppie.Add((double.PositiveInfinity, atteso.Value));
            return;
        }

        coppie.Add((ottenuto.Value, atteso.Value));
    }

    private static double MassimoErrore(params (double Ottenuto, double Atteso)[] coppie) =>
        coppie.Max(coppia => Math.Abs(coppia.Ottenuto - coppia.Atteso));
}
