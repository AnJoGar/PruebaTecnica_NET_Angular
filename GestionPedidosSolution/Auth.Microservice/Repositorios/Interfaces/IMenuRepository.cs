
using Auth.Microservice.DTO;
namespace Auth.Microservice.Repositorios.Interfaces
{
    public interface IMenuRepository
    {

        Task<List<MenuDTO>> listaMenus(int usuarioId);




    }
}
