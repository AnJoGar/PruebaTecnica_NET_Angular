using Business.Microservice.DTO;

namespace Business.Microservice.Respositorios.Interfaces
{
    public interface IClienteService
    {
        Task<List<ClienteDTO>> ListarClientes();
        Task<ClienteDTO> ObtenerPorId(int id);
        Task<ClienteDTO> CrearCliente(ClienteCreateUpdateDTO modelo);
        Task<bool> EditarCliente(ClienteCreateUpdateDTO modelo);
        Task<bool> EliminarCliente(int id);
        Task<bool> ExisteCorreo(string correo);
        Task<bool> ExisteDocumento(string documento);
    }
}
