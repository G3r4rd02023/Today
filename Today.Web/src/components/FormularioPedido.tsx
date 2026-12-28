import { useState } from 'react'
import type { FormEvent } from 'react'
import { mensajeDeError } from '../lib/api'
import { fechaHoyIso } from '../pedidos/formato'
import type { DatosPedido, EstadoPedido } from '../pedidos/pedidosApi'
import { aDatosPedido, validarPedido } from '../pedidos/validacionPedido'
import type { ErroresPedido, ValoresPedido } from '../pedidos/validacionPedido'
import { Alerta, BotonPrimario, Campo } from './formulario'
import { SelectorEstadoPedido } from './SelectorEstadoPedido'

type Props = {
  valoresIniciales: ValoresPedido
  moneda: string
  textoBoton: string
  conEstado?: boolean
  onGuardar: (datos: DatosPedido, estado: EstadoPedido) => Promise<void>
  onCancelar?: () => void
}

function claseOpcion(activa: boolean): string {
  return `min-h-11 rounded-lg px-3 text-sm font-medium ring-1 transition ${
    activa ? 'bg-emerald-600 text-white ring-emerald-600' : 'bg-white text-slate-600 ring-slate-300 hover:bg-slate-50'
  }`
}

export function FormularioPedido({
  valoresIniciales,
  moneda,
  textoBoton,
  conEstado = false,
  onGuardar,
  onCancelar,
}: Props) {
  const [valores, setValores] = useState<ValoresPedido>(valoresIniciales)
  const [errores, setErrores] = useState<ErroresPedido>({})
  const [estado, setEstado] = useState<EstadoPedido>('Pendiente')
  const [calendarioAbierto, setCalendarioAbierto] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  const hoy = fechaHoyIso()
  const manana = fechaHoyIso(1)
  const fechaRapida = valores.fechaEntrega === hoy || valores.fechaEntrega === manana
  const mostrarCalendario = calendarioAbierto || !fechaRapida

  function actualizar(campo: keyof ValoresPedido, valor: string) {
    setValores((previos) => ({ ...previos, [campo]: valor }))
    setErrores((previos) => {
      if (!previos[campo]) return previos
      const nuevos = { ...previos }
      delete nuevos[campo]
      return nuevos
    })
  }

  function elegirFechaRapida(fecha: string) {
    actualizar('fechaEntrega', fecha)
    setCalendarioAbierto(false)
  }

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)

    const erroresValidacion = validarPedido(valores)
    setErrores(erroresValidacion)

    if (Object.keys(erroresValidacion).length > 0) {
      return
    }

    setCargando(true)

    try {
      await onGuardar(aDatosPedido(valores), estado)
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setCargando(false)
    }
  }

  const opcionesRapidas = [
    { etiqueta: 'Hoy', fecha: hoy },
    { etiqueta: 'Mañana', fecha: manana },
  ]

  return (
    <form className="space-y-5" onSubmit={enviar} noValidate>
      {error && <Alerta tipo="error">{error}</Alerta>}

      <Campo
        etiqueta="Cliente"
        autoFocus
        autoComplete="off"
        placeholder="Ej.: María López"
        value={valores.cliente}
        onChange={(e) => actualizar('cliente', e.target.value)}
        error={errores.cliente}
      />

      <Campo
        etiqueta="Teléfono de WhatsApp"
        type="tel"
        inputMode="tel"
        autoComplete="tel"
        placeholder="Ej.: +52 55 1234 5678"
        value={valores.telefono}
        onChange={(e) => actualizar('telefono', e.target.value)}
        error={errores.telefono}
      />

      <Campo
        etiqueta={`Monto (${moneda})`}
        inputMode="decimal"
        autoComplete="off"
        placeholder="Ej.: 250.50"
        value={valores.monto}
        onChange={(e) => actualizar('monto', e.target.value)}
        error={errores.monto}
      />

      <div className="space-y-2">
        <span className="block text-sm font-medium text-slate-700">Entrega</span>
        <div role="group" aria-label="Fecha de entrega" className="grid grid-cols-3 gap-2">
          {opcionesRapidas.map((opcion) => {
            const activa = !mostrarCalendario && valores.fechaEntrega === opcion.fecha

            return (
              <button
                key={opcion.etiqueta}
                type="button"
                aria-pressed={activa}
                onClick={() => elegirFechaRapida(opcion.fecha)}
                className={claseOpcion(activa)}
              >
                {opcion.etiqueta}
              </button>
            )
          })}
          <button
            type="button"
            aria-pressed={mostrarCalendario}
            onClick={() => setCalendarioAbierto(true)}
            className={claseOpcion(mostrarCalendario)}
          >
            Elegir fecha
          </button>
        </div>
        {mostrarCalendario && (
          <Campo
            etiqueta="Día de entrega"
            type="date"
            value={valores.fechaEntrega}
            onChange={(e) => actualizar('fechaEntrega', e.target.value)}
          />
        )}
        {errores.fechaEntrega && <p className="text-sm text-red-600">{errores.fechaEntrega}</p>}
      </div>

      <Campo
        etiqueta="Notas (opcional)"
        autoComplete="off"
        placeholder="Ej.: Entregar por la tarde"
        value={valores.notas}
        onChange={(e) => actualizar('notas', e.target.value)}
        error={errores.notas}
      />

      {conEstado && (
        <div className="space-y-2">
          <span className="block text-sm font-medium text-slate-700">Estado</span>
          <SelectorEstadoPedido estado={estado} etiqueta="Estado del pedido" onCambiar={setEstado} />
        </div>
      )}

      <div className="space-y-3">
        <BotonPrimario cargando={cargando}>{textoBoton}</BotonPrimario>
        {onCancelar && (
          <button
            type="button"
            onClick={onCancelar}
            className="w-full rounded-lg px-4 py-3 text-base font-medium text-slate-600 hover:bg-slate-100"
          >
            Cancelar
          </button>
        )}
      </div>
    </form>
  )
}
