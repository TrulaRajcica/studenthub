namespace StudentHub.Web.Models;

public enum UlogaKorisnika { Student, Administrator }
public enum StatusProjekta { UIzradi, Zavrsen, Arhiviran }
public enum StatusOglasa   { Otvoren, Zatvoren }
public enum StatusPonude   { NaCekanju, Prihvacena, Odbijena, Povucena }

/// <summary>Tko smije vidjeti dio profila (TIM4-138). Redoslijed je od najotvorenije prema najzatvorenijoj.</summary>
public enum RazinaVidljivosti { Javno, SamoPrijavljeni, SamoSuradnici, Privatno }
