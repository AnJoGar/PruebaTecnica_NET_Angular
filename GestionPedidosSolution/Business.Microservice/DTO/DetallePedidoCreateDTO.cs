namespace Business.Microservice.DTO
{
    public class DetallePedidoCreateDTO
    {
        public string Producto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }
}
