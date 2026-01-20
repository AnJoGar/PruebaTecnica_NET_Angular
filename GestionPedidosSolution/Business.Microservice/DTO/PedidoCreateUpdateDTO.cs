namespace Business.Microservice.DTO
{
    public class PedidoCreateUpdateDTO
    {

        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string NumeroOrden { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; }
        public string Descripcion { get; set; }
        public List<DetallePedidoCreateDTO> Detalles { get; set; }
    }
}
