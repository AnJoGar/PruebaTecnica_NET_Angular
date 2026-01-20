namespace Business.Microservice.DTO
{
    public class DetallePedidoDTO
    {
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public string Producto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}
