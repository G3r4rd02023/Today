import { apiFetch } from '../lib/api'
import type { Pedido } from '../pedidos/pedidosApi'

export type OrdenCobros = 'antiguedad' | 'entrega'

export type ResumenCobros = {
  total: number
  cantidad: number
}

export type CobrosPendientes = {
  pedidos: Pedido[]
}

export function obtenerResumenCobros(): Promise<ResumenCobros> {
  return apiFetch<ResumenCobros>('/cobros/resumen')
}

export function listarCobrosPendientes(orden: OrdenCobros): Promise<CobrosPendientes> {
  return apiFetch<CobrosPendientes>(`/cobros/pendientes?orden=${orden}`)
}
