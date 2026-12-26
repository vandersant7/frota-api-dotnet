using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FrotaApi.Domain.DTOs.Enuns;

namespace FrotaApi.Domain.DTOs
{
    public record AdministratorCreateDTO
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
        
        public Profile? Profile { get; set; }
    }
}