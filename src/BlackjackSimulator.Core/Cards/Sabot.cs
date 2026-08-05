namespace BlackjackSimulator.Core.Cards;

public sealed class Sabot : ISorgenteCarte
{
    private readonly List<Carta> _carte;
    private readonly MescolatoreFisherYates _mescolatore;
    private int _indiceProssimaCarta;

    public Sabot(ConfigurazioneSabot configurazione)
        : this(configurazione, new MescolatoreFisherYates())
    {
    }

    internal Sabot(
        ConfigurazioneSabot configurazione,
        MescolatoreFisherYates mescolatore)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        ArgumentNullException.ThrowIfNull(mescolatore);

        configurazione.Valida();

        Configurazione = configurazione;
        _mescolatore = mescolatore;
        _carte = MazzoFranceseFactory.Crea(configurazione);
    }

    public ConfigurazioneSabot Configurazione { get; }

    public int CarteTotali => _carte.Count;

    public int CarteDistribuite => _indiceProssimaCarta;

    public int CarteRimanenti => CarteTotali - CarteDistribuite;

    public int SogliaCartaDiTaglio => (int)Math.Floor(CarteTotali * Configurazione.Penetrazione);

    public bool CartaDiTaglioRaggiunta => CarteDistribuite >= SogliaCartaDiTaglio;

    public double MazziResiduiStimati => CarteRimanenti / 52.0;

    public void Mescola(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        _mescolatore.Mescola(_carte, random);
        _indiceProssimaCarta = 0;
    }

    public Carta Pesca()
    {
        if (CarteRimanenti == 0)
        {
            throw new InvalidOperationException("Non ci sono piu carte nel sabot.");
        }

        Carta carta = _carte[_indiceProssimaCarta];
        _indiceProssimaCarta++;
        return carta;
    }

    public IReadOnlyList<Carta> Pesca(int quantita)
    {
        if (quantita < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantita), quantita, "La quantita non puo essere negativa.");
        }

        if (quantita > CarteRimanenti)
        {
            throw new InvalidOperationException("Non ci sono abbastanza carte nel sabot.");
        }

        var risultato = new Carta[quantita];
        for (int indice = 0; indice < quantita; indice++)
        {
            risultato[indice] = Pesca();
        }

        return risultato;
    }

    public IReadOnlyList<Carta> Anteprima(int quantita)
    {
        if (quantita < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantita), quantita, "La quantita non puo essere negativa.");
        }

        if (quantita > CarteRimanenti)
        {
            throw new InvalidOperationException("Non ci sono abbastanza carte nel sabot.");
        }

        return _carte.GetRange(_indiceProssimaCarta, quantita).AsReadOnly();
    }

    public IReadOnlyList<Carta> CopiaOrdineCompleto() => _carte.ToArray();
}
