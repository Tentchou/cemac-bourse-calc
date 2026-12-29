using CemacBourseCalc.Application.Apercus.Common;

namespace CemacBourseCalc.Application.Apercus.Interfaces;

/// <summary>Dessine l'image d'un aperçu (1200 × 630, JPG).</summary>
public interface IDessinApercu
{
    /// <param name="photo">La photo de l'annonce, posée entière à droite ; null ou illisible : le paysage seul.</param>
    byte[] Dessiner(ImageApercu image, byte[]? photo);
}
