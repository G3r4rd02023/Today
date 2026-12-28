import type { DatosPedido } from './pedidosApi'

export type ValoresPedido = {
  cliente: string
  telefono: string
  monto: string
  fechaEntrega: string
  notas: string
}

export type ErroresPedido = Partial<Record<keyof ValoresPedido, string>>

const LONGITUD_MINIMA_CLIENTE = 2
const LONGITUD_MAXIMA_CLIENTE = 80
const LONGITUD_MAXIMA_NOTAS = 500
const SEPARADORES_TELEFONO = /[\s()+\-.]/g
const FORMATO_TELEFONO = /^\d{8,15}$/
const FORMATO_MONTO = /^\d+(\.\d{1,2})?$/
const FORMATO_FECHA = /^\d{4}-\d{2}-\d{2}$/

export function limpiarTelefono(texto: string): string {
  return texto.replace(SEPARADORES_TELEFONO, '')
}

function normalizarMonto(texto: string): string {
  return texto.trim().replace(',', '.')
}

export function validarPedido(valores: ValoresPedido): ErroresPedido {
  const errores: ErroresPedido = {}
  const cliente = valores.cliente.trim()

  if (cliente.length < LONGITUD_MINIMA_CLIENTE || cliente.length > LONGITUD_MAXIMA_CLIENTE) {
    errores.cliente = `Escribe entre ${LONGITUD_MINIMA_CLIENTE} y ${LONGITUD_MAXIMA_CLIENTE} caracteres.`
  }

  const telefono = limpiarTelefono(valores.telefono.trim())

  if (telefono.length === 0) {
    errores.telefono = 'El teléfono es obligatorio.'
  } else if (!FORMATO_TELEFONO.test(telefono)) {
    errores.telefono = 'Escribe un teléfono con código de país, de 8 a 15 dígitos. Ej.: +52 55 1234 5678.'
  }

  const monto = normalizarMonto(valores.monto)

  if (monto.length === 0) {
    errores.monto = 'El monto es obligatorio.'
  } else if (!FORMATO_MONTO.test(monto)) {
    errores.monto = 'Escribe un monto con máximo dos decimales y sin separadores de miles. Ej.: 1200.50.'
  } else if (Number(monto) <= 0) {
    errores.monto = 'El monto debe ser mayor que cero.'
  }

  if (!FORMATO_FECHA.test(valores.fechaEntrega)) {
    errores.fechaEntrega = 'Elige la fecha de entrega.'
  }

  if (valores.notas.trim().length > LONGITUD_MAXIMA_NOTAS) {
    errores.notas = `Las notas no pueden superar ${LONGITUD_MAXIMA_NOTAS} caracteres.`
  }

  return errores
}

export function aDatosPedido(valores: ValoresPedido): DatosPedido {
  const notas = valores.notas.trim()

  return {
    cliente: valores.cliente.trim(),
    telefono: limpiarTelefono(valores.telefono.trim()),
    monto: Number(normalizarMonto(valores.monto)),
    fechaEntrega: valores.fechaEntrega,
    notas: notas.length > 0 ? notas : null,
  }
}
