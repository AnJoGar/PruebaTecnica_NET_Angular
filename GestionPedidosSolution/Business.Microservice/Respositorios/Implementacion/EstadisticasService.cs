using Business.Microservice.DTO;
using Business.Microservice.Modelos;
using Business.Microservice.Repositorios.Contrato;
using Business.Microservice.Respositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Business.Microservice.Respositorios.Implementacion
{
    public class EstadisticasService: IEstadisticasService
    {

        private readonly IGenericRepository<Pedido> _pedidoRepo;
        private readonly IGenericRepository<Cliente> _clienteRepo;

        public EstadisticasService(
            IGenericRepository<Pedido> pedidoRepo,
            IGenericRepository<Cliente> clienteRepo)
        {
            _pedidoRepo = pedidoRepo;
            _clienteRepo = clienteRepo;
        }
        public async Task<EstadisticasDTO> ObtenerEstadisticas()
        {
            try
            {
                var queryPedidos = await _pedidoRepo.Consultar();
                var queryClientes = await _clienteRepo.Consultar();
                var listaPedidos = await queryPedidos.ToListAsync();

                var estadisticas = new EstadisticasDTO
                {
                    TotalPedidos = listaPedidos.Count,
                    PedidosPendientes = listaPedidos.Count(p => p.Estado == "Pendiente"),
                    PedidosCompletados = listaPedidos.Count(p => p.Estado == "Completado"),
                    PedidosCancelados = listaPedidos.Count(p => p.Estado == "Cancelado"),
                    ClientesActivos = await queryClientes.CountAsync(c => c.EsActivo),

                    // CORRECCIÓN: Sumar Completados Y Pendientes para que no salga 0
                    // EN ObtenerEstadisticas
                    MontoTotalVentas = listaPedidos.Sum(p => p.Total),

                    VentasPorDia = await ObtenerVentasPorDia(30),
                    VentasPorMes = await ObtenerVentasPorMes(12)
                };

                return estadisticas;
            }
            catch (Exception) { throw; }
        }

        public async Task<List<EstadisticaPorDiaDTO>> ObtenerVentasPorDia(int dias = 30)
        {
            try
            {
                var fechaLimite = DateTime.UtcNow.Date.AddDays(-dias);
                var query = await _pedidoRepo.Consultar(p => p.FechaPedido >= fechaLimite );

                return await query
                    .GroupBy(p => p.FechaPedido.Date)
                    .Select(g => new EstadisticaPorDiaDTO
                    {
                        Fecha = g.Key,
                        CantidadPedidos = g.Count(),
                        MontoTotal = g.Sum(p => p.Total)
                    })
                    .OrderBy(g => g.Fecha)
                    .ToListAsync();
            }
            catch (Exception) { throw; }
        }

        public async Task<List<EstadisticaPorMesDTO>> ObtenerVentasPorMes(int meses = 12)
        {
            try
            {
                var fechaLimite = DateTime.UtcNow.Date.AddMonths(-meses);
                var query = await _pedidoRepo.Consultar(p => p.FechaPedido >= fechaLimite );

                var pedidos = await query.ToListAsync();

                return pedidos
                    .GroupBy(p => new { p.FechaPedido.Year, p.FechaPedido.Month })
                    .Select(g => new EstadisticaPorMesDTO
                    {
                        Anio = g.Key.Year,
                        Mes = g.Key.Month,
                        NombreMes = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                        CantidadPedidos = g.Count(),
                        MontoTotal = g.Sum(p => p.Total)
                    })
                    .OrderByDescending(g => g.Anio).ThenByDescending(g => g.Mes)
                    .ToList();
            }
            catch (Exception) { throw; }
        }
    }
}

