using Business.Microservice.DTO;

namespace Business.Microservice.Respositorios.Interfaces
{
    public interface IEstadisticasService
    {
        Task<EstadisticasDTO> ObtenerEstadisticas();
        Task<List<EstadisticaPorDiaDTO>> ObtenerVentasPorDia(int dias = 30);
        Task<List<EstadisticaPorMesDTO>> ObtenerVentasPorMes(int meses = 12);
    }
}
