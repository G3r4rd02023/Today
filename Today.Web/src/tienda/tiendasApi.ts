import { apiFetch } from '../lib/api'

export const MONEDAS = ['L', 'MXN', 'USD'] as const

export type Moneda = (typeof MONEDAS)[number]

export type Tienda = {
  id: string
  nombre: string
  moneda: Moneda
  telefonoWhatsapp: string
  rubro: string | null
}

export type DatosTienda = {
  nombre: string
  moneda: Moneda
  telefonoWhatsapp: string
  rubro: string | null
}

export function obtenerMiTienda(): Promise<Tienda> {
  return apiFetch<Tienda>('/tiendas/mia')
}

export function crearTienda(datos: DatosTienda): Promise<Tienda> {
  return apiFetch<Tienda>('/tiendas', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function actualizarTienda(datos: DatosTienda): Promise<Tienda> {
  return apiFetch<Tienda>('/tiendas/mia', {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}
