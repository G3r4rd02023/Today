# Feature: Panel "Hoy" — Qué me toca entregar hoy

## 1. Objetivo
Dar al emprendedor, al abrir la app, el conteo de entregas de hoy y la lista de pedidos a entregar, indicando si ya están pagados, y permitir marcarlos como entregados en un toque.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Application`: casos de uso `ObtenerResumenHoy` y `MarcarPedidoEntregado` (reutiliza `CambiarEstadoPedido` de feature_003); servicio de fecha/zona horaria `IReloj`.
  - `Today.API`: `GET /api/panel/hoy` (devuelve `entregasHoy` con conteo y lista).
  - Frontend: pantalla "Panel Principal (Hoy)" con tarjeta de entregas, tarjeta de total por cobrar (feature_005) y lista del día.
- **Decisiones de diseño:**
  - "Hoy" se calcula en la zona horaria configurada en la tienda. La zona se persiste como identificador IANA (`TimeZoneId`); los instantes se guardan en UTC y `fecha_entrega` se compara con la fecha local de esa zona. Las tiendas nuevas usan `TODAY_DEFAULT_TIME_ZONE_ID`, cuyo valor predeterminado es `America/Mexico_City`.
  - La lista incluye pedidos `Pendiente` y `Pagado` con `fecha_entrega` = hoy; los `Entregado` aparecen atenuados o al final.
  - Indicador visual: `Pagado` (verde) o `Pendiente de cobro` (ámbar).
- **Lógica de negocio:**
  - Un pedido sin pagar puede marcarse como entregado; el sistema no bloquea la entrega, sólo la señala.
  - Ordenar por estado de cobro (pendientes primero) y luego por cliente.

## 3. Plan de implementación
1. [x] Resolver la decisión de zona horaria y registrarla.
2. [x] Implementar `IReloj` y la consulta de pedidos del día en Application/Infrastructure.
3. [x] Exponer `GET /api/panel/hoy` en Today.API.
4. [x] Construir el panel con tarjeta de conteo, lista del día y acceso directo a "Nuevo pedido".
5. [x] Conectar el botón "Entregado" al cambio de estado.
6. [x] Pruebas del cálculo de "hoy" con distintas zonas horarias.

## 4. Criterios de aceptación
- [ ] La tarjeta muestra el número de pedidos con entrega programada para hoy (`N pedidos`).
- [ ] La lista sólo incluye pedidos cuya `fecha_entrega` coincide con hoy en la zona de la tienda.
- [ ] Cada fila muestra claramente si está `Pagado` o `Pendiente` de cobro.
- [ ] El botón "Entregado" cambia el estado en un toque y la fila se actualiza sin recargar.
- [ ] El botón "Nuevo pedido" está visible en el panel y lleva al formulario.
- [ ] Al cambiar de día, el panel muestra las entregas del nuevo día.
- [ ] Un usuario sólo ve las entregas de su tienda.

## 5. Fuera de alcance
- Optimización de rutas de entrega.
- Notificaciones push de entregas.
- Asignación de repartidores.
- Entregas programadas para fechas distintas de hoy (se ven en la lista de pedidos).
