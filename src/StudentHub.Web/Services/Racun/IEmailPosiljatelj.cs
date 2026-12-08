namespace StudentHub.Web.Services.Racun;

/// <summary>Jedna poruka za slanje. Tekst je obican (bez HTML-a).</summary>
public record PorukaEmaila(string Primatelj, string Predmet, string Tijelo);

/// <summary>Slanje nije uspjelo. Jedina iznimka koju pozivatelj mora znati uhvatiti, bez obzira na implementaciju.</summary>
public class EmailNijePoslanException : Exception
{
    public EmailNijePoslanException(string poruka, Exception? uzrok = null) : base(poruka, uzrok) { }
}

/// <summary>
/// Slanje e-maila. Ugovor koji vrijedi za SVE implementacije (LSP): uspjeh znaci da je poruka predana
/// dalje, a svaki neuspjeh se prijavljuje iznimkom <see cref="EmailNijePoslanException"/>, nikad nekom drugom.
/// Zato se SMTP i zapis u log mogu zamijeniti bez ikakve izmjene u servisu koji ih koristi.
/// </summary>
public interface IEmailPosiljatelj
{
    Task PosaljiAsync(PorukaEmaila poruka);
}
