using System.ComponentModel.DataAnnotations;

namespace Business.Microservice.Modelos
{
    public class Cliente
    {


        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string NombreCompleto { get; set; }

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Correo { get; set; }

        [Required]
        [StringLength(20)]
        public string Telefono { get; set; }

        [StringLength(200)]
        public string Direccion { get; set; }

        [StringLength(20)]
        public string Documento { get; set; } // DNI, Cédula, etc.

        public bool EsActivo { get; set; } = true;

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

        // Relación con Pedidos
        public virtual ICollection<Pedido> Pedidos { get; set; }



    }
}
