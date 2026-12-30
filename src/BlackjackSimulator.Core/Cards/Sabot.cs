namespace BlackjackSimulator.Core.Cards;

public sealed class Sabot : ISorgenteCarte
{
    private readonly List<Carta> _carte;
    private readonly MescolatoreFisherYates _mescolatore;
    private int _indiceProssimaCarta;
    private int _indiceInizioRound;
    private Random? _random;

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

    public bool CartaDiTaglioRaggiunta => ScartiRimescolati || CarteDistribuite >= SogliaCartaDiTaglio;

    /// <summary>
    /// Vero se il sabot e finito a meta round e gli scarti sono tornati in gioco:
    /// al termine del round va rimescolato per intero.
    /// </summary>
    public bool ScartiRimescolati { get; private set; }

    public int NumeroRimescolamentiScarti { get; private set; }

    /// <summary>Quota del sabot distribuita dall'ultimo mescolamento completo.</summary>
    public double PenetrazioneRaggiunta => ScartiRimescolati ? 1d : CarteDistribuite / (double)CarteTotali;

    /// <summary>Segnala che gli scarti dei round precedenti sono di nuovo ignoti.</summary>
    public event Action? AlRimescolamentoScarti;

    public double MazziResiduiStimati => CarteRimanenti / 52.0;

    public void Mescola(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        _mescolatore.Mescola(_carte, random);
        _indiceProssimaCarta = 0;
        _indiceInizioRound = 0;
        _random = random;
        ScartiRimescolati = false;
    }

    /// <summary>
    /// Segna l'inizio di un round: le carte gia distribuite diventano scarti,
    /// che si possono rimescolare se il sabot finisce prima della fine del round.
    /// </summary>
    public void IniziaRound() => _indiceInizioRound = _indiceProssimaCarta;

    public Carta Pesca()
    {
        if (CarteRimanenti == 0 && !RimescolaScarti())
        {
            throw new InvalidOperationException("Non ci sono piu carte nel sabot.");
        }

        Carta carta = _carte[_indiceProssimaCarta];
        _indiceProssimaCarta++;
        return carta;
    }

    private bool RimescolaScarti()
    {
        if (_random is null || _indiceInizioRound == 0)
        {
            return false;
        }

        List<Carta> scarti = _carte.GetRange(0, _indiceInizioRound);
        List<Carta> inGioco = _carte.GetRange(_indiceInizioRound, _indiceProssimaCarta - _indiceInizioRound);
        _mescolatore.Mescola(scarti, _random);
        _carte.Clear();
        _carte.AddRange(inGioco);
        _carte.AddRange(scarti);
        _indiceProssimaCarta = inGioco.Count;
        _indiceInizioRound = 0;
        ScartiRimescolati = true;
        NumeroRimescolamentiScarti++;
        AlRimescolamentoScarti?.Invoke();
        return true;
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
