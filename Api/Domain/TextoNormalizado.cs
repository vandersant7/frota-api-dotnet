using System.Globalization;
using System.Text;

namespace FrotaApi.Domain
{
    // Normalização para busca sem diferenciar acento nem caixa: o texto gravado
    // nas colunas de busca e o termo pesquisado passam pela mesma função, então
    // a comparação funciona igual no PostgreSQL e nos testes com EF InMemory
    // (sem depender de extensão unaccent nem de collation do banco).
    public static class TextoNormalizado
    {
        public static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposto.Length);
            foreach (var c in decomposto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
    }
}
