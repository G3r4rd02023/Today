import { useState } from 'react'
import type { ChangeEvent } from 'react'
import { Alerta } from './formulario'
import {
  confirmarImportacion,
  descargarPlantilla,
  validarArchivoImportacion,
} from '../importacion/importacionApi'
import type {
  FilaImportacion,
  FilaImportacionConErrores,
  ResultadoImportacion,
} from '../importacion/importacionApi'
import { mensajeDeError } from '../lib/api'
import { validarPedido } from '../pedidos/validacionPedido'
import type { EstadoPedido } from '../pedidos/pedidosApi'
import { ESTADOS_PEDIDO } from '../pedidos/pedidosApi'

const TAMANO_MAXIMO = 5 * 1024 * 1024

type Props = {
  onCancelar: () => void
}

export function ImportarPedidosPanel({ onCancelar }: Props) {
  const [resultado, setResultado] = useState<ResultadoImportacion | null>(null)
  const [archivo, setArchivo] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)
  const [confirmando, setConfirmando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [excluidas, setExcluidas] = useState<Set<number>>(new Set())

  async function descargar() {
    setError(null)
    try {
      const contenido = await descargarPlantilla()
      const url = URL.createObjectURL(contenido)
      const enlace = document.createElement('a')
      enlace.href = url
      enlace.download = 'plantilla_pedidos.csv'
      enlace.click()
      URL.revokeObjectURL(url)
    } catch (err) {
      setError(mensajeDeError(err))
    }
  }

  async function seleccionarArchivo(evento: ChangeEvent<HTMLInputElement>) {
    const seleccionado = evento.target.files?.[0]
    evento.target.value = ''
    if (!seleccionado) return

    if (seleccionado.size > TAMANO_MAXIMO) {
      setError('El archivo no puede superar 5 MB.')
      return
    }

    setCargando(true)
    setResultado(null)
    setExcluidas(new Set())
    setArchivo(seleccionado.name)
    setError(null)

    try {
      setResultado(await validarArchivoImportacion(seleccionado))
    } catch (err) {
      setError(mensajeDeError(err))
      setArchivo(null)
    } finally {
      setCargando(false)
    }
  }

  function actualizarFilaConError(numeroFila: number, cambios: Partial<FilaImportacionConErrores>) {
    setResultado((previo) =>
      previo
        ? {
            ...previo,
            filasConErrores: previo.filasConErrores.map((fila) =>
              fila.numeroFila === numeroFila ? { ...fila, ...cambios } : fila,
            ),
          }
        : previo,
    )
  }

  function excluirFila(fila: FilaImportacionConErrores) {
    setExcluidas((previas) => new Set(previas).add(fila.numeroFila))
    setResultado((previo) =>
      previo
        ? {
            ...previo,
            errores: previo.errores.filter((errorFila) => errorFila.numeroFila !== fila.numeroFila),
            filasConErrores: previo.filasConErrores.filter((errorFila) => errorFila.numeroFila !== fila.numeroFila),
          }
        : previo,
    )
  }

  function corregirFila(fila: FilaImportacionConErrores) {
    const errores = validarPedido({
      cliente: fila.cliente,
      telefono: fila.telefono,
      monto: fila.monto,
      fechaEntrega: fila.fechaEntrega,
      notas: '',
    })
    const estado = fila.estado.trim() === '' ? 'Pendiente' : fila.estado.trim()

    if (Object.keys(errores).length > 0 || !ESTADOS_PEDIDO.includes(estado as EstadoPedido)) {
      setError(`La fila ${fila.numeroFila} todavía tiene errores. Corrige los campos marcados.`)
      return
    }

    const valida: FilaImportacion = {
      numeroFila: fila.numeroFila,
      cliente: fila.cliente.trim(),
      telefono: fila.telefono.replace(/[\s()+.-]/g, ''),
      monto: Number(fila.monto.replace(',', '.')),
      estado: estado as EstadoPedido,
      fechaEntrega: fila.fechaEntrega,
    }

    setResultado((previo) =>
      previo
        ? {
            ...previo,
            validas: [...previo.validas, valida],
            errores: previo.errores.filter((errorFila) => errorFila.numeroFila !== fila.numeroFila),
            filasConErrores: previo.filasConErrores.filter((errorFila) => errorFila.numeroFila !== fila.numeroFila),
          }
        : previo,
    )
    setError(null)
  }

  async function confirmar() {
    if (!resultado || resultado.validas.length === 0) return

    setConfirmando(true)
    setError(null)
    try {
      await confirmarImportacion(resultado.validas)
      onCancelar()
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setConfirmando(false)
    }
  }

  const filasConError = resultado?.filasConErrores.filter((fila) => !excluidas.has(fila.numeroFila)) ?? []
  const filasValidas = resultado?.validas ?? []

  return (
    <div className="space-y-5">
      {error && <Alerta tipo="error">{error}</Alerta>}

      <div className="rounded-2xl bg-slate-50 p-4 ring-1 ring-slate-200">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h3 className="font-semibold text-slate-900">Importar pedidos</h3>
            <p className="mt-1 text-sm text-slate-500">Usa la plantilla CSV o un archivo XLSX de hasta 5 MB.</p>
          </div>
          <button
            type="button"
            onClick={descargar}
            className="min-h-11 rounded-xl px-4 py-2 text-sm font-semibold text-emerald-700 ring-1 ring-emerald-200 transition hover:bg-emerald-50 focus:outline-none focus:ring-2 focus:ring-emerald-300"
          >
            Descargar plantilla
          </button>
        </div>

        <label className="mt-4 block cursor-pointer rounded-xl border border-dashed border-slate-300 bg-white p-4 text-center transition hover:border-emerald-400 hover:bg-emerald-50/30">
          <span className="block text-sm font-semibold text-slate-800">
            {cargando ? 'Validando archivo…' : archivo ?? 'Seleccionar archivo CSV o XLSX'}
          </span>
          <span className="mt-1 block text-xs text-slate-500">La validación no guarda pedidos.</span>
          <input
            type="file"
            accept=".csv,.xlsx,text/csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            className="sr-only"
            disabled={cargando}
            onChange={seleccionarArchivo}
          />
        </label>
      </div>

      {resultado && (
        <>
          <div className="grid gap-3 sm:grid-cols-3">
            <div className="rounded-2xl bg-emerald-50 p-4 ring-1 ring-emerald-200">
              <p className="text-sm text-emerald-800">Filas válidas</p>
              <p className="mt-1 text-3xl font-semibold tabular-nums text-emerald-950">{filasValidas.length}</p>
            </div>
            <div className="rounded-2xl bg-red-50 p-4 ring-1 ring-red-200">
              <p className="text-sm text-red-800">Con errores</p>
              <p className="mt-1 text-3xl font-semibold tabular-nums text-red-950">{filasConError.length}</p>
            </div>
            <div className="rounded-2xl bg-slate-100 p-4 ring-1 ring-slate-200">
              <p className="text-sm text-slate-600">Excluidas</p>
              <p className="mt-1 text-3xl font-semibold tabular-nums text-slate-950">{excluidas.size}</p>
            </div>
          </div>

          {filasValidas.length > 0 && (
            <section className="space-y-3">
              <h3 className="text-lg font-semibold text-slate-900">Filas listas para importar</h3>
              <ul className="space-y-2">
                {filasValidas.map((fila) => (
                  <li key={fila.numeroFila} className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-emerald-50/60 p-3 ring-1 ring-emerald-100">
                    <span className="text-sm text-slate-800">
                      <strong>Fila {fila.numeroFila}:</strong> {fila.cliente}
                    </span>
                    <span className="text-sm font-medium text-slate-700">
                      {fila.estado} · {fila.fechaEntrega} · {fila.monto}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          )}

          {filasConError.length > 0 && (
            <section className="space-y-3">
              <div>
                <h3 className="text-lg font-semibold text-slate-900">Revisa las filas con errores</h3>
                <p className="mt-1 text-sm text-slate-500">Corrige los campos y pulsa “Revalidar”, o excluye la fila.</p>
              </div>
              {filasConError.map((fila) => (
                <div key={fila.numeroFila} className="space-y-3 rounded-2xl bg-red-50/60 p-4 ring-1 ring-red-200">
                  <div className="flex items-center justify-between gap-3">
                    <p className="font-semibold text-red-950">Fila {fila.numeroFila}</p>
                    <button
                      type="button"
                      onClick={() => excluirFila(fila)}
                      className="text-sm font-semibold text-slate-600 underline-offset-2 hover:text-slate-900 hover:underline"
                    >
                      Excluir fila
                    </button>
                  </div>
                  <div className="grid gap-3 sm:grid-cols-2">
                    {([
                      ['cliente', 'Cliente', fila.cliente],
                      ['telefono', 'Teléfono', fila.telefono],
                      ['monto', 'Monto', fila.monto],
                      ['fechaEntrega', 'Fecha (AAAA-MM-DD)', fila.fechaEntrega],
                      ['estado', 'Estado', fila.estado],
                    ] as const).map(([campo, etiqueta, valor]) => (
                      <label key={campo} className="space-y-1">
                        <span className="text-xs font-semibold text-slate-700">{etiqueta}</span>
                        {campo === 'estado' ? (
                          <select
                            value={valor}
                            onChange={(event) => actualizarFilaConError(fila.numeroFila, { estado: event.target.value })}
                            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
                          >
                            <option value="">Pendiente</option>
                            {ESTADOS_PEDIDO.map((estado) => <option key={estado} value={estado}>{estado}</option>)}
                          </select>
                        ) : (
                          <input
                            value={valor}
                            onChange={(event) => actualizarFilaConError(fila.numeroFila, { [campo]: event.target.value })}
                            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
                          />
                        )}
                      </label>
                    ))}
                  </div>
                  <ul className="space-y-1 text-sm text-red-800">
                    {fila.errores.map((errorFila) => (
                      <li key={`${errorFila.columna}-${errorFila.motivo}`}>{errorFila.columna}: {errorFila.motivo}</li>
                    ))}
                  </ul>
                  <button
                    type="button"
                    onClick={() => corregirFila(fila)}
                    className="min-h-11 rounded-xl bg-slate-900 px-4 py-2 text-sm font-semibold text-white hover:bg-slate-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2"
                  >
                    Revalidar fila
                  </button>
                </div>
              ))}
            </section>
          )}

          <div className="flex flex-col-reverse gap-3 border-t border-slate-200 pt-5 sm:flex-row sm:justify-end">
            <button type="button" onClick={onCancelar} className="rounded-xl px-4 py-2.5 text-sm font-semibold text-slate-600 hover:bg-slate-100">
              Cancelar
            </button>
            <button
              type="button"
              onClick={confirmar}
              disabled={confirmando || filasValidas.length === 0}
              className="rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-50"
            >
              {confirmando ? 'Importando…' : `Importar ${filasValidas.length} ${filasValidas.length === 1 ? 'pedido' : 'pedidos'}`}
            </button>
          </div>
        </>
      )}
    </div>
  )
}
