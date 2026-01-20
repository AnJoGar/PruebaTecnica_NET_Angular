using Business.Microservice.DTO;

namespace Business.Microservice.Respositorios.Interfaces
{
    public interface IPedidoService
    {
        Task<List<PedidoDTO>> ListarPedidos();
        Task<List<PedidoDTO>> ListarPedidosPorFiltro(PedidoFiltroDTO filtro);
        Task<PedidoDTO> ObtenerPorId(int id);
        Task<PedidoDTO> CrearPedido(PedidoCreateUpdateDTO modelo);
        Task<bool> EditarPedido(PedidoCreateUpdateDTO modelo);
        Task<bool> EliminarPedido(int id);
        Task<bool> CambiarEstado(int id, string nuevoEstado);
        Task<string> GenerarNumeroOrden();
    }
}
