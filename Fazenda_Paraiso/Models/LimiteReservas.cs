using Fazenda_Paraiso.Helpers;

namespace Fazenda_Paraiso.Models;

public static class LimiteReservas
{
    public static int GetLimite(string tipo, string experiencia)
    {
        var tipoNorm = TextoHelper.Normalizar(tipo);
        var expNorm = TextoHelper.Normalizar(experiencia);

        // -------------------------
        // CAFÉ
        // -------------------------
        if (tipoNorm == TextoHelper.Normalizar("Café"))
        {
            if (expNorm == TextoHelper.Normalizar("sistema de buffet livre"))
                return 160;
        }   

        // -------------------------
        // ALMOÇO
        // -------------------------
        if (tipoNorm == TextoHelper.Normalizar("Almoço"))
        {
            if (expNorm == TextoHelper.Normalizar("buffet livre Fogao à Lenha"))
                return 220;

            if (expNorm == TextoHelper.Normalizar("a lá carte espaço Deck da Villa"))
                return 80;
        }

        // -------------------------
        // CAFÉ + ALMOÇO
        // -------------------------
        if (tipoNorm == TextoHelper.Normalizar("Café e Almoço"))
        {
            if (expNorm == TextoHelper.Normalizar("sistema de buffet livre e buffet livre Fogao à Lenha"))
                return 160;

            if (expNorm == TextoHelper.Normalizar("sistema de buffet livre e a lá carte espaço Deck da Villa"))
                return 80;
        }

        return 0;
    }
}
