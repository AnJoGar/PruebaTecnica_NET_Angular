using Auth.Microservice.DTO;
using Auth.Microservice.Modelos;
using Auth.Microservice.Repositorios;
using Auth.Microservice.Repositorios.Contrato ;
using Auth.Microservice.Repositorios.Interfaces;
using AutoMapper;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using static Auth.Microservice.Repositorios.Implementacion.MenuRepository;



namespace Auth.Microservice.Repositorios.Implementacion
{
    public class MenuRepository : IMenuRepository
    {
        private readonly IGenericRepository<Usuario> _UsuarioRepositorio;
        private readonly IGenericRepository<MenuRol> _MenuRolRepositorio;
        private readonly IGenericRepository<Menu> _MenuRepositorio;
        private readonly IMapper _mapper;
        public MenuRepository(IGenericRepository<Usuario> usuarioRepositorio, IGenericRepository<MenuRol> menuRolRepositorio, IGenericRepository<Menu> menuRepositorio, IMapper mapper)
        {
            _UsuarioRepositorio = usuarioRepositorio;
            _MenuRolRepositorio = menuRolRepositorio;
            _MenuRepositorio = menuRepositorio;
            _mapper = mapper;
        }
        public async Task<List<MenuDTO>> listaMenus(int usuarioId)
        {
            // 1. Obtenemos las fuentes como IQueryable SIN el await aquí mismo
            // Suponiendo que Consultar() devuelve IQueryable<T>
            var tbUsuario = await _UsuarioRepositorio.Consultar(u => u.Id == usuarioId);
            var tbMenuRol = await _MenuRolRepositorio.Consultar();
            var tbMenu = await _MenuRepositorio.Consultar();

            try
            {
                // 2. Realizamos la unión
                var tbResultado = (from u in tbUsuario
                                   join mr in tbMenuRol on u.RolId equals mr.RolId
                                   join m in tbMenu on mr.MenuId equals m.Id
                                   select m).ToList(); // Ejecutamos la lista aquí

                // 3. Mapeamos
                return _mapper.Map<List<MenuDTO>>(tbResultado);
            }
            catch
            {
                throw;
            }
        }
    }
}


