using Business.Microservice.DTO;
using Business.Microservice.Respositorios.Interfaces;
using Business.Microservice.Utilidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Business.Microservice.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PedidoController : ControllerBase
    {
        private readonly IPedidoService _pedidoServicio;

        public PedidoController(IPedidoService pedidoServicio)
        {
            _pedidoServicio = pedidoServicio;
        }

        [HttpPost]
        [Route("Registrar")]
        public async Task<IActionResult> Registrar([FromBody] PedidoCreateUpdateDTO modelo)
        {

            var rsp = new Response<PedidoDTO>();
            try
            {
                rsp.status = true;
                rsp.value = await _pedidoServicio.CrearPedido(modelo);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        [HttpGet]
        [Route("Lista")]
        public async Task<IActionResult> Lista()
        {
            var rsp = new Response<List<PedidoDTO>>();
            try
            {
                rsp.status = true;
                rsp.value = await _pedidoServicio.ListarPedidos();
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        [HttpGet]
        [Route("Historial")]
        public async Task<IActionResult> Historial(
             [FromQuery] int? clienteId,
             [FromQuery] string? estado,
             [FromQuery] string? buscar,
            [FromQuery] string? fechaInicio, // Recibir como string para mayor control
             [FromQuery] string? fechaFin)
        {
            var rsp = new Response<List<PedidoDTO>>();
            try
            {
                var filtro = new PedidoFiltroDTO
                {
                    ClienteId = clienteId,
                    Estado = estado,
                    BusquedaTexto = buscar,
                   
                };

                // Conversión manual segura de las fechas
                if (!string.IsNullOrWhiteSpace(fechaInicio))
                {
                    if (DateTime.TryParse(fechaInicio, out DateTime fInicio))
                        filtro.FechaInicio = fInicio;
                    else
                        throw new Exception("El formato de fechaInicio no es válido (use YYYY-MM-DD).");
                }

                if (!string.IsNullOrWhiteSpace(fechaFin))
                {
                    if (DateTime.TryParse(fechaFin, out DateTime fFin))
                        filtro.FechaFin = fFin;
                    else
                        throw new Exception("El formato de fechaFin no es válido (use YYYY-MM-DD).");
                }
                rsp.status = true;
                rsp.value = await _pedidoServicio.ListarPedidosPorFiltro(filtro);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }


        [HttpPut]
        [Route("Editar")]
        public async Task<IActionResult> Editar([FromBody] PedidoCreateUpdateDTO modelo)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _pedidoServicio.EditarPedido(modelo);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        [HttpPatch]
        [Route("CambiarEstado/{id:int}")]
        public async Task<IActionResult> CambiarEstado(int id, [FromQuery] string nuevoEstado)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _pedidoServicio.CambiarEstado(id, nuevoEstado);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        [HttpDelete]
        [Route("Eliminar/{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _pedidoServicio.EliminarPedido(id);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }
    }
}
