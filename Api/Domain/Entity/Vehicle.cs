using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrotaApi.Domain.Entity
{
    public class Vehicle
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Model { get; set; } = string.Empty;

        [Required]
        public int YearFabrication { get; set; }

        // Placa normalizada (maiúsculas, sem hífen), única no banco.
        [Required]
        [MaxLength(7)]
        public string Placa { get; set; } = string.Empty;

        // Colunas de busca normalizadas (sem acento/caixa), mantidas em sincronia
        // por AtualizarDados — é o que permite buscar igual no PostgreSQL e no InMemory.
        [Required]
        [MaxLength(150)]
        public string NomeBusca { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string ModeloBusca { get; set; } = string.Empty;

        public void AtualizarDados(string nome, string modelo, int anoFabricacao, string placa)
        {
            Name = nome.Trim();
            Model = modelo.Trim();
            YearFabrication = anoFabricacao;
            Placa = Domain.Placa.Normalizar(placa);
            NomeBusca = TextoNormalizado.Normalizar(Name);
            ModeloBusca = TextoNormalizado.Normalizar(Model);
        }
    }
}
