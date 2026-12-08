using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace StudentHub.Web.Services.Racun;

/// <summary>Salje e-mail preko SMTP poslužitelja iz <see cref="SmtpOpcije"/>.</summary>
public class SmtpEmailPosiljatelj : IEmailPosiljatelj
{
    private readonly SmtpOpcije _opcije;

    public SmtpEmailPosiljatelj(IOptions<SmtpOpcije> opcije) => _opcije = opcije.Value;

    public async Task PosaljiAsync(PorukaEmaila poruka)
    {
        try
        {
            var posiljatelj = _opcije.Posiljatelj ?? _opcije.Korisnik
                ?? throw new InvalidOperationException("SMTP: nije zadana adresa pošiljatelja.");

            using var mail = new MailMessage(
                new MailAddress(posiljatelj, "StudentHub"),
                new MailAddress(poruka.Primatelj))
            {
                Subject = poruka.Predmet,
                Body = poruka.Tijelo,
                IsBodyHtml = false
            };

            using var klijent = new SmtpClient(_opcije.Host, _opcije.Port)
            {
                EnableSsl = _opcije.KoristiSsl,
                Timeout = 15_000
            };
            if (!string.IsNullOrEmpty(_opcije.Korisnik))
                klijent.Credentials = new NetworkCredential(_opcije.Korisnik, _opcije.Lozinka);

            await klijent.SendMailAsync(mail);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sve sto pode po zlu (veza, prijava, neispravna adresa, postavke) pozivatelj vidi kao jedan isti ugovor.
            throw new EmailNijePoslanException("Slanje e-maila nije uspjelo.", ex);
        }
    }
}
