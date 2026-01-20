using Business.Microservice.DTO;
using Business.Microservice.Respositorios.Interfaces;
using Business.Microservice.Utilidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Business.Microservice.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Solo el administrador debería ver el resumen financiero
    public class DashboardController : ControllerBase
    {
        private readonly IEstadisticasService _estadisticaServicio;

        public DashboardController(IEstadisticasService estadisticaServicio)
        {
            _estadisticaServicio = estadisticaServicio;
        }

        [HttpGet]
        [Route("Resumen")]
        public async Task<IActionResult> Resumen()
        {
            var rsp = new Response<EstadisticasDTO>();
            try
            {
                rsp.status = true;
                rsp.value = await _estadisticaServicio.ObtenerEstadisticas();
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
