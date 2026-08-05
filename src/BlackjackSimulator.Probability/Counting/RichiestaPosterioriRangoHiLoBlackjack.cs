using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Informazioni disponibili a un contatore che conserva running count e profondita,
/// ma conosce esattamente soltanto le carte ancora visibili nel contesto corrente.
/// </summary>
public sealed class RichiestaPosterioriRangoHiLoBlackjack
{
    public RichiestaPosterioriRangoHiLoBlackjack(
        ComposizioneSabotBlackjack composizioneIniziale,
        ComposizioneSabotBlackjack carteVisibiliConosciute,
        int carteRimanenti,
        int runningCount)
    {
        ArgumentNullException.ThrowIfNull(composizioneIniziale);
        ArgumentNullException.ThrowIfNull(carteVisibiliConosciute);

        if (composizioneIniziale.TotaleCarte <= 0)
        {
            throw new ArgumentException(
                "La composizione iniziale non puo essere vuota.",
                nameof(composizioneIniziale));
        }

        if (carteRimanenti is <= 0 || carteRimanenti > composizioneIniziale.TotaleCarte)
        {
            throw new ArgumentOutOfRangeException(
                nameof(carteRimanenti),
                carteRimanenti,
                "Le carte rimanenti devono essere comprese tra 1 e il totale iniziale.");
        }

        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            if (carteVisibiliConosciute[categoria] > composizioneIniziale[categoria])
            {
                throw new ArgumentException(
                    $"Le carte visibili della categoria {categoria} superano la composizione iniziale.",
                    nameof(carteVisibiliConosciute));
            }
        }

        int carteOsservateTotali = composizioneIniziale.TotaleCarte - carteRimanenti;
        if (carteVisibiliConosciute.TotaleCarte > carteOsservateTotali)
        {
            throw new ArgumentException(
                "Le carte visibili note non possono superare tutte le carte osservate alla profondita indicata.",
                nameof(carteVisibiliConosciute));
        }

        ComposizioneIniziale = composizioneIniziale;
        CarteVisibiliConosciute = carteVisibiliConosciute;
        CarteRimanenti = carteRimanenti;
        RunningCount = runningCount;
        ComposizionePrimaDellaStoriaCompressa = Sottrai(
            composizioneIniziale,
            carteVisibiliConosciute);

        RunningCountCarteVisibili = CalcolaRunningCount(carteVisibiliConosciute);
        CarteStoricheCompresse = carteOsservateTotali - carteVisibiliConosciute.TotaleCarte;
        RunningCountStoriaCompressa = checked(runningCount - RunningCountCarteVisibili);

        if (Math.Abs((long)RunningCountStoriaCompressa) > CarteStoricheCompresse)
        {
            throw new ArgumentOutOfRangeException(
                nameof(runningCount),
                runningCount,
                "Il running count residuo non e compatibile con il numero di carte storiche compresse.");
        }
    }

    public ComposizioneSabotBlackjack ComposizioneIniziale { get; }

    /// <summary>
    /// Carte delle quali si conserva ancora il rango esatto: mano corrente,
    /// carta scoperta del banco ed eventuali altre carte esplicitamente note.
    /// </summary>
    public ComposizioneSabotBlackjack CarteVisibiliConosciute { get; }

    /// <summary>
    /// Carte non osservate, inclusa l'eventuale carta coperta del banco.
    /// </summary>
    public int CarteRimanenti { get; }

    public int RunningCount { get; }

    public int CarteOsservateTotali => ComposizioneIniziale.TotaleCarte - CarteRimanenti;

    public int CarteStoricheCompresse { get; }

    public int RunningCountCarteVisibili { get; }

    public int RunningCountStoriaCompressa { get; }

    public ComposizioneSabotBlackjack ComposizionePrimaDellaStoriaCompressa { get; }

    public double MazziResiduiStimati => CarteRimanenti / 52d;

    public double TrueCount => RunningCount / Math.Max(0.25d, MazziResiduiStimati);

    public double Penetrazione => CarteOsservateTotali / (double)ComposizioneIniziale.TotaleCarte;

    public static RichiestaPosterioriRangoHiLoBlackjack CreaStandard(
        int numeroMazzi,
        IEnumerable<CategoriaCartaBlackjack> carteVisibiliConosciute,
        int carteRimanenti,
        int runningCount)
    {
        ArgumentNullException.ThrowIfNull(carteVisibiliConosciute);

        return new RichiestaPosterioriRangoHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(numeroMazzi),
            CreaComposizione(carteVisibiliConosciute),
            carteRimanenti,
            runningCount);
    }

    public static ComposizioneSabotBlackjack CreaComposizione(
        IEnumerable<CategoriaCartaBlackjack> categorie)
    {
        ArgumentNullException.ThrowIfNull(categorie);

        int[] conteggi = new int[10];
        foreach (CategoriaCartaBlackjack categoria in categorie)
        {
            if (!Enum.IsDefined(categoria))
            {
                throw new ArgumentOutOfRangeException(nameof(categorie), categoria, "Categoria non riconosciuta.");
            }

            int indice = categoria.Indice();
            conteggi[indice] = checked(conteggi[indice] + 1);
        }

        return CreaComposizione(conteggi);
    }

    internal static int CalcolaRunningCount(ComposizioneSabotBlackjack composizione)
    {
        int risultato = 0;
        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            risultato = checked(
                risultato +
                (composizione[categoria] * categoria.GruppoHiLo().ValoreHiLo()));
        }

        return risultato;
    }

    internal static ComposizioneSabotBlackjack CreaComposizione(IReadOnlyList<int> conteggi) => new(
        conteggi[0],
        conteggi[1],
        conteggi[2],
        conteggi[3],
        conteggi[4],
        conteggi[5],
        conteggi[6],
        conteggi[7],
        conteggi[8],
        conteggi[9]);

    private static ComposizioneSabotBlackjack Sottrai(
        ComposizioneSabotBlackjack minuendo,
        ComposizioneSabotBlackjack sottraendo)
    {
        int[] conteggi = new int[10];
        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            conteggi[categoria.Indice()] = minuendo[categoria] - sottraendo[categoria];
        }

        return CreaComposizione(conteggi);
    }
}
