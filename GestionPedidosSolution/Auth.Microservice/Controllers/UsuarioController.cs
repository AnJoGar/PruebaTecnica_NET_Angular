using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Auth.Microservice.DTO;
using Auth.Microservice.Repositorios.Interfaces;
using Auth.Microservice.Utilidades;

namespace Auth.Microservice.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioServicios;

        public UsuarioController(IUsuarioRepository usuarioServicios)
        {
            _usuarioServicios = usuarioServicios;
        }

        // RUTA PÚBLICA: Para entrar al sistema
        [HttpPost]
        [Route("IniciarSesion")]
        public async Task<IActionResult> IniciarSesion([FromBody] LoginDTO login)
        {
            var rsp = new Response<SesionDTO>();
            try
            {
                rsp.status = true;
                rsp.value = await _usuarioServicios.ValidarCredenciales(login.Correo, login.Clave);
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = "Credenciales inválidas"; // Mensaje genérico por seguridad
            }
            return Ok(rsp);
        }

        // RUTA PÚBLICA: Para crear cuenta nueva
        [HttpPost]
        [Route("Guardar")]
        public async Task<IActionResult> Guardar([FromBody] UsuarioDTO usuario)
        {
            var rsp = new Response<UsuarioDTO>();
            try
            {
                var existe = await _usuarioServicios.ExisteCorreo(usuario.Correo);
                if (existe)
                {
                    rsp.status = false;
                    rsp.msg = "El correo ya está registrado.";
                    return BadRequest(rsp);
                }

                rsp.status = true;
                rsp.value = await _usuarioServicios.crearUsuario(usuario);
                rsp.msg = "Usuario registrado correctamente.";
            }
            catch (Exception ex)
            {
                rsp.status = false;
                rsp.msg = ex.Message;
            }
            return Ok(rsp);
        }

        // ============================================================
        // RUTAS PRIVADAS (Requieren Token JWT en el Header)
        // ============================================================

        [HttpGet]
        [Route("Lista")]
   
        public async Task<IActionResult> Lista()
        {
            var rsp = new Response<List<UsuarioDTO>>();
            try
            {
                rsp.status = true;
                rsp.value = await _usuarioServicios.listaUsuarios();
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
        [Authorize] // Cualquier usuario autenticado puede editar (perfil)
        public async Task<IActionResult> Editar([FromBody] UsuarioDTO usuario)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _usuarioServicios.editarUsuario(usuario);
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
         // Seguridad crítica
        public async Task<IActionResult> Eliminar(int id)
        {
            var rsp = new Response<bool>();
            try
            {
                rsp.status = true;
                rsp.value = await _usuarioServicios.eliminarUsuario(id);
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