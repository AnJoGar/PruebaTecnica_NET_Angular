namespace Business.Microservice.DTO
{
    public class PedidoFiltroDTO
    {
        public int? ClienteId { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string BusquedaTexto { get; set; } // Para buscar por número de orden
    }
}
