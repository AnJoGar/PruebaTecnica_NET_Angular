
using AutoMapper;
using Business.Microservice.DTO;
using Business.Microservice.Modelos;
using Business.Microservice.Repositorios.Contrato;
using Business.Microservice.Repositorios.Interfaces;
using Business.Microservice.Respositorios.Implementacion;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestPlatform.Utilities;
using Moq;
using System.Linq.Expressions;
using Xunit;
using Xunit.Abstractions;
namespace Business.Microservice.Tests
{
    public class ClienteServiceTests
    {
        private readonly Mock<IGenericRepository<Cliente>> _mockClienteRepo;
        private readonly Mock<IMapper> _mockMapper;
        private readonly BusinessDBcontext _context; // Contexto real (In-Memory), no Mock
        private readonly ClienteService _service;
        private readonly ITestOutputHelper _output;

        public ClienteServiceTests(ITestOutputHelper output)
        {
            _output = output;
            _mockClienteRepo = new Mock<IGenericRepository<Cliente>>();
            _mockMapper = new Mock<IMapper>();

            // 1. Configuración de DB REAL en memoria (sin Moq)
            var options = new DbContextOptionsBuilder<BusinessDBcontext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()) // Nombre único por test
                .Options;

            _context = new BusinessDBcontext(options);

            // 2. Inyectamos el contexto real y los otros mocks
            _service = new ClienteService(
                _mockClienteRepo.Object,
                _context,
                _mockMapper.Object
            );
        }
        [Fact]
        public async Task CrearCliente_DebeRetornarClienteDTO_CuandoEsExitoso()
        {
            _output.WriteLine("--- INICIO TEST: CrearCliente ---");

            // Arrange
            var clienteCreateDTO = new ClienteCreateUpdateDTO
            {
                NombreCompleto = "María García",
                Correo = "maria@test.com"
            };

            var clienteEntidad = new Cliente { Id = 1, NombreCompleto = "María García", Correo = "maria@test.com" };
            var clienteDTO = new ClienteDTO { Id = 1, NombreCompleto = "María García", Correo = "maria@test.com" };

            // Mocks de lógica externa
            _mockMapper.Setup(m => m.Map<Cliente>(It.IsAny<ClienteCreateUpdateDTO>())).Returns(clienteEntidad);
            _mockClienteRepo.Setup(r => r.Crear(It.IsAny<Cliente>())).ReturnsAsync(clienteEntidad);
            _mockMapper.Setup(m => m.Map<ClienteDTO>(It.IsAny<Cliente>())).Returns(clienteDTO);

            // IMPORTANTE: No necesitas configurar mockSet ni Provider. 
            // Como _context es InMemoryDatabase, AnyAsync() funcionará automáticamente.

            // Act
            var resultado = await _service.CrearCliente(clienteCreateDTO);

            // Assert
            resultado.Should().NotBeNull();
            resultado.NombreCompleto.Should().Be("María García");
            _mockClienteRepo.Verify(r => r.Crear(It.IsAny<Cliente>()), Times.Once);

            _output.WriteLine("✅ Test finalizado con éxito.");
        }

        [Fact]
        public async Task EliminarCliente_DebeLanzarExcepcion_CuandoTienePedidos()
        {
            _output.WriteLine("--- INICIO TEST: EliminarCliente (Caso con Pedidos) ---");

            // 1. Arrange
            var clienteId = 99;

            _output.WriteLine("Paso 1: Preparando datos completos de Cliente y Pedido...");
            var cliente = new Cliente
            {
                Id = clienteId,
                NombreCompleto = "Cliente con Pedidos",
                Correo = "test.pedidos@dominio.com",
                Direccion = "Direccion de prueba",
                Documento = "1234567890",
                Telefono = "0999999999",
                EsActivo = true,
                Pedidos = new List<Pedido>
        {
            new Pedido
            {
                Id = 500,
                FechaPedido = DateTime.Now,
                // CORRECCIÓN: Agregamos los campos requeridos por la entidad Pedido
                Descripcion = "Pedido inicial de prueba",
                NumeroOrden = "ORD-001"
            }
        }
            };

            try
            {
                _context.Clientes.Add(cliente);
                await _context.SaveChangesAsync();
                _output.WriteLine("✅ Base de Datos preparada: Cliente y Pedido guardados.");
            }
            catch (DbUpdateException ex)
            {
                _output.WriteLine("❌ ERROR DE VALIDACIÓN EN DB:");
                _output.WriteLine($"Mensaje: {ex.Message}");
                throw;
            }

            // 2. Act & Assert
            _output.WriteLine($"Paso 2: Ejecutando _service.EliminarCliente({clienteId})...");

            try
            {
                // Nota: Asegúrate que tu servicio lance InvalidOperationException. 
                // Si lanza otra, cambia el tipo aquí abajo.
                var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                {
                    await _service.EliminarCliente(clienteId);
                });

                _output.WriteLine($"✅ Éxito: El servicio bloqueó la eliminación.");
                _output.WriteLine($"Mensaje recibido: {excepcion.Message}");
            }
            catch (Exception ex)
            {
                _output.WriteLine($"❌ FALLO EL ASSERT: Se esperaba InvalidOperationException pero se obtuvo {ex.GetType().Name}");
                _output.WriteLine($"Mensaje del error real: {ex.Message}");
                throw;
            }
        }
        [Fact]

        public async Task ListarClientes_DebeRetornarListaDeClientes()
        {
            // Arrange
            var clientes = new List<Cliente>
    {
        new Cliente { Id = 1, NombreCompleto = "Cliente 1", Pedidos = new List<Pedido>() },
        new Cliente { Id = 2, NombreCompleto = "Cliente 2", Pedidos = new List<Pedido>() }
    };

            // CONVERTIR A IQUERYABLE EXPLÍCITAMENTE
            var clientesQueryable = clientes.AsQueryable();

            var clientesDTO = new List<ClienteDTO>
    {
        new ClienteDTO { Id = 1, NombreCompleto = "Cliente 1", TotalPedidos = 0 },
        new ClienteDTO { Id = 2, NombreCompleto = "Cliente 2", TotalPedidos = 0 }
    };

            // Asegúrate de que el parámetro coincida con la firma (si es null, usa It.IsAny o null según tu interfaz)
            _mockClienteRepo.Setup(r => r.Consultar(It.IsAny<Expression<Func<Cliente, bool>>>()))
                .ReturnsAsync(clientesQueryable); // Ahora sí coinciden los tipos Task<IQueryable<Cliente>>

            _mockMapper.Setup(m => m.Map<List<ClienteDTO>>(It.IsAny<List<Cliente>>()))
                .Returns(clientesDTO);

            // Act
            var resultado = await _service.ListarClientes();

            // Assert
            resultado.Should().NotBeNull();
            resultado.Should().HaveCount(2);
        }









        public class PedidoServiceTests
        {
            private readonly Mock<IGenericRepository<Pedido>> _mockPedidoRepo;
            private readonly Mock<IGenericRepository<DetallePedido>> _mockDetalleRepo;
            private readonly Mock<IMapper> _mockMapper;
            private readonly Mock<BusinessDBcontext> _mockContext;
            private readonly PedidoService _service;

            public PedidoServiceTests()
            {
                _mockPedidoRepo = new Mock<IGenericRepository<Pedido>>();
                _mockDetalleRepo = new Mock<IGenericRepository<DetallePedido>>();
                _mockMapper = new Mock<IMapper>();

                var options = new DbContextOptionsBuilder<BusinessDBcontext>()
                    .UseInMemoryDatabase(databaseName: "TestPedidoDB")
                    .Options;
                _mockContext = new Mock<BusinessDBcontext>(options);

                _service = new PedidoService(
                    _mockPedidoRepo.Object,
                    _mockDetalleRepo.Object,
                    _mockContext.Object,
                    _mockMapper.Object
                );
            }

 

            [Fact]
            public async Task CambiarEstado_DebeActualizarEstado_CuandoPedidoExiste()
            {
                // Arrange
                var pedidoId = 1;
                var nuevoEstado = "Completado";

                var pedido = new Pedido
                {
                    Id = pedidoId,
                    Estado = "Pendiente",
                    FechaCompletado = null
                };

                _mockPedidoRepo.Setup(r => r.Obtener(It.IsAny<System.Linq.Expressions.Expression<Func<Pedido, bool>>>()))
                    .ReturnsAsync(pedido);
                _mockPedidoRepo.Setup(r => r.Editar(It.IsAny<Pedido>())).ReturnsAsync(true);

                // Act
                var resultado = await _service.CambiarEstado(pedidoId, nuevoEstado);

                // Assert
                resultado.Should().BeTrue();
                pedido.Estado.Should().Be("Completado");
                pedido.FechaCompletado.Should().NotBeNull();
            }
            [Fact]
            public async Task GenerarNumeroOrden_DebeGenerarNumeroSecuencial()
            {
                // Arrange
                var anioActual = DateTime.UtcNow.Year;
                var pedidosExistentes = new List<Pedido>
                    {
                        new Pedido { Id = 1, NumeroOrden = $"ORD-{anioActual}-0001" },
                        new Pedido { Id = 2, NumeroOrden = $"ORD-{anioActual}-0002" }
                    };

                // CONVERSIÓN AQUÍ:
                var pedidosQueryable = pedidosExistentes.AsQueryable();

                _mockPedidoRepo.Setup(r => r.Consultar(It.IsAny<System.Linq.Expressions.Expression<Func<Pedido, bool>>>()))
                    .ReturnsAsync(pedidosQueryable); // Ahora los tipos coinciden perfectamente

                // Act
                var resultado = await _service.GenerarNumeroOrden();

                // Assert
                resultado.Should().Be($"ORD-{anioActual}-0003");
            }

            [Fact]
            public async Task ListarPedidosPorFiltro_DebeAplicarFiltros_CuandoSeProporcionan()
            {
                // Arrange
                var filtro = new PedidoFiltroDTO
                {
                    ClienteId = 1,
                    Estado = "Pendiente",
                    FechaInicio = DateTime.UtcNow.AddDays(-30)
                };

                            var pedidos = new List<Pedido>
                {
                    new Pedido
                    {
                        Id = 1,
                        ClienteId = 1,
                        Estado = "Pendiente",
                        FechaPedido = DateTime.UtcNow.AddDays(-5),
                        Cliente = new Cliente { NombreCompleto = "Cliente 1" },
                        Detalles = new List<DetallePedido>()
                    }
                };

                            // 1. CONVERSIÓN CRÍTICA: Convertir lista a IQueryable
                            var pedidosQueryable = pedidos.AsQueryable();

                            var pedidosDTO = new List<PedidoDTO>
                {
                    new PedidoDTO { Id = 1, ClienteId = 1, Estado = "Pendiente" }
                };

                // 2. CONFIGURACIÓN DEL MOCK: Usar It.IsAny para aceptar cualquier filtro que envíe el servicio
                _mockPedidoRepo.Setup(r => r.Consultar(It.IsAny<Expression<Func<Pedido, bool>>>()))
                    .ReturnsAsync(pedidosQueryable); // Ahora los tipos coinciden

                _mockMapper.Setup(m => m.Map<List<PedidoDTO>>(It.IsAny<List<Pedido>>()))
                    .Returns(pedidosDTO);

                // Act
                var resultado = await _service.ListarPedidosPorFiltro(filtro);

                // Assert
                resultado.Should().NotBeNull();
                resultado.Should().HaveCount(1);
                resultado.First().Estado.Should().Be("Pendiente");
            }
        }
    }
}
