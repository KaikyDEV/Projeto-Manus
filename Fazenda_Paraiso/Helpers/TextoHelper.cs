using System.Globalization;
using System.Text;

namespace Fazenda_Paraiso.Helpers;

public static class TextoHelper
{
    public static string Normalizar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "";

        var normalized = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var c in normalized)
        {
            if (Char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString().ToLower().Trim();
    }
}
