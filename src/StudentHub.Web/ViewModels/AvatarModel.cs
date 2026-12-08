namespace StudentHub.Web.ViewModels;

/// <summary>Sto partial _Avatar treba: sliku (ako postoji), inicijale kao zamjenu i velicinu u pikselima.</summary>
public record AvatarModel(string? Url, string Inicijali, int Velicina);
