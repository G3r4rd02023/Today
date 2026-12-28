import { apiFetch } from '../lib/api'

export const ESTADOS_PEDIDO = ['Pendiente', 'Pagado', 'Entregado'] as const

export type EstadoPedido = (typeof ESTADOS_PEDIDO)[number]

export type Pedido = {
  id: string
  cliente: string
  telefono: string
  monto: number
  estado: EstadoPedido
  fechaEntrega: string
  notas: string | null
  origen: string
  creadoEn: string
}

export type ListaPedidos = {
  pedidos: Pedido[]
  pagina: number
  tamanoPagina: number
  total: number
  totalPaginas: number
}

export type FiltrosPedidos = {
  estado: 'Todos' | EstadoPedido
  desde: string
  hasta: string
  q: string
  pagina: number
}

export function listarPedidos(filtros: FiltrosPedidos): Promise<ListaPedidos> {
  const parametros = new URLSearchParams({ pagina: String(filtros.pagina) })

  if (filtros.estado !== 'Todos') {
    parametros.set('estado', filtros.estado)
  }

  if (filtros.desde) {
    parametros.set('desde', filtros.desde)
  }

  if (filtros.hasta) {
    parametros.set('hasta', filtros.hasta)
  }

  if (filtros.q) {
    parametros.set('q', filtros.q)
  }

  return apiFetch<ListaPedidos>(`/pedidos?${parametros}`)
}

export type DatosPedido = {
  cliente: string
  telefono: string
  monto: number
  fechaEntrega: string
  notas: string | null
}

export type HistorialEstadoPedido = {
  id: string
  estadoAnterior: EstadoPedido
  estadoNuevo: EstadoPedido
  fecha: string
}

export type DetallePedido = Pedido & {
  historial: HistorialEstadoPedido[]
}

export function crearPedido(datos: DatosPedido, estado: EstadoPedido): Promise<Pedido> {
  return apiFetch<Pedido>('/pedidos', {
    method: 'POST',
    body: JSON.stringify({ ...datos, estado }),
  })
}

export function obtenerPedido(id: string): Promise<DetallePedido> {
  return apiFetch<DetallePedido>(`/pedidos/${id}`)
}

export function actualizarPedido(id: string, datos: DatosPedido): Promise<Pedido> {
  return apiFetch<Pedido>(`/pedidos/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function eliminarPedido(id: string): Promise<void> {
  return apiFetch<void>(`/pedidos/${id}`, { method: 'DELETE' })
}

export function cambiarEstadoPedido(id: string, estado: EstadoPedido): Promise<Pedido> {
  return apiFetch<Pedido>(`/pedidos/${id}/estado`, {
    method: 'PATCH',
    body: JSON.stringify({ estado }),
  })
}
