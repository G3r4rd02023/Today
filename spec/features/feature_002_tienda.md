# Feature: Crear y configurar la tienda (onboarding)

## 1. Objetivo
Tras el primer registro, guiar al usuario para crear su negocio con los datos mínimos, y permitir editarlos después desde Configuración. Todo pedido y cobro pertenece a una tienda.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Domain`: entidad `Tienda` (`id`, `usuario_id`, `nombre`, `moneda`, `telefono_whatsapp`, `rubro`).
  - `Today.Domain`: enum/lista cerrada `Moneda` (`L`, `MXN`, `USD`).
  - `Today.Domain`: value object `Telefono` en `Compartidos/` (formato internacional). Reutilizable por el teléfono del pedido en feature_003.
  - `Today.Application`: casos de uso `CrearTienda`, `ObtenerTienda`, `ActualizarTienda`; interfaz `ITiendaRepository`.
  - `Today.Infrastructure`: `TiendaConfiguration` (relación 1 a 1 con Usuario en el MVP).
  - `Today.API`: `POST /api/tiendas`, `GET /api/tiendas/mia`, `PUT /api/tiendas/mia`.
  - Frontend: pantalla "Crear Tienda" (onboarding) y sección Configuración.
- **Decisiones de diseño:**
  - Un usuario tiene una tienda en el MVP; la tienda se obtiene desde el usuario autenticado, nunca desde un id enviado por el cliente.
  - El teléfono se guarda en formato internacional (solo dígitos, con código de país).
  - `Telefono` acepta separadores comunes (`+`, espacios, paréntesis, puntos y guiones) y los quita al guardar; entre 8 y 15 dígitos. Cualquier otro carácter (letras incluidas) invalida el valor.
  - `Moneda` es un enum cerrado con los valores `L`, `MXN` y `USD` (decisión actualizada); se valida con `Enum.IsDefined` y los valores viajan tal cual en la API y en la base de datos.
  - El rubro es texto libre opcional (hasta 80 caracteres); no hay lista fija en el MVP.
  - La moneda se fija al crear la tienda. Se puede cambiar desde Configuración sólo mientras la tienda no tenga pedidos; con el primer pedido queda fijada (los montos guardados no se convierten). Intentar cambiarla con pedidos existentes responde 409.
  - `ITiendaRepository`: `ObtenerPorUsuarioIdAsync`, `ExistePorUsuarioIdAsync`, `TienePedidosAsync` y `AgregarAsync`. `TienePedidosAsync` devuelve `false` hasta que exista la tabla de pedidos (feature_003).
  - Los casos de uso reciben `usuarioId` como parámetro aparte de la solicitud; la solicitud es el cuerpo JSON y nunca incluye `usuarioId`.
  - `CrearTienda` lanza `ConflictoException` (409) si el usuario ya tiene tienda. `ObtenerTienda` y `ActualizarTienda` lanzan `NoEncontradoException` (404) si no la tiene; el handler de la API mapea esa excepción a 404.
  - La moneda se acepta sólo con el código ISO exacto en mayúsculas; valores numéricos o combinaciones que `Enum.TryParse` admitiría se rechazan con 400.
  - `ActualizarTienda` comprueba el conflicto de moneda antes de mutar la entidad; `Tienda.ActualizarDatos` valida todos los campos antes de asignarlos.
  - En EF Core: `Moneda` se guarda como texto (`HasConversion<string>()`, máximo 3), `TelefonoWhatsapp` como complex type en la columna homónima, índice único en `UsuarioId` y FK a `Usuarios` con borrado en cascada.
  - Migración `20261228214752_Tiendas` (aplicada en LocalDB): crea `Tiendas` y su índice único `IX_Tiendas_UsuarioId`; FK `FK_Tiendas_Usuarios_UsuarioId` con borrado en cascada.
  - `TiendasController` (`[Authorize]` a nivel de clase): `POST /api/tiendas` (201, 400, 409), `GET /api/tiendas/mia` (200, 404) y `PUT /api/tiendas/mia` (200, 400, 404, 409). El `usuarioId` se lee del claim `sub` del JWT; la solicitud nunca lo incluye. Sin token válido responde 401.
  - Frontend: `TiendaProvider` (bajo `RutaProtegida`) carga `GET /api/tiendas/mia`; un 404 se trata como "sin tienda", no como error. `RutaConTienda` redirige a `/onboarding` cuando no hay tienda y `RutaSinTienda` redirige a `/` cuando ya existe; un fallo de red muestra un mensaje con botón "Reintentar".
  - Frontend: `FormularioTienda` es compartido por onboarding y Configuración. Valida en cliente nombre (2 a 80), teléfono (8 a 15 dígitos tras quitar separadores; se envía limpio), moneda (`L`, `MXN`, `USD`) y rubro (hasta 80). El servidor sigue siendo la autoridad: sus errores (por ejemplo, 409 al cambiar la moneda con pedidos) se muestran en la alerta del formulario.
  - Frontend: `AppLayout` muestra el nombre de la tienda bajo "Today" y agrega "Configuración" a la navegación inferior.
  - Frontend: `Campo`, `CampoSelect` y el resto de campos generan un `id` HTML válido a partir de la etiqueta (sin espacios ni acentos) para asociar correctamente `label` e input.
- **Lógica de negocio:**
  - Nombre obligatorio (2 a 80 caracteres); rubro opcional; teléfono obligatorio; moneda obligatoria.
  - Un usuario sin tienda es redirigido al onboarding antes de ver el panel principal.

## 3. Plan de implementación
1. Resolver la decisión pendiente sobre moneda y registrarla en `stack.md`.
2. Crear entidad `Tienda`, enum `Moneda` y validaciones en Domain.
3. Implementar casos de uso y repositorio en Application/Infrastructure.
4. Migración EF Core para la tabla `Tiendas`.
5. Exponer endpoints en Today.API protegidos con autenticación.
6. Implementar onboarding y pantalla de Configuración en el frontend, con guardia de ruta.
7. Pruebas de validaciones y de la regla "un usuario, una tienda".

## 4. Criterios de aceptación
- [x] Tras el primer login sin tienda, el usuario ve el onboarding y no el panel.
- [x] El formulario exige nombre, teléfono y moneda; muestra errores en español junto al campo.
- [x] El teléfono guardado contiene sólo dígitos con código de país.
- [x] La moneda sólo admite L, MXN o USD.
- [ ] La moneda no se puede cambiar una vez que la tienda tiene pedidos (responde 409). *(Parcial: ver sección 6.)*
- [x] Al completar el onboarding, el usuario llega al panel principal con su tienda configurada.
- [x] Desde Configuración se pueden editar los datos de la tienda y el cambio se refleja de inmediato.
- [x] No es posible crear una segunda tienda para el mismo usuario (responde 409).
- [x] Un usuario no puede leer ni editar la tienda de otro usuario.

## 5. Fuera de alcance
- Varias tiendas por usuario.
- Logo o imagen de la tienda.
- Horarios de atención y direcciones.
- Múltiples monedas en una misma tienda.

## 6. Verificación (última revisión)

Resultado: **8 de 9 criterios cumplidos**. Queda uno parcial, pendiente de feature_003.

| # | Criterio | Estado | Evidencia |
|---|---|---|---|
| 1 | Tras el primer login sin tienda, ve el onboarding y no el panel | Cumplido | Prueba en navegador con API y LocalDB: cuenta creada por API (sin tienda) inicia sesión en `/login` → aterriza en `/onboarding`; navegar a `/` redirige a `/onboarding`. El mismo guard (`RutaConTienda`) actúa tras el registro. |
| 2 | El formulario exige nombre, teléfono y moneda con errores en español junto al campo | Cumplido | Prueba en navegador: envío vacío muestra "Escribe entre 2 y 80 caracteres.", "El teléfono es obligatorio." y "Elige una moneda."; teléfono inválido muestra el error de formato. |
| 3 | El teléfono guardado contiene sólo dígitos con código de país | Cumplido | Prueba en navegador: `+52 55 1234 5678` se guarda y se relee como `525512345678`. `TelefonoTests`, `CrearTiendaCasoDeUsoTests`, API `Crear_tienda_devuelve_201_con_los_datos_normalizados_y_los_persiste`. |
| 4 | La moneda sólo admite L, MXN o USD | Cumplido | `Moneda` cerrado y `MonedaParser`; `CrearTiendaCasoDeUsoTests` y `ActualizarTiendaCasoDeUsoTests` (válidas e inválidas); API `Crear_acepta_las_monedas_permitidas` y `Crear_con_datos_invalidos_devuelve_400_sin_guardar`; el select del frontend sólo ofrece las tres. |
| 5 | La moneda no se puede cambiar con pedidos (responde 409) | **Parcial** | Regla y conflicto cubiertos en `ActualizarTiendaCasoDeUsoTests` con el fake de pedidos, y `ExcepcionesHandler` mapea `ConflictoException` a 409. **Pendiente:** `TiendaRepository.TienePedidosAsync` devuelve `false` con un TODO hasta que feature_003 cree la tabla de pedidos, así que el 409 todavía no puede dispararse contra la API/SQLite; falta la prueba de integración. |
| 6 | Al completar el onboarding llega al panel principal con su tienda configurada | Cumplido | Prueba en navegador: al crear la tienda navega a `/` y la cabecera muestra "Tienda Prueba". |
| 7 | Desde Configuración se editan los datos y el cambio se refleja de inmediato | Cumplido | Prueba en navegador: guardar muestra "Cambios guardados.", actualiza cabecera y valores del formulario, y persiste tras recargar. API `Actualizar_tienda_devuelve_200_y_persiste_los_cambios`. |
| 8 | No es posible crear una segunda tienda para el mismo usuario (responde 409) | Cumplido | `No_permite_una_segunda_tienda_para_el_mismo_usuario`; API `Crear_una_segunda_tienda_devuelve_409_y_conserva_la_primera` (409, mensaje y una sola fila en la base). |
| 9 | Un usuario no puede leer ni editar la tienda de otro usuario | Cumplido | `ObtenerTiendaCasoDeUsoTests`, `ActualizarTiendaCasoDeUsoTests`; API `Cada_usuario_solo_ve_y_edita_su_propia_tienda` y `La_api_ignora_un_usuarioId_enviado_en_el_cuerpo`. |

### Pendiente para cerrar la feature
- **Criterio 5:** en feature_003, implementar `TiendaRepository.TienePedidosAsync` contra la tabla `Pedidos` (sustituir el TODO) y añadir una prueba de integración que confirme el 409 al cambiar la moneda con pedidos existentes y el 200 al editar otros datos manteniendo la moneda.

## 7. Cobertura de pruebas (paso 7)
- `Today.Domain.Tests` (nuevo proyecto, 44 pruebas):
  - `TiendaTests`: normalización de nombre, teléfono y rubro; límites de nombre (2–80) y rubro (80); rubro vacío → `null`; usuario vacío; moneda fuera del enum; `ActualizarDatos` valida todo antes de asignar (si un campo falla no cambia ninguno); `CambiarMoneda`.
  - `TelefonoTests`: formatos con separadores (`+`, espacios, paréntesis, puntos, guiones), límites de 8 y 15 dígitos, rechazo de letras, símbolos, dígitos no ASCII y longitudes fuera de rango.
- `Today.Application.Tests` (47 pruebas nuevas, con `FakeTiendaRepository` que permite marcar tiendas con pedidos):
  - `CrearTiendaCasoDeUsoTests`: creación y datos normalizados; monedas `L`, `MXN`, `USD`; rechazo de monedas inválidas (`mxn`, `EUR`, `1`, `0`, `2`, combinaciones) con el mensaje dinámico; validaciones de nombre, teléfono y rubro sin guardar; **regla un usuario, una tienda** (`ConflictoException` sin agregar ni guardar); usuarios distintos pueden crear su propia tienda.
  - `ObtenerTiendaCasoDeUsoTests`: devuelve la tienda del usuario; `NoEncontradoException` si no tiene; cada usuario ve sólo la suya.
  - `ActualizarTiendaCasoDeUsoTests`: actualización y normalización; quitar rubro; cambio de moneda sin pedidos; **cambio de moneda con pedidos → `ConflictoException` (409)** sin mutar la tienda ni guardar; editar otros datos con pedidos y la misma moneda sí se permite; 404 sin tienda; aislamiento entre usuarios; moneda inválida y datos inválidos no mutan ni guardan.
- `Today.API.Tests/TiendasEndpointsTests.cs` (26 pruebas nuevas, `WebApplicationFactory` + SQLite en memoria):
  - 401 sin token y con token inválido; 404 con motivo al consultar/actualizar sin tienda; 201 con datos normalizados y persistidos; monedas permitidas; **segunda tienda → 409** conservando la primera y con una sola fila en la base; 400 con motivo en nombre, moneda (`EUR`, `1`, `mxn`, vacía), teléfono y rubro, sin guardar; 200 al actualizar y persistencia; 400 al actualizar sin modificar la tienda; aislamiento entre dos usuarios (no ven ni editan la del otro y cada uno crea la suya); `usuarioId` enviado en el cuerpo se ignora.
- El 409 por cambio de moneda con pedidos está cubierto en Application con el fake; en API/SQLite todavía no puede dispararse porque `TiendaRepository.TienePedidosAsync` devuelve `false` hasta que feature_003 cree la tabla de pedidos. Al implementar feature_003 habrá que reemplazar el TODO del repositorio y añadir la prueba de integración correspondiente.
