namespace Business.Microservice.DTO
{
    public class EstadisticaPorMesDTO
    {
        public int Mes { get; set; }
        public int Anio { get; set; }
        public string NombreMes { get; set; }
        public int CantidadPedidos { get; set; }
        public decimal MontoTotal { get; set; }
    }
}
