using FluentValidation.Results;

namespace FrotaApi.Endpoints
{
    // Respostas de erro consistentes em ProblemDetails (RFC 9457), em pt-BR.
    public static class Problemas
    {
        public static IResult Validacao(ValidationResult resultado)
        {
            var erros = resultado.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            return Results.ValidationProblem(erros, title: "Dados inválidos.");
        }

        public static IResult PaginacaoInvalida() =>
            Results.Problem(
                detail: "Página deve ser maior ou igual a 1 e tamanho da página entre 1 e 50.",
                title: "Paginação inválida.",
                statusCode: StatusCodes.Status400BadRequest);

        public static IResult Conflito(string detalhe) =>
            Results.Problem(detail: detalhe, title: "Conflito.", statusCode: StatusCodes.Status409Conflict);

        public static IResult NaoEncontrado(string detalhe) =>
            Results.Problem(detail: detalhe, title: "Não encontrado.", statusCode: StatusCodes.Status404NotFound);

        public static IResult CredenciaisInvalidas() =>
            Results.Problem(
                detail: "E-mail ou senha inválidos.",
                title: "Não autorizado.",
                statusCode: StatusCodes.Status401Unauthorized);

        public static bool PaginacaoValida(int pagina, int tamanhoPagina) =>
            pagina >= 1 && tamanhoPagina is >= 1 and <= 50;
    }
}
