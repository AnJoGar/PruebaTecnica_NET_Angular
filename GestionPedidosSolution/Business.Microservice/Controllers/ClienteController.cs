

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Business.Microservice.DTO;
using Business.Microservice.Respositorios.Interfaces;
using Business.Microservice.Utilidades;
namespace Business.Microservice.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Requiere login para cualquier acción de clientes
    public class ClienteController : ControllerBase
    {
        private readonly IClienteService _clienteServicio;

        public ClienteController(IClienteService clienteServicio)
        {
            _clienteServicio = clienteServicio;
        }

        [HttpGet]
        [Route("Lista")]
        public async Task<IActionResult> Lista()
        {
            var rsp = new Response<List<ClienteDTO>>();
            try
            {
                rsp.status = true;
                rsp.value = await _clienteServicio.ListarClientes();
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        [HttpPost]
        [Route("Guardar")]
        public async Task<IActionResult> Guardar([FromBody] ClienteCreateUpdateDTO modelo)
        {
            var rsp = new Response<ClienteDTO>();
            try
            {
                rsp.status = true;
                rsp.value = await _clienteServicio.CrearCliente(modelo);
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
        public async Task<IActionResult> Editar([FromBody] ClienteCreateUpdateDTO modelo)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _clienteServicio.EditarCliente(modelo);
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
        [Authorize(Roles = "Administrador")]
        // Solo el admin borra clientes
        public async Task<IActionResult> Eliminar(int id)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _clienteServicio.EliminarCliente(id);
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
