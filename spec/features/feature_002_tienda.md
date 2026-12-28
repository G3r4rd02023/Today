# Feature: Crear y configurar la tienda (onboarding)

## 1. Objetivo
Tras el primer registro, guiar al usuario para crear su negocio con los datos mínimos, y permitir editarlos después desde Configuración. Todo pedido y cobro pertenece a una tienda.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Domain`: entidad `Tienda` (`id`, `usuario_id`, `nombre`, `moneda`, `telefono_whatsapp`, `rubro`).
  - `Today.Domain`: enum/lista cerrada `Moneda` (`MXN`, `COP`, `ARS`, `USD`, `PEN`).
  - `Today.Domain`: value object `Telefono` en `Compartidos/` (formato internacional). Reutilizable por el teléfono del pedido en feature_003.
  - `Today.Application`: casos de uso `CrearTienda`, `ObtenerTienda`, `ActualizarTienda`; interfaz `ITiendaRepository`.
  - `Today.Infrastructure`: `TiendaConfiguration` (relación 1 a 1 con Usuario en el MVP).
  - `Today.API`: `POST /api/tiendas`, `GET /api/tiendas/mia`, `PUT /api/tiendas/mia`.
  - Frontend: pantalla "Crear Tienda" (onboarding) y sección Configuración.
- **Decisiones de diseño:**
  - Un usuario tiene una tienda en el MVP; la tienda se obtiene desde el usuario autenticado, nunca desde un id enviado por el cliente.
  - El teléfono se guarda en formato internacional (solo dígitos, con código de país).
  - `Telefono` acepta separadores comunes (`+`, espacios, paréntesis, puntos y guiones) y los quita al guardar; entre 8 y 15 dígitos. Cualquier otro carácter (letras incluidas) invalida el valor.
  - `Moneda` es un enum cuyos miembros son los códigos ISO en mayúsculas (`MXN`, `COP`…); se valida con `Enum.IsDefined`, así los códigos viajan tal cual en la API.
  - El rubro es texto libre opcional (hasta 80 caracteres); no hay lista fija en el MVP.
  - La moneda se fija al crear la tienda. Se puede cambiar desde Configuración sólo mientras la tienda no tenga pedidos; con el primer pedido queda fijada (los montos guardados no se convierten). Intentar cambiarla con pedidos existentes responde 409.
  - El rubro es texto libre opcional (hasta 80 caracteres); no hay lista fija en el MVP.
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
- [ ] Tras el primer login sin tienda, el usuario ve el onboarding y no el panel.
- [ ] El formulario exige nombre, teléfono y moneda; muestra errores en español junto al campo.
- [ ] El teléfono guardado contiene sólo dígitos con código de país.
- [ ] La moneda sólo admite MXN, COP, ARS, USD o PEN.
- [ ] La moneda no se puede cambiar una vez que la tienda tiene pedidos (responde 409).
- [ ] Al completar el onboarding, el usuario llega al panel principal con su tienda configurada.
- [ ] Desde Configuración se pueden editar los datos de la tienda y el cambio se refleja de inmediato.
- [ ] No es posible crear una segunda tienda para el mismo usuario (responde 409).
- [ ] Un usuario no puede leer ni editar la tienda de otro usuario.

## 5. Fuera de alcance
- Varias tiendas por usuario.
- Logo o imagen de la tienda.
- Horarios de atención y direcciones.
- Múltiples monedas en una misma tienda.
