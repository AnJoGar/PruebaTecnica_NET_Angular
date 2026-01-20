using Auth.Microservice.DTO;
using Auth.Microservice.Modelos;
using Auth.Microservice.Repositorios.Contrato;
using Auth.Microservice.Repositorios.Implementacion;
using Auth.Microservice.Repositorios.Interfaces;
using AutoMapper;
using FluentAssertions;
using GestionIntApi.Repositorios.Implementacion;
using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestPlatform.Utilities;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
namespace Auth.Microservice.Tests
{
    public class AutenticacionTest
    {

        private readonly Mock<IGenericRepository<Usuario>> _mockUsuarioRepo;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<MicroservicioAuthDBcontext> _mockContext;
        private readonly UsuarioRepository _repository;
        private readonly ITestOutputHelper _output;
        public AutenticacionTest(ITestOutputHelper output)
        {
            _output = output;
            _mockUsuarioRepo = new Mock<IGenericRepository<Usuario>>();
            _mockMapper = new Mock<IMapper>();
            _mockConfiguration = new Mock<IConfiguration>();

            // --- CONFIGURACIÓN EXACTA SEGÚN TU JSON ---
            var jwtSection = new Mock<IConfigurationSection>();

            // Configuramos los valores internos de la sección
            jwtSection.Setup(s => s["SecretKey"]).Returns("EstaEsUnaClaveSuperSecretaDeAlMenos32Caracteres123");
            jwtSection.Setup(s => s["Issuer"]).Returns("MiApp");
            jwtSection.Setup(s => s["Audience"]).Returns("MiAppUsers");
            jwtSection.Setup(s => s["ExpiryHours"]).Returns("8"); // El valor que causaba el error en Int32.Parse

            // IMPORTANTE: Mapear tanto el acceso por sección como el acceso directo
            _mockConfiguration.Setup(c => c.GetSection("JwtSettings")).Returns(jwtSection.Object);
            _mockConfiguration.Setup(c => c["JwtSettings:ExpiryHours"]).Returns("8");
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("EstaEsUnaClaveSuperSecretaDeAlMenos32Caracteres123");

            // Inicialización del repositorio
            var options = new DbContextOptionsBuilder<MicroservicioAuthDBcontext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()).Options;
            var realContext = new MicroservicioAuthDBcontext(options);

            _repository = new UsuarioRepository(
                _mockConfiguration.Object,
                _mockUsuarioRepo.Object,
                _mockMapper.Object,
                realContext
            );
        }
        [Fact]
        public async Task CrearUsuario_DebeRetornarUsuarioDTO_CuandoEsExitoso()
        {
            // 1. Arrange
            var usuarioDTO = new UsuarioDTO
            {
                NombreApellidos = "Juan Pérez",
                Correo = "juan@test.com",
                Clave = "password123",
                RolId = 1,
                EsActivo = 1
            };

            var usuarioEntidad = new Usuario
            {
                Id = 1,
                NombreApellidos = "Juan Pérez",
                Correo = "juan@test.com",
                RolId = 1,
                Rol = new Rol { Id = 1, Descripcion = "Administrador" } // Clave para el Include
            };

            // Mock: Simular que el correo NO existe (para que pase la validación inicial)
            _mockUsuarioRepo.Setup(r => r.Consultar(It.IsAny<Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(new List<Usuario>().AsQueryable());

            // Mock: Mapeo de DTO a Entidad
            _mockMapper.Setup(m => m.Map<Usuario>(It.IsAny<UsuarioDTO>())).Returns(usuarioEntidad);

            // Mock: Crear retorna el usuario con ID
            _mockUsuarioRepo.Setup(r => r.Crear(It.IsAny<Usuario>())).ReturnsAsync(usuarioEntidad);

            // --- EL FIX CRÍTICO AQUÍ ---
            // Configuramos una SEGUNDA respuesta para Consultar cuando se busque por ID
            // Esto es lo que leerá la línea 185
            var listaConUsuario = new List<Usuario> { usuarioEntidad }.AsQueryable();
            _mockUsuarioRepo.Setup(r => r.Consultar(It.Is<Expression<Func<Usuario, bool>>>(exp => exp.ToString().Contains("Id"))))
                .ReturnsAsync(listaConUsuario);

            _mockMapper.Setup(m => m.Map<UsuarioDTO>(It.IsAny<Usuario>())).Returns(usuarioDTO);

            // 2. Act
            var resultado = await _repository.crearUsuario(usuarioDTO);

            // 3. Assert
            resultado.Should().NotBeNull();
            _mockUsuarioRepo.Verify(r => r.Crear(It.IsAny<Usuario>()), Times.Once);
        }
        [Fact]
        public async Task ValidarCredenciales_DebeLanzarExcepcion_CuandoUsuarioNoExiste()
        {
            // Arrange
            var correo = "noexiste@test.com";
            var clave = "password123";

            _mockUsuarioRepo.Setup(r => r.Consultar(It.IsAny<System.Linq.Expressions.Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(new List<Usuario>().AsQueryable());

            // Act & Assert
            await Assert.ThrowsAsync<TaskCanceledException>(
                () => _repository.ValidarCredenciales(correo, clave)
            );
        }

        [Fact]
        public async Task ValidarCredenciales_DebeLanzarExcepcion_CuandoUsuarioEstaInactivo()
        {
            // Arrange
            var correo = "usuario@test.com";
            var clave = "password123";

            var usuario = new Usuario
            {
                Id = 1,
                Correo = correo,
                Clave = BCrypt.Net.BCrypt.HashPassword(clave),
                EsActivo = false,
                Rol = new Rol { Id = 1, Descripcion = "Usuario" }
            };

            _mockUsuarioRepo.Setup(r => r.Consultar(It.IsAny<System.Linq.Expressions.Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(new List<Usuario> { usuario }.AsQueryable());

            // Act & Assert
            var exception = await Assert.ThrowsAsync<TaskCanceledException>(
                () => _repository.ValidarCredenciales(correo, clave)
            );
            exception.Message.Should().Be("El usuario está inactivo");
        }

        [Fact]
        public async Task ValidarCredenciales_DebeLanzarExcepcion_CuandoClaveEsIncorrecta()
        {
            // Arrange
            var correo = "usuario@test.com";
            var claveCorrecta = "password123";
            var claveIncorrecta = "wrongpassword";

            var usuario = new Usuario
            {
                Id = 1,
                Correo = correo,
                Clave = BCrypt.Net.BCrypt.HashPassword(claveCorrecta),
                EsActivo = true,
                Rol = new Rol { Id = 1, Descripcion = "Usuario" }
            };

            _mockUsuarioRepo.Setup(r => r.Consultar(It.IsAny<System.Linq.Expressions.Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(new List<Usuario> { usuario }.AsQueryable());

            // Act & Assert
            var exception = await Assert.ThrowsAsync<TaskCanceledException>(
                () => _repository.ValidarCredenciales(correo, claveIncorrecta)
            );
            exception.Message.Should().Be("La contraseña es incorrecta");
        }
        [Fact]
        public async Task ValidarCredenciales_DebeRetornarSesionDTO_CuandoCredencialesSonCorrectas()
        {
            _output.WriteLine("--- INICIO TEST: Diagnóstico de NullReference ---");

            // 1. Arrange
            var correo = "usuario@test.com";
            var clave = "password123";

            _output.WriteLine("Verificando Mocks...");
            _output.WriteLine($"_mockConfiguration es nulo: {_mockConfiguration == null}");
            _output.WriteLine($"_repository es nulo: {_repository == null}");

            var rol = new Rol { Id = 1, Descripcion = "Usuario" };
            var usuario = new Usuario
            {
                Id = 1,
                NombreApellidos = "Juan Pérez",
                Correo = correo,
                Clave = BCrypt.Net.BCrypt.HashPassword(clave),
                EsActivo = true,
                Rol = rol
            };

            // LOGS DE SEGURIDAD
            _output.WriteLine($"Objeto Usuario creado. ¿Tiene Rol?: {usuario.Rol != null}");
            if (usuario.Rol != null) _output.WriteLine($"Descripción del Rol: {usuario.Rol.Descripcion}");

            var usuarioQuery = new List<Usuario> { usuario }.AsQueryable();
            _mockUsuarioRepo.Setup(r => r.Consultar(It.IsAny<Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(usuarioQuery);

            _mockMapper.Setup(m => m.Map<SesionDTO>(It.IsAny<Usuario>()))
                .Returns(new SesionDTO { Correo = correo, RolDescripcion = "Usuario" });

            // 2. Act
            _output.WriteLine("Llamando a _repository.ValidarCredenciales...");
            try
            {
                var resultado = await _repository.ValidarCredenciales(correo, clave);
                _output.WriteLine("✅ El método terminó con éxito.");
            }
            catch (NullReferenceException ex)
            {
                _output.WriteLine("❌ ERROR DETECTADO (NullReferenceException):");
                _output.WriteLine($"Mensaje: {ex.Message}");
                _output.WriteLine($"Stack Trace: {ex.StackTrace}");

                // Aquí sospechamos de la línea 136
                _output.WriteLine("\n--- POSIBLES CULPABLES EN LÍNEA 136 ---");
                _output.WriteLine("1. ¿_configuration es null dentro del repositorio?");
                _output.WriteLine("2. ¿usuario.Rol es null al llegar a GenerarToken?");
                _output.WriteLine("3. ¿Encoding.UTF8.GetBytes(...) recibió una llave nula?");
                throw;
            }
        }
        [Fact]
        public async Task EditarUsuario_DebeActualizarCampos_CuandoUsuarioExiste()
        {
            // Arrange
            var usuarioDTO = new UsuarioDTO
            {
                Id = 1,
                NombreApellidos = "Juan Actualizado",
                Correo = "juan.actualizado@test.com",
                Clave = "newpassword123",
                RolId = 2,
                EsActivo = 1
            };

            var usuarioExistente = new Usuario
            {
                Id = 1,
                NombreApellidos = "Juan Pérez",
                Correo = "juan@test.com",
                Clave = "oldhashedpassword",
                RolId = 1,
                EsActivo = true
            };

            _mockUsuarioRepo.Setup(r => r.Obtener(It.IsAny<System.Linq.Expressions.Expression<Func<Usuario, bool>>>()))
                .ReturnsAsync(usuarioExistente);
            _mockUsuarioRepo.Setup(r => r.Editar(It.IsAny<Usuario>())).ReturnsAsync(true);

            // Act
            var resultado = await _repository.editarUsuario(usuarioDTO);

            // Assert
            resultado.Should().BeTrue();
            _mockUsuarioRepo.Verify(r => r.Editar(It.IsAny<Usuario>()), Times.Once);
        }

      
    }
}
