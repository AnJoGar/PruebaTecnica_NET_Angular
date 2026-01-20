namespace Business.Microservice.DTO
{
    public class EstadisticasDTO
    {
        public int TotalPedidos { get; set; }
        public int PedidosPendientes { get; set; }
        public int PedidosCompletados { get; set; }
        public int PedidosCancelados { get; set; }
        public int ClientesActivos { get; set; }
        public decimal MontoTotalVentas { get; set; }
        public List<EstadisticaPorDiaDTO> VentasPorDia { get; set; }
        public List<EstadisticaPorMesDTO> VentasPorMes { get; set; }
    }
}
