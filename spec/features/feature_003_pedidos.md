# Feature: Pedidos — CRUD manual, listado, filtros y cambio de estado

## 1. Objetivo
Registrar pedidos manualmente en menos de 20 segundos, listarlos con búsqueda y filtros, editarlos, y cambiar su estado en un toque. Es la base de las features de entregas, cobros e importación.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Domain`: entidad `Pedido` (`id`, `tienda_id`, `cliente_nombre`, `telefono`, `monto`, `estado`, `fecha_entrega`, `notas`, `origen`, `creado_en`); enums `EstadoPedido` (`Pendiente`, `Pagado`, `Entregado`) y `OrigenPedido` (`Manual`, `Excel`).
  - `Today.Domain`: entidad `HistorialEstadoPedido` (`pedido_id`, `estado_anterior`, `estado_nuevo`, `fecha`).
  - `Today.Application`: casos de uso `CrearPedido`, `ObtenerPedido`, `ListarPedidos`, `ActualizarPedido`, `CambiarEstadoPedido`, `EliminarPedido`; interfaz `IPedidoRepository`.
  - `Today.Infrastructure`: `PedidoConfiguration`, índices por `tienda_id` + `estado`, `tienda_id` + `fecha_entrega`, y búsqueda por `cliente_nombre` / `telefono`.
  - `Today.API`: `GET /api/pedidos?estado=&desde=&hasta=&q=&pagina=`, `POST /api/pedidos`, `GET /api/pedidos/{id}`, `PUT /api/pedidos/{id}`, `PATCH /api/pedidos/{id}/estado`, `DELETE /api/pedidos/{id}`.
  - Frontend: pantallas "Lista de Pedidos", "Nuevo Pedido" (pestaña manual) y "Detalle del Pedido".
- **Decisiones de diseño:**
  - Todas las consultas filtran por la tienda del usuario autenticado.
  - `fecha_entrega` es `date`; la hora no existe en el modelo.
  - Los cambios de estado se registran en `HistorialEstadoPedido`.
  - Eliminar es borrado lógico (`eliminado_en`) para no perder el historial.
  - Selector de fecha con accesos rápidos: *Hoy*, *Mañana*, *Elegir fecha*.
- **Lógica de negocio:**
  - Obligatorios: `estado`, `cliente`, `monto` (> 0, máximo 2 decimales), `teléfono` (con código de país, 8 a 15 dígitos), `fecha_entrega`.
  - Estado inicial por defecto: `Pendiente`.
  - Transiciones libres entre los tres estados (cambio en 1 toque), con registro en historial.
  - Búsqueda por nombre o teléfono, sin distinguir mayúsculas ni acentos.

## 3. Plan de implementación
1. Crear entidades y enums en Domain, con validaciones de monto, teléfono y fecha.
2. Implementar casos de uso CRUD y cambio de estado en Application.
3. Configurar EF Core, índices y migración de `Pedidos` e `HistorialEstadoPedido` en Infrastructure.
4. Exponer endpoints en Today.API con paginación y filtros combinables.
5. Construir lista con buscador, chips de filtro por estado, rango de fechas y cambio de estado en la fila.
6. Construir formulario de nuevo pedido (menos de 20 segundos) y pantalla de detalle con historial.
7. Pruebas de validación, filtros y registro de historial.

## 4. Criterios de aceptación
- [ ] Un pedido con los cinco campos obligatorios válidos se crea y aparece en la lista.
- [ ] Con un formulario completo el registro se realiza en menos de 20 segundos (medido en móvil).
- [ ] El teléfono sin código de país o con longitud inválida muestra error y no se guarda.
- [ ] El monto menor o igual a cero se rechaza.
- [ ] La lista permite filtrar por `Todos`, `Pendiente`, `Pagado` y `Entregado`, y combinar con rango de fechas y búsqueda.
- [ ] Cambiar el estado desde la lista o el detalle requiere un toque y se refleja al instante.
- [ ] Cada cambio de estado crea una entrada en el historial visible en el detalle.
- [ ] Un usuario nunca ve ni modifica pedidos de otra tienda (responde 404).
- [ ] Eliminar un pedido lo oculta de las listas pero conserva su historial.
- [ ] Tests de validación, filtros y historial pasan.

## 5. Fuera de alcance
- Importación desde Excel/CSV (feature_006).
- Vistas de "Entregas de hoy" y "Cuánto me deben" (features 004 y 005).
- Productos, cantidades y catálogo (Fase 2).
- Múltiples ítems por pedido en el MVP.
