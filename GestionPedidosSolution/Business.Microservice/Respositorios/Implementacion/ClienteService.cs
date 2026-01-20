

using Business.Microservice.Repositorios.Contrato;
using AutoMapper;
//using Business.Microservice.Data;
using Business.Microservice.DTO;
using Microsoft.EntityFrameworkCore;
using Business.Microservice.Modelos;
using Business.Microservice.Respositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Business.Microservice.Repositorios.Contrato;


namespace Business.Microservice.Respositorios.Implementacion
{
    public class ClienteService : IClienteService
    {
        private readonly IGenericRepository<Cliente> _clienteRepo;
        private readonly BusinessDBcontext _context;
        private readonly IMapper _mapper;
        public ClienteService(
           IGenericRepository<Cliente> clienteRepo,
           BusinessDBcontext context,
           IMapper mapper)
        {
            _clienteRepo = clienteRepo;
            _context = context;
            _mapper = mapper;
        }


        /// <summary>
        /// Lista todos los clientes con el total de pedidos
        /// </summary>
        public async Task<List<ClienteDTO>> ListarClientes()
        {
            try
            {
                var queryClientes = await _clienteRepo.Consultar();
                var clientes = queryClientes
                    .Include(c => c.Pedidos)
                    .ToList();

                var clientesDTO = _mapper.Map<List<ClienteDTO>>(clientes);

                // Calcular total de pedidos para cada cliente
                foreach (var clienteDTO in clientesDTO)
                {
                    var cliente = clientes.FirstOrDefault(c => c.Id == clienteDTO.Id);
                    clienteDTO.TotalPedidos = cliente?.Pedidos?.Count ?? 0;
                }

                return clientesDTO;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Obtiene un cliente por su ID
        /// </summary>
        public async Task<ClienteDTO> ObtenerPorId(int id)
        {
            try
            {
       

                var consulta = await _clienteRepo.Consultar(c => c.Id == id);

                // 2. Ahora que ya no es un Task, podemos usar Include
                var cliente = await consulta
                    .Include(c => c.Pedidos)
                    .FirstOrDefaultAsync();// Requiere: using Microsoft.EntityFrameworkCore;

                if (cliente == null)
                    throw new TaskCanceledException("Cliente no encontrado");

                var clienteDTO = _mapper.Map<ClienteDTO>(cliente);
                clienteDTO.TotalPedidos = cliente.Pedidos?.Count ?? 0;

                return clienteDTO;
            }
            catch (Exception) { throw; }
        }
        /// <summary>
        /// Crea un nuevo cliente
        /// </summary>
        public async Task<ClienteDTO> CrearCliente(ClienteCreateUpdateDTO modelo)
        {
            try
            {
                // Validar que el correo no exista
                if (await ExisteCorreo(modelo.Correo))
                    throw new TaskCanceledException("El correo electrónico ya está registrado");

                // Validar que el documento no exista (si se proporciona)
                if (!string.IsNullOrWhiteSpace(modelo.Documento) && await ExisteDocumento(modelo.Documento))
                    throw new TaskCanceledException("El documento ya está registrado");

                var cliente = _mapper.Map<Cliente>(modelo);
                cliente.FechaRegistro = DateTime.UtcNow;

                var clienteCreado = await _clienteRepo.Crear(cliente);

                if (clienteCreado.Id == 0)
                    throw new TaskCanceledException("No se pudo crear el cliente");

                return _mapper.Map<ClienteDTO>(clienteCreado);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Edita un cliente existente
        /// </summary>
        public async Task<bool> EditarCliente(ClienteCreateUpdateDTO modelo)
        {
            try
            {
                var clienteDb = await _clienteRepo.Obtener(c => c.Id == modelo.Id);

                if (clienteDb == null)
                    throw new TaskCanceledException("Cliente no encontrado");

                // Validar correo duplicado (excepto el actual)
                var correoExiste = await _context.Clientes
                    .AnyAsync(c => c.Correo.ToLower() == modelo.Correo.ToLower() && c.Id != modelo.Id);

                if (correoExiste)
                    throw new TaskCanceledException("El correo electrónico ya está en uso por otro cliente");

                // Validar documento duplicado (si se proporciona y excepto el actual)
                if (!string.IsNullOrWhiteSpace(modelo.Documento))
                {
                    var documentoExiste = await _context.Clientes
                        .AnyAsync(c => c.Documento == modelo.Documento && c.Id != modelo.Id);

                    if (documentoExiste)
                        throw new TaskCanceledException("El documento ya está en uso por otro cliente");
                }

                // Actualizar campos
                clienteDb.NombreCompleto = modelo.NombreCompleto;
                clienteDb.Correo = modelo.Correo;
                clienteDb.Telefono = modelo.Telefono;
                clienteDb.Direccion = modelo.Direccion;
                clienteDb.Documento = modelo.Documento;
                clienteDb.EsActivo = modelo.EsActivo;

                bool respuesta = await _clienteRepo.Editar(clienteDb);
                return respuesta;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Elimina un cliente (solo si no tiene pedidos)
        /// </summary>
        public async Task<bool> EliminarCliente(int id)
        {
            try
            {
                // 1. Usamos await para obtener el IQueryable que está dentro del Task
                var query = await _clienteRepo.Consultar(c => c.Id == id);

                // 2. Ahora que tenemos el IQueryable, podemos usar Include
                // Importante: Usa FirstOrDefaultAsync() (requiere using Microsoft.EntityFrameworkCore)
                var cliente = await query
                    .Include(c => c.Pedidos)
                    .FirstOrDefaultAsync();

                if (cliente == null)
                    return false;

                if (cliente.Pedidos != null && cliente.Pedidos.Any())
                    throw new TaskCanceledException("No se puede eliminar el cliente porque tiene pedidos asociados");

                return await _clienteRepo.Eliminar(cliente);
            }
            catch (Exception)
            {
                throw;
            }
        }
        /// <summary>
        /// Verifica si existe un correo registrado
        /// </summary>
        public async Task<bool> ExisteCorreo(string correo)
        {
            return await _context.Clientes
                .AnyAsync(c => c.Correo.ToLower() == correo.ToLower());
        }

        /// <summary>
        /// Verifica si existe un documento registrado
        /// </summary>
        public async Task<bool> ExisteDocumento(string documento)
        {
            return await _context.Clientes
                .AnyAsync(c => c.Documento == documento);
        }
    

}
}
