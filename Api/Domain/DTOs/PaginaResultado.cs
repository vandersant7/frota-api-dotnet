namespace FrotaApi.Domain.DTOs
{
    // Resposta paginada padrão: itens da página + total para montar a navegação.
    public record PaginaResultado<T>
    {
        public required IReadOnlyList<T> Itens { get; init; }
        public int Pagina { get; init; }
        public int TamanhoPagina { get; init; }
        public int Total { get; init; }
    }
}
