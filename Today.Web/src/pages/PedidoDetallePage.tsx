import { useCallback, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { FormularioPedido } from '../components/FormularioPedido'
import { SelectorEstadoPedido } from '../components/SelectorEstadoPedido'
import { Alerta } from '../components/formulario'
import { mensajeDeError } from '../lib/api'
import { useConsulta } from '../lib/useConsulta'
import { formatearFecha, formatearFechaHora, formatearMonto } from '../pedidos/formato'
import {
  actualizarPedido,
  cambiarEstadoPedido,
  eliminarPedido,
  obtenerPedido,
} from '../pedidos/pedidosApi'
import type { DatosPedido, EstadoPedido } from '../pedidos/pedidosApi'
import { useTienda } from '../tienda/useTienda'

export function PedidoDetallePage() {
  const { id = '' } = useParams()
  const { tienda } = useTienda()
  const navigate = useNavigate()
  const cargarDetalle = useCallback(() => obtenerPedido(id), [id])
  const { datos: pedido, error, cargando, recargar } = useConsulta(id, cargarDetalle)
  const [editando, setEditando] = useState(false)
  const [guardandoEstado, setGuardandoEstado] = useState(false)
  const [errorAccion, setErrorAccion] = useState<string | null>(null)

  if (!tienda) {
    return null
  }

  if (!pedido) {
    if (cargando) {
      return <p role="status" className="text-sm text-slate-500">Cargando pedido…</p>
    }

    return (
      <section className="space-y-4">
        <Alerta tipo="error">{error ?? 'El pedido no existe.'}</Alerta>
        <Link to="/pedidos" className="text-sm font-medium text-emerald-700 hover:text-emerald-800">
          Volver a pedidos
        </Link>
      </section>
    )
  }

  const detalle = pedido

  async function cambiarEstado(estado: EstadoPedido) {
    if (detalle.estado === estado || guardandoEstado) {
      return
    }

    setGuardandoEstado(true)
    setErrorAccion(null)

    try {
      await cambiarEstadoPedido(detalle.id, estado)
      recargar()
    } catch (err) {
      setErrorAccion(mensajeDeError(err))
    } finally {
      setGuardandoEstado(false)
    }
  }

  async function guardarDatos(datos: DatosPedido) {
    await actualizarPedido(detalle.id, datos)
    setEditando(false)
    recargar()
  }

  async function eliminar() {
    if (!window.confirm('¿Eliminar este pedido? Su historial se conserva.')) {
      return
    }

    setErrorAccion(null)

    try {
      await eliminarPedido(detalle.id)
      navigate('/pedidos', { replace: true })
    } catch (err) {
      setErrorAccion(mensajeDeError(err))
    }
  }

  return (
    <section className="space-y-5">
      <Link to="/pedidos" className="text-sm font-medium text-emerald-700 hover:text-emerald-800">
        ← Pedidos
      </Link>

      <div className="space-y-1">
        <h2 className="text-xl font-semibold text-slate-900">{pedido.cliente}</h2>
        <p className="text-sm text-slate-500">
          Creado el {formatearFechaHora(pedido.creadoEn)} · {pedido.origen}
        </p>
      </div>

      {errorAccion && <Alerta tipo="error">{errorAccion}</Alerta>}

      <div className="space-y-2">
        <span className="block text-sm font-medium text-slate-700">Estado</span>
        <SelectorEstadoPedido
          estado={pedido.estado}
          etiqueta="Estado del pedido"
          disabled={guardandoEstado}
          onCambiar={cambiarEstado}
        />
      </div>

      <div className="rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200">
        {editando ? (
          <FormularioPedido
            valoresIniciales={{
              cliente: pedido.cliente,
              telefono: pedido.telefono,
              monto: String(pedido.monto),
              fechaEntrega: pedido.fechaEntrega,
              notas: pedido.notas ?? '',
            }}
            moneda={tienda.moneda}
            textoBoton="Guardar cambios"
            onGuardar={(datos) => guardarDatos(datos)}
            onCancelar={() => setEditando(false)}
          />
        ) : (
          <div className="space-y-5">
            <dl className="grid grid-cols-2 gap-4 text-sm">
              <div>
                <dt className="text-slate-500">Teléfono</dt>
                <dd className="font-medium text-slate-900">+{pedido.telefono}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Monto</dt>
                <dd className="font-medium text-slate-900">{formatearMonto(pedido.monto, tienda.moneda)}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Entrega</dt>
                <dd className="font-medium text-slate-900">{formatearFecha(pedido.fechaEntrega)}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Notas</dt>
                <dd className="font-medium text-slate-900">{pedido.notas ?? 'Sin notas'}</dd>
              </div>
            </dl>

            <button
              type="button"
              onClick={() => setEditando(true)}
              className="rounded-lg px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-slate-300 hover:bg-slate-50"
            >
              Editar datos
            </button>
          </div>
        )}
      </div>

      <div className="space-y-3 rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200">
        <h3 className="font-semibold text-slate-900">Historial de estados</h3>
        {pedido.historial.length === 0 ? (
          <p className="text-sm text-slate-500">Todavía no ha cambiado de estado.</p>
        ) : (
          <ol className="space-y-3">
            {pedido.historial.map((cambio) => (
              <li key={cambio.id} className="flex items-center justify-between gap-3 text-sm">
                <span className="text-slate-700">
                  {cambio.estadoAnterior} → <strong className="font-semibold text-slate-900">{cambio.estadoNuevo}</strong>
                </span>
                <time dateTime={cambio.fecha} className="shrink-0 text-slate-500">
                  {formatearFechaHora(cambio.fecha)}
                </time>
              </li>
            ))}
          </ol>
        )}
      </div>

      <div className="pt-2">
        <button
          type="button"
          onClick={eliminar}
          className="text-sm font-medium text-red-600 hover:text-red-700"
        >
          Eliminar pedido
        </button>
      </div>
    </section>
  )
}
