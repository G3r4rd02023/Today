import { apiDownload, apiFetch } from '../lib/api'
import type { EstadoPedido, Pedido } from '../pedidos/pedidosApi'

export type FilaImportacion = {
  numeroFila: number
  cliente: string
  telefono: string
  monto: number
  estado: EstadoPedido
  fechaEntrega: string
}

export type ErrorImportacion = {
  numeroFila: number
  columna: string
  motivo: string
}

export type FilaImportacionConErrores = {
  numeroFila: number
  estado: string
  cliente: string
  monto: string
  telefono: string
  fechaEntrega: string
  errores: ErrorImportacion[]
}

export type ResultadoImportacion = {
  validas: FilaImportacion[]
  errores: ErrorImportacion[]
  filasConErrores: FilaImportacionConErrores[]
}

export type ConfirmacionImportacion = {
  cantidad: number
  pedidos: Pedido[]
}

export function descargarPlantilla(): Promise<Blob> {
  return apiDownload('/importacion/plantilla')
}

export function validarArchivoImportacion(archivo: File): Promise<ResultadoImportacion> {
  const formulario = new FormData()
  formulario.append('archivo', archivo)

  return apiFetch<ResultadoImportacion>('/importacion/validar', {
    method: 'POST',
    body: formulario,
  })
}

export function confirmarImportacion(filas: FilaImportacion[]): Promise<ConfirmacionImportacion> {
  return apiFetch<ConfirmacionImportacion>('/importacion/confirmar', {
    method: 'POST',
    body: JSON.stringify({ filas }),
  })
}
