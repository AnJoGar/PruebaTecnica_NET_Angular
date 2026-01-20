namespace Business.Microservice.DTO
{
    public class PedidoDTO
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNombre { get; set; }
        public string NumeroOrden { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; }
        public string Descripcion { get; set; }
        public DateTime FechaPedido { get; set; }
        public DateTime? FechaCompletado { get; set; }
        public string FechaPedidoStr { get; set; }
        public List<DetallePedidoDTO> Detalles { get; set; }
    }
}
