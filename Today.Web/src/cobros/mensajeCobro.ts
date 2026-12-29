import type { Pedido } from '../pedidos/pedidosApi'
import { formatearMonto } from '../pedidos/formato'

export function construirMensajeCobro(pedido: Pedido, nombreTienda: string, moneda: string): string {
  return `Hola ${pedido.cliente}, te escribo de ${nombreTienda} para recordarte tu pedido por un monto de ${formatearMonto(pedido.monto, moneda)}, con entrega programada para el ${formatearFechaLarga(pedido.fechaEntrega)}. ¡Gracias!`
}

export function construirUrlWhatsApp(pedido: Pedido, mensaje: string): string {
  return `https://wa.me/${pedido.telefono}?text=${encodeURIComponent(mensaje)}`
}

function formatearFechaLarga(fechaIso: string): string {
  const [anio, mes, dia] = fechaIso.split('-').map(Number)

  return new Date(anio, mes - 1, dia).toLocaleDateString('es-MX', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  })
}
