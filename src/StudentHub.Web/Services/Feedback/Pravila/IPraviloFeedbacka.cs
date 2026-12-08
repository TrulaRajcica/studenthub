using StudentHub.Web.Data;

namespace StudentHub.Web.Services.Feedback.Pravila;

/// <summary>
/// Jedno poslovno pravilo pri objavi novog feedbacka.
///
/// Novo pravilo dodaje se kao nova klasa i jedan redak u Program.cs - servis koji objavljuje
/// feedback pritom se ne mijenja (OCP). Sva pravila su medusobno zamjenjiva: servis ih zove
/// kroz ovo sucelje i ne zna koje je koje (LSP).
/// </summary>
public interface IPraviloFeedbacka
{
    /// <summary>Vraca poruku o gresci, ili null ako je pravilo ispunjeno.</summary>
    Task<string?> ProvjeriAsync(NoviFeedback podaci, int autorId, StudentHubDbContext db);
}
