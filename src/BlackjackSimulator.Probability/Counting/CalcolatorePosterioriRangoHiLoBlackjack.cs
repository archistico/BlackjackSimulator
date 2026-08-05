using System.Numerics;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Calcola marginali esatte per ogni rango e fornisce enumerazione o campionamento
/// dalla distribuzione congiunta condizionata a profondita e running count.
/// </summary>
public sealed class CalcolatorePosterioriRangoHiLoBlackjack
{
    public DistribuzionePosterioriRangoHiLoBlackjack Calcola(
        RichiestaPosterioriRangoHiLoBlackjack richiesta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        var modello = new ModelloPosterioreCongiunto(richiesta, cancellationToken);
        return modello.CreaDistribuzioneMarginale();
    }

    internal ModelloPosterioreCongiunto CreaModello(
        RichiestaPosterioriRangoHiLoBlackjack richiesta,
        CancellationToken cancellationToken) => new(richiesta, cancellationToken);
}

internal sealed class ModelloPosterioreCongiunto
{
    private static readonly CategoriaCartaBlackjack[] Categorie =
        Enum.GetValues<CategoriaCartaBlackjack>();

    private readonly RichiestaPosterioriRangoHiLoBlackjack _richiesta;
    private readonly int[] _disponibili;
    private readonly int[] _valoriHiLo;
    private readonly Dictionary<(int N, int K), BigInteger> _cacheCombinazioni = [];
    private readonly Dictionary<ChiaveDp, BigInteger> _cachePesi = [];
    private readonly Dictionary<ChiaveDp, BigInteger> _cacheNumeroStati = [];
    private readonly CancellationToken _cancellationToken;

    public ModelloPosterioreCongiunto(
        RichiestaPosterioriRangoHiLoBlackjack richiesta,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        _richiesta = richiesta;
        _cancellationToken = cancellationToken;
        _disponibili = Categorie
            .Select(categoria => richiesta.ComposizionePrimaDellaStoriaCompressa[categoria])
            .ToArray();
        _valoriHiLo = Categorie
            .Select(categoria => categoria.GruppoHiLo().ValoreHiLo())
            .ToArray();

        PesoTotale = CalcolaPeso(
            indice: 0,
            carteDaOsservare: richiesta.CarteStoricheCompresse,
            runningCountDaProdurre: richiesta.RunningCountStoriaCompressa);

        if (PesoTotale <= BigInteger.Zero)
        {
            throw new InvalidOperationException(
                "Il running count non e compatibile con composizione, profondita e carte visibili note.");
        }

        NumeroStati = ContaStati(
            indice: 0,
            carteDaOsservare: richiesta.CarteStoricheCompresse,
            runningCountDaProdurre: richiesta.RunningCountStoriaCompressa);
    }

    public BigInteger PesoTotale { get; }

    public BigInteger NumeroStati { get; }

    public DistribuzionePosterioriRangoHiLoBlackjack CreaDistribuzioneMarginale()
    {
        _cancellationToken.ThrowIfCancellationRequested();
        var distribuzioni = new Dictionary<CategoriaCartaBlackjack, DistribuzionePosterioreRangoBlackjack>();

        for (int indiceCategoria = 0; indiceCategoria < Categorie.Length; indiceCategoria++)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            int disponibiliCategoria = _disponibili[indiceCategoria];
            var punti = new List<PuntoPosterioreConteggioRangoBlackjack>();
            double media = 0d;
            double secondoMomento = 0d;
            int[] capacitaSenzaCategoria = (int[])_disponibili.Clone();
            capacitaSenzaCategoria[indiceCategoria] = 0;
            var sottoModello = new CalcolatorePesiCategorie(
                capacitaSenzaCategoria,
                _valoriHiLo,
                _cacheCombinazioni,
                _cancellationToken);

            for (int osservateCategoria = 0;
                 osservateCategoria <= Math.Min(disponibiliCategoria, _richiesta.CarteStoricheCompresse);
                 osservateCategoria++)
            {
                BigInteger pesoAltri = sottoModello.Calcola(
                    _richiesta.CarteStoricheCompresse - osservateCategoria,
                    _richiesta.RunningCountStoriaCompressa -
                    (_valoriHiLo[indiceCategoria] * osservateCategoria));
                BigInteger peso = CoefficienteBinomiale(
                    disponibiliCategoria,
                    osservateCategoria) * pesoAltri;

                if (peso <= BigInteger.Zero)
                {
                    continue;
                }

                int residuo = disponibiliCategoria - osservateCategoria;
                double probabilita = Rapporto(peso, PesoTotale);
                punti.Add(new PuntoPosterioreConteggioRangoBlackjack(
                    residuo,
                    peso,
                    probabilita));
                media += probabilita * residuo;
                secondoMomento += probabilita * residuo * residuo;
            }

            double varianza = Math.Max(0d, secondoMomento - (media * media));
            distribuzioni.Add(
                Categorie[indiceCategoria],
                new DistribuzionePosterioreRangoBlackjack(
                    Categorie[indiceCategoria],
                    punti.OrderBy(punto => punto.ConteggioResiduo).ToArray(),
                    media,
                    varianza));
        }

        BigInteger sottoinsiemiTotali = CoefficienteBinomiale(
            _richiesta.ComposizionePrimaDellaStoriaCompressa.TotaleCarte,
            _richiesta.CarteStoricheCompresse);

        return new DistribuzionePosterioriRangoHiLoBlackjack(
            _richiesta,
            PesoTotale,
            sottoinsiemiTotali,
            NumeroStati,
            distribuzioni);
    }

    public void Enumera(
        int massimoStati,
        Action<ComposizioneSabotBlackjack, BigInteger> visitatore)
    {
        ArgumentNullException.ThrowIfNull(visitatore);

        if (massimoStati <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoStati));
        }

        if (NumeroStati > massimoStati)
        {
            throw new BudgetPosterioriRangoHiLoSuperatoException(massimoStati, NumeroStati);
        }

        int[] osservate = new int[10];
        EnumeraRicorsivo(
            indice: 0,
            carteDaOsservare: _richiesta.CarteStoricheCompresse,
            runningCountDaProdurre: _richiesta.RunningCountStoriaCompressa,
            pesoParziale: BigInteger.One,
            osservate,
            visitatore);
    }

    public ComposizioneSabotBlackjack Campiona(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _cancellationToken.ThrowIfCancellationRequested();

        int carteDaOsservare = _richiesta.CarteStoricheCompresse;
        int runningCountDaProdurre = _richiesta.RunningCountStoriaCompressa;
        int[] osservate = new int[10];

        for (int indice = 0; indice < Categorie.Length; indice++)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            var alternative = new List<(int Quantita, BigInteger Peso)>();
            BigInteger pesoAlternative = BigInteger.Zero;
            int massimo = Math.Min(_disponibili[indice], carteDaOsservare);

            for (int quantita = 0; quantita <= massimo; quantita++)
            {
                BigInteger peso = CoefficienteBinomiale(_disponibili[indice], quantita) *
                    CalcolaPeso(
                        indice + 1,
                        carteDaOsservare - quantita,
                        runningCountDaProdurre - (_valoriHiLo[indice] * quantita));
                if (peso <= BigInteger.Zero)
                {
                    continue;
                }

                alternative.Add((quantita, peso));
                pesoAlternative += peso;
            }

            if (alternative.Count == 0 || pesoAlternative <= BigInteger.Zero)
            {
                throw new InvalidOperationException("Il campionamento posteriore non ha alternative compatibili.");
            }

            BigInteger estrazione = EstraiSotto(random, pesoAlternative);
            BigInteger cumulata = BigInteger.Zero;
            int scelta = alternative[^1].Quantita;
            foreach ((int quantita, BigInteger peso) in alternative)
            {
                cumulata += peso;
                if (estrazione < cumulata)
                {
                    scelta = quantita;
                    break;
                }
            }

            osservate[indice] = scelta;
            carteDaOsservare -= scelta;
            runningCountDaProdurre -= _valoriHiLo[indice] * scelta;
        }

        if (carteDaOsservare != 0 || runningCountDaProdurre != 0)
        {
            throw new InvalidOperationException("Il campionamento posteriore non ha chiuso i vincoli.");
        }

        return CreaResidua(osservate);
    }

    private void EnumeraRicorsivo(
        int indice,
        int carteDaOsservare,
        int runningCountDaProdurre,
        BigInteger pesoParziale,
        int[] osservate,
        Action<ComposizioneSabotBlackjack, BigInteger> visitatore)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (indice == Categorie.Length)
        {
            if (carteDaOsservare == 0 && runningCountDaProdurre == 0)
            {
                visitatore(CreaResidua(osservate), pesoParziale);
            }

            return;
        }

        int massimo = Math.Min(_disponibili[indice], carteDaOsservare);
        for (int quantita = 0; quantita <= massimo; quantita++)
        {
            int carteSuccessive = carteDaOsservare - quantita;
            int conteggioSuccessivo = runningCountDaProdurre - (_valoriHiLo[indice] * quantita);
            if (CalcolaPeso(indice + 1, carteSuccessive, conteggioSuccessivo) <= BigInteger.Zero)
            {
                continue;
            }

            osservate[indice] = quantita;
            EnumeraRicorsivo(
                indice + 1,
                carteSuccessive,
                conteggioSuccessivo,
                pesoParziale * CoefficienteBinomiale(_disponibili[indice], quantita),
                osservate,
                visitatore);
        }

        osservate[indice] = 0;
    }

    private ComposizioneSabotBlackjack CreaResidua(IReadOnlyList<int> osservate)
    {
        int[] residue = new int[10];
        for (int indice = 0; indice < residue.Length; indice++)
        {
            residue[indice] = _disponibili[indice] - osservate[indice];
        }

        return RichiestaPosterioriRangoHiLoBlackjack.CreaComposizione(residue);
    }

    private BigInteger CalcolaPeso(int indice, int carteDaOsservare, int runningCountDaProdurre)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (carteDaOsservare < 0)
        {
            return BigInteger.Zero;
        }

        if (indice == Categorie.Length)
        {
            return carteDaOsservare == 0 && runningCountDaProdurre == 0
                ? BigInteger.One
                : BigInteger.Zero;
        }

        var chiave = new ChiaveDp(indice, carteDaOsservare, runningCountDaProdurre);
        if (_cachePesi.TryGetValue(chiave, out BigInteger memorizzato))
        {
            return memorizzato;
        }

        BigInteger risultato = BigInteger.Zero;
        int massimo = Math.Min(_disponibili[indice], carteDaOsservare);
        for (int quantita = 0; quantita <= massimo; quantita++)
        {
            risultato += CoefficienteBinomiale(_disponibili[indice], quantita) *
                CalcolaPeso(
                    indice + 1,
                    carteDaOsservare - quantita,
                    runningCountDaProdurre - (_valoriHiLo[indice] * quantita));
        }

        _cachePesi[chiave] = risultato;
        return risultato;
    }

    private BigInteger ContaStati(int indice, int carteDaOsservare, int runningCountDaProdurre)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (carteDaOsservare < 0)
        {
            return BigInteger.Zero;
        }

        if (indice == Categorie.Length)
        {
            return carteDaOsservare == 0 && runningCountDaProdurre == 0
                ? BigInteger.One
                : BigInteger.Zero;
        }

        var chiave = new ChiaveDp(indice, carteDaOsservare, runningCountDaProdurre);
        if (_cacheNumeroStati.TryGetValue(chiave, out BigInteger memorizzato))
        {
            return memorizzato;
        }

        BigInteger risultato = BigInteger.Zero;
        int massimo = Math.Min(_disponibili[indice], carteDaOsservare);
        for (int quantita = 0; quantita <= massimo; quantita++)
        {
            risultato += ContaStati(
                indice + 1,
                carteDaOsservare - quantita,
                runningCountDaProdurre - (_valoriHiLo[indice] * quantita));
        }

        _cacheNumeroStati[chiave] = risultato;
        return risultato;
    }

    private BigInteger CoefficienteBinomiale(int n, int k)
    {
        if (k < 0 || k > n)
        {
            return BigInteger.Zero;
        }

        int simmetrico = Math.Min(k, n - k);
        var chiave = (n, simmetrico);
        if (_cacheCombinazioni.TryGetValue(chiave, out BigInteger valore))
        {
            return valore;
        }

        BigInteger risultato = BigInteger.One;
        for (int indice = 1; indice <= simmetrico; indice++)
        {
            risultato *= n - simmetrico + indice;
            risultato /= indice;
        }

        _cacheCombinazioni[chiave] = risultato;
        return risultato;
    }

    private static BigInteger EstraiSotto(Random random, BigInteger limiteEsclusivo)
    {
        if (limiteEsclusivo <= BigInteger.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(limiteEsclusivo));
        }

        if (limiteEsclusivo == BigInteger.One)
        {
            return BigInteger.Zero;
        }

        BigInteger massimoInclusivo = limiteEsclusivo - BigInteger.One;
        byte[] riferimento = massimoInclusivo.ToByteArray(isUnsigned: true, isBigEndian: false);
        byte[] bytes = new byte[riferimento.Length];
        byte bytePiuSignificativo = riferimento[^1];
        int bitUtili = 8;
        while (bitUtili > 1 && (bytePiuSignificativo & (1 << (bitUtili - 1))) == 0)
        {
            bitUtili--;
        }

        byte maschera = (byte)((1 << bitUtili) - 1);
        BigInteger valore;
        do
        {
            random.NextBytes(bytes);
            bytes[^1] &= maschera;
            valore = new BigInteger(bytes, isUnsigned: true, isBigEndian: false);
        }
        while (valore >= limiteEsclusivo);

        return valore;
    }

    private static double Rapporto(BigInteger numeratore, BigInteger denominatore) =>
        (double)numeratore / (double)denominatore;

    private readonly record struct ChiaveDp(
        int Indice,
        int CarteDaOsservare,
        int RunningCountDaProdurre);

    private sealed class CalcolatorePesiCategorie
    {
        private readonly int[] _capacita;
        private readonly int[] _valori;
        private readonly IDictionary<(int N, int K), BigInteger> _combinazioni;
        private readonly Dictionary<ChiaveDp, BigInteger> _cache = [];
        private readonly CancellationToken _cancellationToken;

        public CalcolatorePesiCategorie(
            int[] capacita,
            int[] valori,
            IDictionary<(int N, int K), BigInteger> combinazioni,
            CancellationToken cancellationToken)
        {
            _capacita = capacita;
            _valori = valori;
            _combinazioni = combinazioni;
            _cancellationToken = cancellationToken;
        }

        public BigInteger Calcola(int carteDaOsservare, int runningCountDaProdurre) =>
            Calcola(0, carteDaOsservare, runningCountDaProdurre);

        private BigInteger Calcola(int indice, int carteDaOsservare, int runningCountDaProdurre)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (carteDaOsservare < 0)
            {
                return BigInteger.Zero;
            }

            if (indice == _capacita.Length)
            {
                return carteDaOsservare == 0 && runningCountDaProdurre == 0
                    ? BigInteger.One
                    : BigInteger.Zero;
            }

            var chiave = new ChiaveDp(indice, carteDaOsservare, runningCountDaProdurre);
            if (_cache.TryGetValue(chiave, out BigInteger memorizzato))
            {
                return memorizzato;
            }

            BigInteger risultato = BigInteger.Zero;
            int massimo = Math.Min(_capacita[indice], carteDaOsservare);
            for (int quantita = 0; quantita <= massimo; quantita++)
            {
                risultato += CoefficienteBinomiale(_capacita[indice], quantita) *
                    Calcola(
                        indice + 1,
                        carteDaOsservare - quantita,
                        runningCountDaProdurre - (_valori[indice] * quantita));
            }

            _cache[chiave] = risultato;
            return risultato;
        }

        private BigInteger CoefficienteBinomiale(int n, int k)
        {
            if (k < 0 || k > n)
            {
                return BigInteger.Zero;
            }

            int simmetrico = Math.Min(k, n - k);
            var chiave = (n, simmetrico);
            if (_combinazioni.TryGetValue(chiave, out BigInteger valore))
            {
                return valore;
            }

            BigInteger risultato = BigInteger.One;
            for (int indice = 1; indice <= simmetrico; indice++)
            {
                risultato *= n - simmetrico + indice;
                risultato /= indice;
            }

            _combinazioni[chiave] = risultato;
            return risultato;
        }
    }
}

public sealed class BudgetPosterioriRangoHiLoSuperatoException : InvalidOperationException
{
    internal BudgetPosterioriRangoHiLoSuperatoException(int limite, BigInteger statiRichiesti)
        : base($"Budget delle composizioni posteriori superato: limite={limite}, stati richiesti={statiRichiesti}.")
    {
        Limite = limite;
        StatiRichiesti = statiRichiesti;
    }

    public int Limite { get; }

    public BigInteger StatiRichiesti { get; }
}
