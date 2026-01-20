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
    public class PedidoService : IPedidoService
    {
        private readonly IGenericRepository<Pedido> _pedidoRepo;
        private readonly IGenericRepository<DetallePedido> _detalleRepo;
        private readonly BusinessDBcontext _context;
        private readonly IMapper _mapper;


        public PedidoService(
           IGenericRepository<Pedido> pedidoRepo,
           IGenericRepository<DetallePedido> detalleRepo,
           BusinessDBcontext context,
           IMapper mapper)
        {
            _pedidoRepo = pedidoRepo;
            _detalleRepo = detalleRepo;
            _context = context;
            _mapper = mapper;
        }
        /// <summary>
        /// Lista todos los pedidos con sus clientes y detalles
        /// </summary>
        public async Task<List<PedidoDTO>> ListarPedidos()
        {
            try
            {
                var queryPedidos = await _pedidoRepo.Consultar();
                var pedidos = queryPedidos
                    .Include(p => p.Cliente)
                    .Include(p => p.Detalles)
                    .OrderByDescending(p => p.FechaPedido)
                    .ToList();

                return _mapper.Map<List<PedidoDTO>>(pedidos);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Lista pedidos con filtros (estado, fecha, cliente, búsqueda)
        /// </summary>
        public async Task<List<PedidoDTO>> ListarPedidosPorFiltro(PedidoFiltroDTO filtro)
        {
            try
            {
                var queryPedidos = await _pedidoRepo.Consultar();
                var query = queryPedidos
                    .Include(p => p.Cliente)
                    .Include(p => p.Detalles)
                    .AsQueryable();

                // Filtro por cliente
                if (filtro.ClienteId.HasValue)
                {
                    query = query.Where(p => p.ClienteId == filtro.ClienteId.Value);
                }

                // Filtro por estado
                if (!string.IsNullOrWhiteSpace(filtro.Estado))
                {
                    query = query.Where(p => p.Estado == filtro.Estado);
                }

                // Filtro por rango de fechas
                if (filtro.FechaInicio.HasValue)
                {
                    query = query.Where(p => p.FechaPedido >= filtro.FechaInicio.Value);
                }

                if (filtro.FechaFin.HasValue)
                {
                    query = query.Where(p => p.FechaPedido <= filtro.FechaFin.Value);
                }

                // Filtro por búsqueda de texto (número de orden)
                if (!string.IsNullOrWhiteSpace(filtro.BusquedaTexto))
                {
                    query = query.Where(p => p.NumeroOrden.Contains(filtro.BusquedaTexto));
                }

                var pedidos = query
                    .OrderByDescending(p => p.FechaPedido)
                    .ToList();

                return _mapper.Map<List<PedidoDTO>>(pedidos);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Obtiene un pedido por su ID
        /// </summary>
        public async Task<PedidoDTO> ObtenerPorId(int id)
        {
            try
            {
                var pedidoEncontrado = await _pedidoRepo.Consultar(p => p.Id == id);
                var pedido = await pedidoEncontrado
                    .Include(p => p.Cliente)
                    .Include(p => p.Detalles)
                    .FirstOrDefaultAsync();



                if (pedido == null)
                    throw new TaskCanceledException("Pedido no encontrado");

                return _mapper.Map<PedidoDTO>(pedido);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Crea un nuevo pedido con sus detalles
        /// </summary>
        public async Task<PedidoDTO> CrearPedido(PedidoCreateUpdateDTO modelo)
        {
            try
            {
                string nuevoNumero = await GenerarNumeroOrden();
                // Validar que el cliente exista
                var clienteExiste = await _context.Clientes
                    .AnyAsync(c => c.Id == modelo.ClienteId && c.EsActivo);

                if (!clienteExiste)
                    throw new TaskCanceledException("El cliente no existe o está inactivo");

                // Validar que tenga al menos un detalle
                if (modelo.Detalles == null || !modelo.Detalles.Any())
                    throw new TaskCanceledException("El pedido debe tener al menos un producto");

                // Generar número de orden si no se proporciona
                if (string.IsNullOrWhiteSpace(modelo.NumeroOrden))
                {
                    modelo.NumeroOrden = await GenerarNumeroOrden();
                }

                var pedido = new Pedido
                {
                    ClienteId = modelo.ClienteId,
                    NumeroOrden = nuevoNumero,
                    Estado = string.IsNullOrWhiteSpace(modelo.Estado) ? EstadoPedido.Pendiente : modelo.Estado,
                    Descripcion = modelo.Descripcion,
                    FechaPedido = DateTime.UtcNow,
                    Detalles = new List<DetallePedido>()
                };

                // Agregar detalles y calcular el total
                decimal total = 0;
                foreach (var detalleDTO in modelo.Detalles)
                {
                    var subtotal = detalleDTO.Cantidad * detalleDTO.PrecioUnitario;
                    total += subtotal;

                    pedido.Detalles.Add(new DetallePedido
                    {
                        Producto = detalleDTO.Producto,
                        Cantidad = detalleDTO.Cantidad,
                        PrecioUnitario = detalleDTO.PrecioUnitario,
                        Subtotal = subtotal
                    });
                }

                pedido.Total = total;

                var pedidoCreado = await _pedidoRepo.Crear(pedido);

                if (pedidoCreado.Id == 0)
                    throw new TaskCanceledException("No se pudo crear el pedido");

                var consulta = await _pedidoRepo.Consultar(p => p.Id == pedidoCreado.Id);

                // 2. Aplicamos Includes y ejecutamos de forma asíncrona
                var pedidoCompleto = await consulta
                    .Include(p => p.Cliente)
                    .Include(p => p.Detalles)
                    .FirstOrDefaultAsync();

                return _mapper.Map<PedidoDTO>(pedidoCompleto);
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Edita un pedido existente
        /// </summary>
        public async Task<bool> EditarPedido(PedidoCreateUpdateDTO modelo)
        {
            try
            {
                var pedidoEncontrado = await _pedidoRepo.Consultar(p => p.Id == modelo.Id);
                var pedidoDb = await pedidoEncontrado
                    .Include(p => p.Detalles)
                    .FirstOrDefaultAsync();

                if (pedidoDb == null)
                    throw new TaskCanceledException("Pedido no encontrado");

                // Actualizar campos básicos
                pedidoDb.Estado = modelo.Estado;
                pedidoDb.Descripcion = modelo.Descripcion;

                // Si el estado cambió a "Completado", actualizar fecha
                if (modelo.Estado == EstadoPedido.Completado && pedidoDb.FechaCompletado == null)
                {
                    pedidoDb.FechaCompletado = DateTime.UtcNow;
                }

                // Eliminar y recrear detalles si se proporcionaron
                if (modelo.Detalles != null && modelo.Detalles.Any())
                {
                    // Eliminar detalles antiguos
                    foreach (var detalle in pedidoDb.Detalles.ToList())
                    {
                        await _detalleRepo.Eliminar(detalle);
                    }

                    pedidoDb.Detalles.Clear();

                    // Agregar nuevos detalles
                    decimal total = 0;
                    foreach (var detalleDTO in modelo.Detalles)
                    {
                        var subtotal = detalleDTO.Cantidad * detalleDTO.PrecioUnitario;
                        total += subtotal;

                        var nuevoDetalle = new DetallePedido
                        {
                            PedidoId = pedidoDb.Id,
                            Producto = detalleDTO.Producto,
                            Cantidad = detalleDTO.Cantidad,
                            PrecioUnitario = detalleDTO.PrecioUnitario,
                            Subtotal = subtotal
                        };

                        await _detalleRepo.Crear(nuevoDetalle);
                    }

                    pedidoDb.Total = total;
                }

                bool respuesta = await _pedidoRepo.Editar(pedidoDb);
                return respuesta;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Elimina un pedido y sus detalles
        /// </summary>
        public async Task<bool> EliminarPedido(int id)
        {
            try
            {
                var pedidoEncontrado = await _pedidoRepo.Obtenerid(p => p.Id == id);
                var pedido = await pedidoEncontrado
                    .Include(p => p.Detalles)
                    .FirstOrDefaultAsync();

                if (pedido == null)
                    return false;

                bool respuesta = await _pedidoRepo.Eliminar(pedido);
                return respuesta;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Cambia el estado de un pedido (Completado/Cancelado)
        /// </summary>
        public async Task<bool> CambiarEstado(int id, string nuevoEstado)
        {
            try
            {
                var pedido = await _pedidoRepo.Obtener(p => p.Id == id);

                if (pedido == null)
                    throw new TaskCanceledException("Pedido no encontrado");

                pedido.Estado = nuevoEstado;

                if (nuevoEstado == EstadoPedido.Completado && pedido.FechaCompletado == null)
                {
                    pedido.FechaCompletado = DateTime.UtcNow;
                }

                bool respuesta = await _pedidoRepo.Editar(pedido);
                return respuesta;
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Genera un número de orden único
        /// </summary>
        public async Task<string> GenerarNumeroOrden()
        {
            var anio = DateTime.UtcNow.Year;
            var pedidos = await _pedidoRepo.Consultar(
                p => p.NumeroOrden.StartsWith($"ORD-{anio}-")
            );

            var ultimoPedido = pedidos
                .OrderByDescending(p => p.Id)
                .FirstOrDefault();

            int consecutivo = 1;

            if (ultimoPedido != null)
            {
                var partes = ultimoPedido.NumeroOrden.Split('-');
                if (partes.Length == 3 && int.TryParse(partes[2], out int numero))
                {
                    consecutivo = numero + 1;
                }
            }

            return $"ORD-{anio}-{consecutivo:D4}";
        }
    }




}

