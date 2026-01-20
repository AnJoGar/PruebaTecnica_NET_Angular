using Auth.Microservice.Modelos;
using AutoMapper;
using BCrypt.Net;
using Auth.Microservice.DTO;
using Auth.Microservice.Repositorios.Contrato;
using Auth.Microservice.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Auth.Microservice.Repositorios.Implementacion
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly IGenericRepository<Usuario> _usuarioRepositorio;
        private readonly IMapper _mapper;
        private readonly MicroservicioAuthDBcontext _context;
        private readonly IConfiguration _configuration;

        public UsuarioRepository(
            IConfiguration configuration,
            IGenericRepository<Usuario> usuarioRepositorio,
            IMapper mapper,
            MicroservicioAuthDBcontext context)
        {
            _usuarioRepositorio = usuarioRepositorio;
            _mapper = mapper;
            _context = context;
            _configuration = configuration;
        }

        /// <summary>
        /// Obtiene la lista de todos los usuarios con sus roles
        /// </summary>
        public async Task<List<UsuarioDTO>> listaUsuarios()
        {
            try
            {
                var queryUsuario = await _usuarioRepositorio.Consultar();
                var listaUsuario = queryUsuario.Include(rol => rol.Rol).ToList();

                return _mapper.Map<List<UsuarioDTO>>(listaUsuario);
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Obtiene un usuario específico por su ID
        /// </summary>
        public async Task<UsuarioDTO> ObtenerPorIdUsuario(int id)
        {
            try
            {
                var usuarioEncontrado = await _usuarioRepositorio
                    .Obtenerid(u => u.Id == id);

                var listaUsuario = usuarioEncontrado.Include(rol => rol.Rol).ToList();
                var usuario = listaUsuario.FirstOrDefault();

                if (usuario == null)
                    throw new TaskCanceledException("Usuario no encontrado");

                return _mapper.Map<UsuarioDTO>(usuario);
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Valida las credenciales del usuario y genera un token JWT
        /// </summary>
        public async Task<SesionDTO> ValidarCredenciales(string correo, string clave)
        {
            try
            {
                var queryUsuario = await _usuarioRepositorio.Consultar(
                    u => u.Correo == correo
                );

                if (queryUsuario.FirstOrDefault() == null)
                    throw new TaskCanceledException("El usuario no existe");

                Usuario usuarioEncontrado = queryUsuario
                    .Include(rol => rol.Rol)
                    .FirstOrDefault();

                if (usuarioEncontrado.EsActivo == false)
                    throw new TaskCanceledException("El usuario está inactivo");

                if (!BCrypt.Net.BCrypt.Verify(clave, usuarioEncontrado.Clave))
                    throw new TaskCanceledException("La contraseña es incorrecta");

                var token = GenerarToken(usuarioEncontrado);

                var sesionDTO = _mapper.Map<SesionDTO>(usuarioEncontrado);
                sesionDTO.Token = token;

                return sesionDTO;
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Genera un token JWT para el usuario autenticado
        /// </summary>
        private string GenerarToken(Usuario usuario)
        {
            // Intenta obtener la clave desde variable de entorno primero
            var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");

            if (string.IsNullOrWhiteSpace(secretKey))
            {
                // Si no existe, usa la configuración de appsettings.json
                var jwtSettings = _configuration.GetSection("JwtSettings");
                secretKey = jwtSettings["SecretKey"];
            }

            var key = Encoding.ASCII.GetBytes(secretKey);
            var tokenHandler = new JwtSecurityTokenHandler();

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Name, usuario.NombreApellidos),
                    new Claim(ClaimTypes.Email, usuario.Correo),
                    //new Claim(ClaimTypes.Role, usuario.Rol.Nombre)
                }),
                Expires = DateTime.UtcNow.AddHours(
                    int.Parse(_configuration.GetSection("JwtSettings")["ExpiryHours"])
                ),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature
                )
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        /// <summary>
        /// Registra un nuevo usuario en el sistema
        /// </summary>
        public async Task<UsuarioDTO> crearUsuario(UsuarioDTO modelo)
        {
            try
            {
                // Validar que el correo no exista
                if (await ExisteCorreo(modelo.Correo))
                    throw new TaskCanceledException("El correo electrónico ya está registrado");

                // Encriptar la contraseña
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(modelo.Clave);
                modelo.Clave = hashedPassword;
                modelo.EsActivo= 1;


                // Crear el usuario
                var usuarioCreado = await _usuarioRepositorio.Crear(
                    _mapper.Map<Usuario>(modelo)
                );

                if (usuarioCreado.Id == 0)
                    throw new TaskCanceledException("No se pudo crear el usuario");

                // Obtener el usuario creado con sus relaciones
                var query = await _usuarioRepositorio.Consultar(u => u.Id == usuarioCreado.Id);
                usuarioCreado = query.Include(rol => rol.Rol).First();

                return _mapper.Map<UsuarioDTO>(usuarioCreado);
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Actualiza la información de un usuario existente
        /// </summary>
        public async Task<bool> editarUsuario1(UsuarioDTO modelo)
        {
            try
            {
                // Encripta la contraseña del modelo
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(modelo.Clave);
                // Actualiza la propiedad 'Clave' del modelo con la contraseña encriptada
                modelo.Clave = hashedPassword;

                var UsuarioModelo = _mapper.Map<Usuario>(modelo);

                var UsuarioEncontrado = await _usuarioRepositorio.Obtener(u => u.Id == UsuarioModelo.Id);
                if (UsuarioEncontrado == null)
                    throw new TaskCanceledException("El usuario no existe");
                UsuarioEncontrado.NombreApellidos = UsuarioModelo.NombreApellidos;
                UsuarioEncontrado.Correo = UsuarioModelo.Correo;
                UsuarioEncontrado.Rol = UsuarioModelo.Rol;
                UsuarioEncontrado.Clave = UsuarioModelo.Clave;
                UsuarioEncontrado.EsActivo = UsuarioModelo.EsActivo;
                bool respuesta = await _usuarioRepositorio.Editar(UsuarioEncontrado);
                return respuesta;
            }
            catch
            {
                throw;
            }
        }


        /// <summary>
        /// Actualiza la información de un usuario existente
        /// </summary>
        public async Task<bool> editarUsuario(UsuarioDTO modelo)
        {
            try
            {
                var usuarioEncontrado = await _usuarioRepositorio.Obtener(u => u.Id == modelo.Id);

                if (usuarioEncontrado == null)
                    throw new TaskCanceledException("El usuario no existe");

                // Actualizar campos básicos
                usuarioEncontrado.NombreApellidos = modelo.NombreApellidos;
                usuarioEncontrado.Correo = modelo.Correo;
                usuarioEncontrado.RolId = modelo.RolId;
                usuarioEncontrado.EsActivo = modelo.EsActivo == 1;

                // Solo actualizar contraseña si se proporciona una nueva y no es un hash
                if (!string.IsNullOrWhiteSpace(modelo.Clave))
                {
                    string nuevaClave = modelo.Clave.Trim();

                    // Verificar si ya es un hash de BCrypt
                    bool esHash = nuevaClave.StartsWith("$2a$") ||
                                  nuevaClave.StartsWith("$2b$") ||
                                  nuevaClave.StartsWith("$2y$");

                    if (!esHash)
                    {
                        // Solo encriptar si es texto plano
                        usuarioEncontrado.Clave = BCrypt.Net.BCrypt.HashPassword(nuevaClave);
                    }
                    // Si ya es un hash, no hacemos nada (mantiene el hash actual)
                }

                bool respuesta = await _usuarioRepositorio.Editar(usuarioEncontrado);
                return respuesta;
            }
            catch
            {
                throw;
            }
        }





        /// <summary>
        /// Elimina un usuario del sistema
        /// </summary>
        public async Task<bool> eliminarUsuario(int id)
        {
            try
            {
                var usuario = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (usuario == null)
                    return false;

                _context.Usuarios.Remove(usuario);
                await _context.SaveChangesAsync();

                return true;
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// Verifica si un correo electrónico ya está registrado
        /// </summary>
        public async Task<bool> ExisteCorreo(string correo)
        {
            return await _context.Usuarios
                .AnyAsync(u => u.Correo.ToLower() == correo.ToLower());
        }
    }
}