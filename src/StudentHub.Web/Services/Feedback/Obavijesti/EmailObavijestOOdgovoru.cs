using StudentHub.Web.Services.Racun;

namespace StudentHub.Web.Services.Feedback.Obavijesti;

/// <summary>
/// Obavijest e-mailom. Slanje prepusta IEmailPosiljatelj (TIM4-188), pa ne zna radi li se
/// o SMTP-u ili o zapisu u log - to se odlucuje u Program.cs (DIP).
///
/// Iznimku pri slanju hvata i zapisuje: odgovor je u tom trenutku vec spremljen i ne smije
/// nestati zato sto mail server nije dostupan. Time ispunjava ugovor IObavijestOOdgovoru.
/// </summary>
public class EmailObavijestOOdgovoru : IObavijestOOdgovoru
{
    private readonly IEmailPosiljatelj _posiljatelj;
    private readonly ILogger<EmailObavijestOOdgovoru> _log;

    public EmailObavijestOOdgovoru(IEmailPosiljatelj posiljatelj, ILogger<EmailObavijestOOdgovoru> log)
    {
        _posiljatelj = posiljatelj;
        _log = log;
    }

    public async Task ObavijestiAsync(ObavijestOOdgovoru o)
    {
        var tijelo =
            $"""
             Bok {o.PrimateljIme},

             Stigao je odgovor na tvoj komentar na projektu "{o.NazivProjekta}".
             Autor odgovora: {o.AutorOdgovoraIme}

             Odgovor glasi:

             {o.TekstOdgovora}

             Cijelu raspravu vidiš na stranici projekta: /Projekti/Detalji/{o.ProjektId}
             """;

        try
        {
            await _posiljatelj.PosaljiAsync(new PorukaEmaila(
                o.PrimateljEmail,
                $"Novi odgovor na tvoj komentar – {o.NazivProjekta}",
                tijelo));
        }
        catch (EmailNijePoslanException ex)
        {
            // Odgovor je spremljen; neuspjela obavijest se biljezi, ali ne rusi operaciju.
            _log.LogWarning(ex, "Obavijest o odgovoru nije poslana primatelju {Primatelj}.", o.PrimateljEmail);
        }
    }
}
