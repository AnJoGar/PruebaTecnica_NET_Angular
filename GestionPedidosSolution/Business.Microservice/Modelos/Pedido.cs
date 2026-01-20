using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Business.Microservice.Modelos
{
    public class Pedido
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ClienteId { get; set; }

        [ForeignKey("ClienteId")]
        public virtual Cliente Cliente { get; set; }

        [Required]
        [StringLength(50)]
        public string NumeroOrden { get; set; } // Ej: ORD-2024-0001

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        [Required]
        [StringLength(50)]
        public string Estado { get; set; } = "Pendiente"; // Pendiente, Completado, Cancelado

        [StringLength(500)]
        public string Descripcion { get; set; }

        public DateTime FechaPedido { get; set; } = DateTime.UtcNow;

        public DateTime? FechaCompletado { get; set; }

        // Relación con Detalles del Pedido
        public virtual ICollection<DetallePedido> Detalles { get; set; }
    }
}
