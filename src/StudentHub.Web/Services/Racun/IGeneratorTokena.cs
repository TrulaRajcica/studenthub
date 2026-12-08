namespace StudentHub.Web.Services.Racun;

/// <summary>
/// Jednokratni tokeni za poveznice (obnova lozinke). Iza sucelja da servis ne zna kako se token stvara
/// ni kako se sazima, a testovi mogu ubaciti predvidljiv generator (DIP).
/// </summary>
public interface IGeneratorTokena
{
    /// <summary>Novi nasumican token, siguran za upotrebu u URL-u.</summary>
    string NoviToken();

    /// <summary>
    /// Sazetak tokena koji se sprema u bazu. U bazi nikad ne cuvamo sam token: tko procita bazu
    /// ne moze iz sazetka sastaviti valjanu poveznicu.
    /// </summary>
    string Sazmi(string token);
}
