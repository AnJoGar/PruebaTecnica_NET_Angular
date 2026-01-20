using Auth.Microservice; // Esto es vital
using Auth.Microservice.DTO;
using Business.Microservice;
using Business.Microservice.DTO;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestPlatform.Utilities;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;


namespace Microservices.Integration.Test
{


    /// <summary>
    /// Pruebas de integración entre el microservicio de Auth y Business
    /// Simula flujos completos de negocio
    /// </summary>
    public class MicroservicesIntegrationTests : IClassFixture<WebApplicationFactory<IAuthMarker>>,
IClassFixture<WebApplicationFactory<IBusinessMarker>>
    {
        private readonly HttpClient _authClient;
        private readonly HttpClient _businessClient;
        private string _token;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly ITestOutputHelper _output;

        public MicroservicesIntegrationTests(
               WebApplicationFactory<IAuthMarker> authFactory,
            WebApplicationFactory<IBusinessMarker> businessFactory,
            ITestOutputHelper output)
        {
            _authClient = authFactory.CreateClient();
            _businessClient = businessFactory.CreateClient();
            _output = output; // Asignar
            _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            _jsonOptions.Converters.Add(new BooleanConverter());
        }

        /// <summary>
        /// Flujo completo: Registro → Login → Crear Cliente → Crear Pedido
        /// </summary>
        [Fact]
        public async Task FlujoCompleto_RegistroLoginCrearClienteYPedido_DeDebeSerExitoso()
        {
            _output.WriteLine("=== INICIANDO FLUJO COMPLETO ===");

            // 1. REGISTRO
            var nuevoUsuario = new UsuarioDTO
            {
                NombreApellidos = "Usuario Test Integration",
                Correo = $"test.integration.{Guid.NewGuid()}@test.com",
                Clave = "Password123!",
                RolId = 1,
                EsActivo = 1
            };

            var registroResponse = await _authClient.PostAsJsonAsync("/api/Usuario/Guardar", nuevoUsuario);
            string rawRegistro = await registroResponse.Content.ReadAsStringAsync();
            _output.WriteLine($"1. Registro - Status: {registroResponse.StatusCode}, JSON: {rawRegistro}");

            var registroResult = await registroResponse.Content.ReadFromJsonAsync<Response<UsuarioDTO>>(_jsonOptions);
            registroResult.status.Should().BeTrue($"Error en Registro: {registroResult.msg}");

            // 2. LOGIN
            var login = new LoginDTO { Correo = nuevoUsuario.Correo, Clave = nuevoUsuario.Clave };
            var loginResponse = await _authClient.PostAsJsonAsync("/api/Usuario/IniciarSesion", login);
            string rawLogin = await loginResponse.Content.ReadAsStringAsync();
            _output.WriteLine($"2. Login - Status: {loginResponse.StatusCode}, JSON: {rawLogin}");

            var loginResult = await loginResponse.Content.ReadFromJsonAsync<Response<SesionDTO>>(_jsonOptions);
            _token = loginResult.value.Token;
            // Generamos un documento único para evitar el error "El documento ya está registrado"
            var documentoUnico = DateTime.Now.Ticks.ToString().Substring(0, 10);
            // 3. CREAR CLIENTE
            // 3. CREAR CLIENTE (Actualizado con campos obligatorios)
            var nuevoCliente = new ClienteCreateUpdateDTO
            {
                NombreCompleto = "Test Integration",
                Correo = $"c{Guid.NewGuid()}@t.com",
                Telefono = "0991234567",    // AGREGADO
                Direccion = "Calle Falsa 123", // AGREGADO
                Documento = documentoUnico,    // AGREGADO
                EsActivo = true
            };
            _businessClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            var clienteResponse = await _businessClient.PostAsJsonAsync("/api/Cliente/Guardar", nuevoCliente);
            string rawCliente = await clienteResponse.Content.ReadAsStringAsync();
            _output.WriteLine($"3. Crear Cliente - Status: {clienteResponse.StatusCode}, JSON: {rawCliente}");

            var clienteResult = await clienteResponse.Content.ReadFromJsonAsync<Response<ClienteDTO>>(_jsonOptions);
            clienteResult.status.Should().BeTrue($"Error al crear cliente: {clienteResult.msg}");

            // 4. CREAR PEDIDO (Asegurando campos requeridos: Descripcion y NumeroOrden)
            var nuevoPedido = new PedidoCreateUpdateDTO
            {
                ClienteId = clienteResult.value.Id,
                Estado = "Pendiente",
                Descripcion = "Compra de prueba flujo completo", // REQUERIDO
                NumeroOrden = $"ORD-{Guid.NewGuid().ToString().Substring(0, 8)}", // REQUERIDO
                Detalles = new List<DetallePedidoCreateDTO> {
            new DetallePedidoCreateDTO { Producto = "Laptop", Cantidad = 1, PrecioUnitario = 800 }
        }
            };

            var pedidoResponse = await _businessClient.PostAsJsonAsync("/api/Pedido/Registrar", nuevoPedido);
            string rawPedido = await pedidoResponse.Content.ReadAsStringAsync();
            _output.WriteLine($"4. Crear Pedido - Status: {pedidoResponse.StatusCode}, JSON: {rawPedido}");

            var pedidoResult = await pedidoResponse.Content.ReadFromJsonAsync<Response<PedidoDTO>>(_jsonOptions);

            // Verificación final
            pedidoResult.status.Should().BeTrue($"Error al registrar pedido: {pedidoResult.msg}. JSON: {rawPedido}");
            pedidoResult.value.Id.Should().BeGreaterThan(0);

            _output.WriteLine("=== FLUJO COMPLETO FINALIZADO CON ÉXITO ===");
        }


        /// <summary>
        /// Prueba que las rutas protegidas requieren autenticación
        /// </summary>
        [Fact]
        public async Task AccesoSinToken_DebeRetornarUnauthorized()
        {
            // Intentar acceder a una ruta protegida sin token
            var response = await _businessClient.GetAsync("/api/Cliente/Lista");

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        /// <summary>
        /// Prueba que no se puede crear un pedido para un cliente inexistente
        [Fact]
        public async Task CrearPedido_ClienteInexistente_DebeRetornarError()
        {
            // 1. Obtener token
            await ObtenerTokenValido();

            var pedidoInvalido = new PedidoCreateUpdateDTO
            {
                ClienteId = 99999, // ID que no debería existir
                Estado = "Pendiente",
                Descripcion = "Pedido de prueba de integración",
                NumeroOrden = "ORD-TEST-001",
                Detalles = new List<DetallePedidoCreateDTO>
        {
            new DetallePedidoCreateDTO { Producto = "Test", Cantidad = 1, PrecioUnitario = 100 }
        }
            };

            _businessClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

            // 2. Realizar la petición
            var response = await _businessClient.PostAsJsonAsync("/api/Pedido/Registrar", pedidoInvalido);

            // 3. LOG DEL CONTENIDO CRUDO (Para ver qué envía la API antes de procesarlo)
            string rawJsonResponse = await response.Content.ReadAsStringAsync();
            _output.WriteLine("--- DIAGNÓSTICO DE RESPUESTA ---");
            _output.WriteLine($"Status Code: {response.StatusCode}");
            _output.WriteLine($"JSON Recibido: {rawJsonResponse}");
            _output.WriteLine("--------------------------------");

            // 4. Deserializar usando tus opciones
            var result = await response.Content.ReadFromJsonAsync<Response<PedidoDTO>>(_jsonOptions);

            // 5. Verificación con mensaje de error dinámico
            result.status.Should().BeFalse(
                $"La API devolvió exitoso (status:true) pero el cliente 99999 no existe. " +
                $"El objeto devuelto tiene ID de pedido: {result.value?.Id}");

            result.msg.Should().Contain("cliente", "Porque el mensaje de error debería mencionar que el cliente no existe");
        }

        /// <summary>
        /// Prueba el flujo de cambio de estado de un pedido

        /// <summary>
        /// Prueba el dashboard de estadísticas
        /// </summary>
        [Fact]
        public async Task ObtenerEstadisticas_DebeRetornarDatosCorrectos()
        {
            await ObtenerTokenValido();

            _businessClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _token);

            var response = await _businessClient.GetAsync("/api/Dashboard/Resumen");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var result = await response.Content.ReadFromJsonAsync<Response<EstadisticasDTO>>();
            result.status.Should().BeTrue();
            result.value.Should().NotBeNull();
            result.value.TotalPedidos.Should().BeGreaterThanOrEqualTo(0);
            result.value.ClientesActivos.Should().BeGreaterThanOrEqualTo(0);
        }



        // ============================================================
        // MÉTODOS AUXILIARES
        // ============================================================

        private async Task ObtenerTokenValido()
        {
            var usuario = new UsuarioDTO
            {
                NombreApellidos = "Admin Test",
                Correo = $"admin.{Guid.NewGuid()}@test.com",
                Clave = "Admin123!",
                RolId = 1,
                EsActivo = 1
            };

            await _authClient.PostAsJsonAsync("/api/Usuario/Guardar", usuario);

            var login = new LoginDTO
            {
                Correo = usuario.Correo,
                Clave = usuario.Clave
            };

            var loginResponse = await _authClient.PostAsJsonAsync("/api/Usuario/IniciarSesion", login);
            var loginResult = await loginResponse.Content.ReadFromJsonAsync<Response<SesionDTO>>();
            _token = loginResult.value.Token;
        }



        /// <summary>
        /// Clase helper para las respuestas de la API
        /// </summary>
        public class Response<T>
        {
            public bool status { get; set; }
            public T value { get; set; }
            public string msg { get; set; }
        }

        public class BooleanConverter : System.Text.Json.Serialization.JsonConverter<bool>
        {
            public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                return reader.TokenType switch
                {
                    JsonTokenType.True => true,
                    JsonTokenType.False => false,
                    JsonTokenType.Number => reader.GetInt32() != 0, // 1 es true, 0 es false
                    JsonTokenType.String => bool.TryParse(reader.GetString(), out var b) ? b :
                                            reader.GetString() == "1",
                    _ => throw new JsonException($"No se puede convertir {reader.TokenType} a Boolean.")
                };
            }

            public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
            {
                writer.WriteBooleanValue(value);
            }
        }
    }
}
