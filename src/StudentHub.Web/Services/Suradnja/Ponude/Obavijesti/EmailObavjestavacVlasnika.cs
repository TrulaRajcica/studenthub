using StudentHub.Web.Services.Racun;

namespace StudentHub.Web.Services.Suradnja.Ponude.Obavijesti;

/// <summary>
/// Podrazred koji bira e-mail. Sam ne salje nista: posao prepusta kanalu koji stvori,
/// a to je adapter nad postojecim posiljateljem e-maila.
/// </summary>
public class EmailObavjestavacVlasnika : ObavjestavacVlasnika
{
    private readonly IEmailPosiljatelj _posiljatelj;

    public EmailObavjestavacVlasnika(IEmailPosiljatelj posiljatelj,
                                     ILogger<EmailObavjestavacVlasnika> log) : base(log) =>
        _posiljatelj = posiljatelj;

    protected override IKanalObavijesti KreirajKanal() => new EmailKanalAdapter(_posiljatelj);
}
