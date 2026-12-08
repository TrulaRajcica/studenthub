namespace StudentHub.Web.Services.Feedback.Obavijesti;

/// <summary>Podaci koje obavijest treba, neovisni o kanalu kojim se salje.</summary>
public record ObavijestOOdgovoru(
    string PrimateljEmail,
    string PrimateljIme,
    string AutorOdgovoraIme,
    string NazivProjekta,
    int ProjektId,
    string TekstOdgovora);

/// <summary>
/// Kriterij prihvacanja TIM4-46: autor feedbacka dobiva obavijest o odgovoru.
///
/// Sucelje namjerno ne govori KAKO se obavjestava. Danas je to e-mail, sutra moze biti
/// obavijest u aplikaciji - tada se dodaje nova klasa i mijenja jedan redak u Program.cs,
/// a servis koji objavljuje odgovore se ne dira (OCP, DIP).
///
/// Ugovor koji vrijedi za sve implementacije (LSP): metoda nikad ne baca iznimku.
/// Neuspjela obavijest ne smije srusiti objavu odgovora, jer je odgovor vec spremljen.
/// </summary>
public interface IObavijestOOdgovoru
{
    Task ObavijestiAsync(ObavijestOOdgovoru obavijest);
}
