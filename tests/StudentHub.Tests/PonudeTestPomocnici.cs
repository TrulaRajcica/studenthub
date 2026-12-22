using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

namespace StudentHub.Tests;

/// <summary>
/// Kanal koji nista ne salje nego pamti poruke - ili namjerno pukne, kad testiramo neuspjeh.
/// Postoji samo zato sto obavjestavac ovisi o sucelju IKanalObavijesti, a ne o e-mailu (DIP).
/// </summary>
internal sealed class SnimacKanala : IKanalObavijesti
{
    private readonly List<PorukaKanala> _poslano;
    private readonly bool _baciGresku;

    public SnimacKanala(List<PorukaKanala> poslano, bool baciGresku)
    {
        _poslano = poslano;
        _baciGresku = baciGresku;
    }

    public Task PosaljiAsync(PorukaKanala poruka)
    {
        if (_baciGresku) throw new InvalidOperationException("Kanal namjerno ne radi.");

        _poslano.Add(poruka);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Treci podrazred obavjestavaca, napisan samo za test. Vazan je sam po sebi:
/// da Factory Method nije tu, novi kanal u testu trazio bi izmjenu ObavjestavacVlasnika.
/// </summary>
internal sealed class SnimacObavijesti : ObavjestavacVlasnika
{
    public SnimacObavijesti() : base(NullLogger.Instance) { }

    /// <summary>Poruke koje su stvarno otisle kanalom, vec sastavljene u nadrazredu.</summary>
    public List<PorukaKanala> Poslano { get; } = new();

    /// <summary>Koliko je puta nadrazred zatrazio kanal od tvornicke metode.</summary>
    public int BrojStvorenihKanala { get; private set; }

    public bool KanalBacaGresku { get; set; }

    protected override IKanalObavijesti KreirajKanal()
    {
        BrojStvorenihKanala++;
        return new SnimacKanala(Poslano, KanalBacaGresku);
    }
}

/// <summary>
/// Dnevnik koji nista ne ispisuje nego pamti formatirane zapise (TIM4-206).
/// Rucno pisan jer se ILogger mockira tesko: prava metoda je genericki Log, a LogInformation
/// je prosirenje nad njom, pa bi provjera kroz Moq bila nečitljiva.
/// </summary>
internal sealed class SnimacDnevnika<T> : ILogger<T>
{
    public List<string> Zapisi { get; } = new();

    public IDisposable? BeginScope<TState>(TState stanje) where TState : notnull => null;

    public bool IsEnabled(LogLevel razina) => true;

    public void Log<TState>(LogLevel razina, EventId id, TState stanje, Exception? greska,
                            Func<TState, Exception?, string> formatiraj) =>
        Zapisi.Add(formatiraj(stanje, greska));
}
