using System.Text;

namespace CemacBourseCalc.Api.Securite;

/// <summary>Saisie au clavier des commandes du serveur : texte simple, ou masqué pour un mot de passe.</summary>
public static class SaisieConsole
{
    public static string Demander(string invite)
    {
        Console.Write(invite);
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    public static string DemanderMasque(string invite)
    {
        Console.Write(invite);
        var saisie = new StringBuilder();
        while (true)
        {
            var touche = Console.ReadKey(intercept: true);
            if (touche.Key == ConsoleKey.Enter) break;
            if (touche.Key == ConsoleKey.Backspace)
            {
                if (saisie.Length > 0) saisie.Length--;
                continue;
            }
            if (!char.IsControl(touche.KeyChar)) saisie.Append(touche.KeyChar);
        }
        Console.WriteLine();
        return saisie.ToString();
    }
}
