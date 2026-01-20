namespace Business.Microservice.DTO
{
    public class EstadisticaPorDiaDTO
    {

        public DateTime Fecha { get; set; }
        public int CantidadPedidos { get; set; }
        public decimal MontoTotal { get; set; }
    }
}
