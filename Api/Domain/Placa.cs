using System.Text.RegularExpressions;

namespace FrotaApi.Domain
{
    // Placa brasileira nos formatos antigo (ABC1234) e Mercosul (ABC1D23),
    // sempre normalizada: maiúsculas, sem hífen nem espaços.
    public static partial class Placa
    {
        [GeneratedRegex("^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$")]
        private static partial Regex FormatoValido();

        public static string Normalizar(string? placa)
        {
            if (string.IsNullOrWhiteSpace(placa))
                return string.Empty;
            return new string(placa.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        }

        public static bool EhValida(string? placa) =>
            FormatoValido().IsMatch(Normalizar(placa));
    }
}
