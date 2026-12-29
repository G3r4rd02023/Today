import { apiFetch } from '../lib/api'
import type { Pedido } from '../pedidos/pedidosApi'

export type EntregasHoy = {
  total: number
  pedidos: Pedido[]
}

export type ResumenHoy = {
  entregasHoy: EntregasHoy
}

export function obtenerResumenHoy(): Promise<ResumenHoy> {
  return apiFetch<ResumenHoy>('/panel/hoy')
}
