using Auth.Microservice.DTO;

namespace Auth.Microservice.Repositorios.Interfaces
{
    public interface IRolRepository
    {
        Task<List<RolDTO>> listaRoles();



    }
}
