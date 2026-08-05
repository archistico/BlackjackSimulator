namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Riferimenti didattici versionati. Non rappresentano criteri di sizing ottimale.
/// </summary>
public static class CatalogoSpreadHiLoM14_4Blackjack
{
    public const string VersioneSchema = "blackjack-hilo-spread-reference-v1";

    public static SchemaFasceTrueCountHiLoBlackjack CreaSchemaStandard() =>
        SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();

    public static SpreadPuntataFasceHiLoBlackjack CreaPuntataFissaUno() =>
        SpreadPuntataFasceHiLoBlackjack.CreaFisso(CreaSchemaStandard());

    public static SpreadPuntataFasceHiLoBlackjack CreaSpreadM6UnoOtto() =>
        SpreadPuntataFasceHiLoBlackjack.CreaM6(CreaSchemaStandard());
}
