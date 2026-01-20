using AutoMapper;
using BCrypt.Net;
using Auth.Microservice.DTO;
using Auth.Microservice.Modelos;
using Auth.Microservice.Repositorios;
using Auth.Microservice.Repositorios.Contrato;
using Auth.Microservice.Repositorios.Interfaces;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;


namespace GestionIntApi.Repositorios.Implementacion
{
    public class RolRepository: IRolRepository
    {

        private readonly IGenericRepository<Rol> _RolRepositorio;
        private readonly IMapper _mapper;

        public RolRepository(IGenericRepository<Rol> rolRepositorio, IMapper mapper)
        {
            _RolRepositorio = rolRepositorio;
            _mapper = mapper;
        }

        public async Task<List<RolDTO>> listaRoles()
        {
            try
            {
                var listaRoles = await _RolRepositorio.Consultar();
                return _mapper.Map<List<RolDTO>>(listaRoles.ToList());
            }
            catch
            {
                throw;
            }
        }
    }
}
