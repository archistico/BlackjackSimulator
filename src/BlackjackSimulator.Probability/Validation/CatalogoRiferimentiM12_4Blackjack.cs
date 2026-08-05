namespace BlackjackSimulator.Probability.Validation;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

public sealed record DistribuzioneAttesaBancoBlackjack(
    double BlackjackNaturale,
    double Diciassette,
    double Diciotto,
    double Diciannove,
    double Venti,
    double VentunoNonNaturale,
    double Sballamento,
    double SabotEsaurito = 0.0);

public sealed record ScenarioRiferimentoBancoBlackjack(
    string Id,
    string Descrizione,
    string Origine,
    RichiestaDistribuzioneBancoBlackjack Richiesta,
    DistribuzioneAttesaBancoBlackjack Atteso);

public sealed record ValoriAttesiGiocatoreBlackjack(
    double Stand,
    double? Hit,
    double? DoubleDown,
    double? Resa,
    AzioneGiocatoreBlackjack AzioneMigliore);

public sealed record ScenarioRiferimentoGiocatoreBlackjack(
    string Id,
    string Descrizione,
    string Origine,
    RichiestaValoreAttesoGiocatoreBlackjack Richiesta,
    ValoriAttesiGiocatoreBlackjack Atteso,
    AzioneGiocatoreBlackjack AzioneTabellareM10,
    bool ConcordanzaTabellareAttesa);

public sealed record ScenarioRiferimentoSplitBlackjack(
    string Id,
    string Descrizione,
    string Origine,
    RichiestaValoreAttesoSplitBlackjack Richiesta,
    double ValoreAttesoSplit);

public static class CatalogoRiferimentiM12_4Blackjack
{
    public const string VersioneSchema = "blackjack-probability-reference-v1";
    public const double Tolleranza = 1e-12;

    public static IReadOnlyList<ScenarioRiferimentoBancoBlackjack> Banco { get; } =
        Array.AsReadOnly<ScenarioRiferimentoBancoBlackjack>(
        [
            new(
                "dealer-1d-5-s17",
                "Un mazzo, carta scoperta 5, S17.",
                "Riferimento numerico versionato M12.1; enumerazione esaustiva senza rimpiazzo.",
                RichiestaBancoStandard(1, CategoriaCartaBlackjack.Cinque, false),
                new(
                    0.0,
                    0.1196872903844351,
                    0.12348305862492073,
                    0.11690947571246704,
                    0.10469365813771475,
                    0.10632136429637964,
                    0.4289051528440827)),
            new(
                "dealer-1d-a-s17-peek",
                "Un mazzo, Asso scoperto, S17 e peek negativo.",
                "Riferimento numerico versionato M12.1; enumerazione esaustiva condizionata.",
                RichiestaBancoStandard(1, CategoriaCartaBlackjack.Asso, false),
                new(
                    0.0,
                    0.18378593840602184,
                    0.1908901660115011,
                    0.18867989934595686,
                    0.19169199620884192,
                    0.0751370569466739,
                    0.16981494308100437))
        ]);

    public static IReadOnlyList<ScenarioRiferimentoGiocatoreBlackjack> Giocatore { get; } =
        Array.AsReadOnly<ScenarioRiferimentoGiocatoreBlackjack>(
        [
            new(
                "player-1d-16v10-s17-ls",
                "Hard 16 contro 10, un mazzo, S17, resa tardiva.",
                "Riferimento numerico versionato M12.2.",
                RichiestaGiocatoreStandard(1, CategoriaCartaBlackjack.Dieci,
                    [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei],
                    h17: false, resa: true),
                new(-0.5429518538245026, -0.5069292425788110, -1.0138584851576220, -0.5,
                    AzioneGiocatoreBlackjack.Surrender),
                AzioneGiocatoreBlackjack.Surrender,
                true),
            new(
                "player-6d-11v6-s17",
                "Hard 11 contro 6, sei mazzi, S17.",
                "Riferimento numerico versionato M12.2.",
                RichiestaGiocatoreStandard(6, CategoriaCartaBlackjack.Sei,
                    [CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei]),
                new(-0.15082601322232533, 0.34133234789564976, 0.6826646957912995, null,
                    AzioneGiocatoreBlackjack.DoubleDown),
                AzioneGiocatoreBlackjack.DoubleDown,
                true),
            new(
                "player-1d-a7v9-s17",
                "Soft 18 contro 9, un mazzo, S17.",
                "Riferimento numerico versionato M12.2.",
                RichiestaGiocatoreStandard(1, CategoriaCartaBlackjack.Nove,
                    [CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette]),
                new(-0.1788318629669231, -0.08695751684413064, -0.25449664430021307, null,
                    AzioneGiocatoreBlackjack.Hit),
                AzioneGiocatoreBlackjack.Hit,
                true),
            new(
                "player-1d-a7v2-s17",
                "Soft 18 contro 2, un mazzo, S17.",
                "Riferimento numerico versionato M12.2.",
                RichiestaGiocatoreStandard(1, CategoriaCartaBlackjack.Due,
                    [CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette]),
                new(0.13580236718367195, 0.06524795448455256, 0.12757820787346824, null,
                    AzioneGiocatoreBlackjack.Stand),
                AzioneGiocatoreBlackjack.Stand,
                true),
            new(
                "player-1d-12v6-s17-composition",
                "Hard 12 contro 6, un mazzo: la composizione finita cambia la decisione tabellare.",
                "Riferimento numerico versionato M12.2 e controllo esplicito composition-dependent.",
                RichiestaGiocatoreStandard(1, CategoriaCartaBlackjack.Sei,
                    [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Due]),
                new(-0.16037864175353106, -0.1594358176589340, null, null,
                    AzioneGiocatoreBlackjack.Hit),
                AzioneGiocatoreBlackjack.Stand,
                false),
            new(
                "player-1d-17va-h17-ls",
                "Hard 17 contro Asso, un mazzo, H17, resa tardiva.",
                "Riferimento numerico versionato M12.2; differenza H17.",
                RichiestaGiocatoreStandard(1, CategoriaCartaBlackjack.Asso,
                    [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sette],
                    h17: true, resa: true),
                new(-0.5038857658281062, null, null, -0.5,
                    AzioneGiocatoreBlackjack.Surrender),
                AzioneGiocatoreBlackjack.Surrender,
                true)
        ]);

    public static IReadOnlyList<ScenarioRiferimentoSplitBlackjack> Split { get; } =
        Array.AsReadOnly<ScenarioRiferimentoSplitBlackjack>(
        [
            new(
                "split-aa-v6-reduced",
                "Split di Assi contro 6, due mani, una carta per Asso, sabot ridotto.",
                "Enumerazione indipendente completa delle assegnazioni hole/mano1/mano2 e del banco.",
                new RichiestaValoreAttesoSplitBlackjack(
                    new ComposizioneSabotBlackjack(
                        assi: 0, due: 0, tre: 0, quattro: 0, cinque: 0,
                        sei: 3, sette: 0, otto: 0, nove: 0, carteValoreDieci: 2),
                    CategoriaCartaBlackjack.Asso,
                    CategoriaCartaBlackjack.Sei,
                    RegoleBancoBlackjack.StaSuSoft17(),
                    doubleAfterSplitConsentito: false,
                    massimoMani: 2,
                    resplitAssiConsentito: false,
                    unaCartaDopoSplitAssi: true),
                1.6)
        ]);

    private static RichiestaDistribuzioneBancoBlackjack RichiestaBancoStandard(
        int mazzi,
        CategoriaCartaBlackjack cartaScoperta,
        bool h17)
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(mazzi).Rimuovi(cartaScoperta);
        CondizionamentoPeekBancoBlackjack peek =
            cartaScoperta is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno;

        return new RichiestaDistribuzioneBancoBlackjack(
            composizione,
            cartaScoperta,
            h17 ? RegoleBancoBlackjack.PescaSuSoft17Attivo() : RegoleBancoBlackjack.StaSuSoft17(),
            peek);
    }

    private static RichiestaValoreAttesoGiocatoreBlackjack RichiestaGiocatoreStandard(
        int mazzi,
        CategoriaCartaBlackjack cartaBanco,
        IReadOnlyList<CategoriaCartaBlackjack> carteGiocatore,
        bool h17 = false,
        bool resa = false)
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(mazzi).Rimuovi(cartaBanco);
        foreach (CategoriaCartaBlackjack carta in carteGiocatore)
        {
            composizione = composizione.Rimuovi(carta);
        }

        CondizionamentoPeekBancoBlackjack peek =
            cartaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno;

        return new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            new ManoProbabilitaBlackjack(carteGiocatore),
            cartaBanco,
            h17 ? RegoleBancoBlackjack.PescaSuSoft17Attivo() : RegoleBancoBlackjack.StaSuSoft17(),
            peek,
            raddoppioConsentito: true,
            resaTardivaConsentita: resa);
    }
}
