# Feature: Cuánto me deben — Cobros pendientes y recordatorio por WhatsApp

## 1. Objetivo
Mostrar cuánto dinero está por cobrar, listar los pedidos pendientes de pago ordenados por antigüedad o fecha de entrega, y permitir cobrar con un mensaje de WhatsApp prellenado o marcar el pedido como pagado.

## 2. Especificaciones técnicas
- **Rutas/Archivos afectados:**
  - `Today.Application`: casos de uso `ObtenerCobrosPendientes` y `GenerarMensajeCobro`; `IMensajeCobroBuilder` que rellena la plantilla.
  - `Today.API`: `GET /api/cobros/pendientes?orden=antiguedad|entrega`, `GET /api/cobros/resumen`.
  - Frontend: tarjeta "Total que te deben" en el panel, vista "Pendientes de Cobro", y función que abre `wa.me`.
- **Decisiones de diseño:**
  - "Pendiente de cobro" = pedidos en estado `Pendiente` (no entregados ni pagados). Un pedido `Pagado` o `Entregado` no cuenta.
  - Total mostrado con formato de la moneda de la tienda (`$ X.XXX,XX` según la moneda).
  - Enlace WhatsApp en el cliente: `https://wa.me/<teléfono>?text=<mensaje codificado>`; el teléfono ya viene sin signos.
  - La plantilla del mensaje es la del plan y se puede editar antes de enviar; no se guarda en el MVP.
- **Plantilla por defecto:**
  > "Hola [Cliente], te escribo de [Nombre de tu Tienda] para recordarte tu pedido por un monto de [Monto], con entrega programada para el [Fecha]. ¡Gracias!"
- **Lógica de negocio:**
  - Resumen: suma de `monto` y cantidad de pedidos en `Pendiente`.
  - Antigüedad = días desde `creado_en`; orden por `creado_en` ascendente.
  - Marcar como `Pagado` registra historial (feature_003).

## 3. Plan de implementación
1. [x] Implementar consultas de resumen y listado de pendientes en Application/Infrastructure.
2. [x] Implementar `IMensajeCobroBuilder` con la plantilla y escape correcto para URL.
3. [x] Exponer endpoints de cobros en Today.API.
4. [x] Construir tarjeta de total en el panel y la vista "Pendientes de Cobro" con orden y acciones.
5. [x] Implementar botón "Cobrar por WhatsApp" con mensaje editable en un diálogo, que abre `wa.me`.
6. [x] Conectar "Marcar pagado" al cambio de estado.
7. [x] Pruebas del total, del orden y del mensaje generado.

## 4. Criterios de aceptación
- [x] La tarjeta del panel muestra el total por cobrar y el número de pedidos pendientes de pago. *(Panel Hoy y vista de cobros consumen `/api/cobros/resumen`.)*
- [x] La vista de pendientes lista sólo pedidos en estado `Pendiente`, ordenados por antigüedad o fecha de entrega. *(Selector de orden conectado a `/api/cobros/pendientes`.)*
- [x] "Cobrar por WhatsApp" abre `wa.me/<teléfono>` con el mensaje prellenado con cliente, tienda, monto y fecha. *(Diálogo editable con enlace codificado.)*
- [x] El mensaje puede editarse antes de enviarse. *(Textarea dentro del diálogo.)*
- [x] "Marcar pagado" cambia el estado a `Pagado`, actualiza el total y deja registro en el historial. *(PATCH de estado y actualización optimista tras respuesta.)*
- [x] Con caracteres especiales o acentos en el nombre, el enlace de WhatsApp abre el mensaje correctamente. *(`encodeURIComponent` y pruebas del builder.)*
- [x] Con cero pendientes, la tarjeta muestra `$ 0` y un mensaje de estado vacío. *(Tarjeta y estado vacío de la vista.)*
- [x] Un usuario sólo ve cobros de su tienda. *(Aislamiento por `TiendaId` y pruebas de API/repositorio.)*

## 5. Fuera de alcance
- Integración con la API de WhatsApp Business (envío automático).
- Recordatorios programados o automáticos.
- Registro de pagos parciales.
- Pasarela de pagos.
