namespace CemacBourseCalc.Application.Administration.Common;

/// <summary>
/// Hors requête HTTP (tâche programmée), le compte au nom duquel les écritures sont faites et journalisées.
/// Posé par la tâche au début de sa portée ; lu par IAdministrateurCourant quand personne n'est connecté.
/// </summary>
public sealed class AuteurSysteme
{
    public Guid? Id { get; set; }
}
