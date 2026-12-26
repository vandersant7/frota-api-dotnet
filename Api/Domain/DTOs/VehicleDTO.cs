namespace FrotaApi.Domain.DTOs
{
    // Entrada de criação/edição de veículo (contrato pt-BR).
    public record VehicleDTO
    {
        public string? Nome { get; set; }
        public string? Modelo { get; set; }
        public int AnoFabricacao { get; set; }
        public string? Placa { get; set; }
    }

    // Saída: nunca devolvemos a entidade EF diretamente.
    public record VeiculoDTO
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int AnoFabricacao { get; set; }
        public string Placa { get; set; } = string.Empty;
    }
}
