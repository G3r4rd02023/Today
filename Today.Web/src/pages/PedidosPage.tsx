import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { BarraFiltrosPedidos } from '../components/BarraFiltrosPedidos'
import type { OpcionEstado } from '../components/BarraFiltrosPedidos'
import { FilaPedido } from '../components/FilaPedido'
import { Alerta } from '../components/formulario'
import { mensajeDeError } from '../lib/api'
import { cambiarEstadoPedido, listarPedidos } from '../pedidos/pedidosApi'
import type { EstadoPedido, FiltrosPedidos, ListaPedidos, Pedido } from '../pedidos/pedidosApi'
import { useTienda } from '../tienda/useTienda'

const RETARDO_BUSQUEDA_MS = 300

const FILTROS_INICIALES: FiltrosPedidos = {
  estado: 'Todos',
  desde: '',
  hasta: '',
  q: '',
  pagina: 1,
}

export function PedidosPage() {
  const { tienda } = useTienda()
  const [filtros, setFiltros] = useState<FiltrosPedidos>(FILTROS_INICIALES)
  const [busqueda, setBusqueda] = useState('')
  const [lista, setLista] = useState<ListaPedidos | null>(null)
  const [filtrosCargados, setFiltrosCargados] = useState<FiltrosPedidos | null>(null)
  const [guardandoId, setGuardandoId] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  // La búsqueda espera a que el usuario deje de escribir para no pedir la lista en cada tecla.
  useEffect(() => {
    const q = busqueda.trim()
    const temporizador = setTimeout(() => {
      setFiltros((previos) => (previos.q === q ? previos : { ...previos, q, pagina: 1 }))
    }, RETARDO_BUSQUEDA_MS)

    return () => clearTimeout(temporizador)
  }, [busqueda])

  useEffect(() => {
    let vigente = true

    listarPedidos(filtros)
      .then((encontrada) => {
        if (vigente) {
          setLista(encontrada)
          setError(null)
        }
      })
      .catch((err: unknown) => {
        if (vigente) {
          setError(mensajeDeError(err))
        }
      })
      .finally(() => {
        if (vigente) {
          setFiltrosCargados(filtros)
        }
      })

    return () => {
      vigente = false
    }
  }, [filtros])

  // Está cargando mientras la última respuesta no corresponde a los filtros actuales.
  const cargando = filtrosCargados !== filtros

  function cambiarFiltro(cambios: Partial<FiltrosPedidos>) {
    setFiltros((previos) => ({ ...previos, ...cambios, pagina: 1 }))
  }

  async function cambiarEstado(pedido: Pedido, estado: EstadoPedido) {
    if (pedido.estado === estado || guardandoId !== null) {
      return
    }

    setGuardandoId(pedido.id)
    setError(null)

    try {
      const actualizado = await cambiarEstadoPedido(pedido.id, estado)
      setLista((previa) =>
        previa && {
          ...previa,
          pedidos: previa.pedidos.map((p) => (p.id === actualizado.id ? actualizado : p)),
        },
      )
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setGuardandoId(null)
    }
  }

  if (!tienda) {
    return null
  }

  const hayFiltros =
    filtros.estado !== 'Todos' || filtros.desde !== '' || filtros.hasta !== '' || filtros.q !== ''
  const pedidos = lista?.pedidos ?? []

  return (
    <section className="space-y-5">
      <div className="flex items-center justify-between gap-3">
        <div className="space-y-1">
          <h2 className="text-xl font-semibold text-slate-900">Pedidos</h2>
          {lista && (
            <p className="text-sm text-slate-500">
              {lista.total === 1 ? '1 pedido' : `${lista.total} pedidos`}
            </p>
          )}
        </div>
        <Link
          to="/pedidos/nuevo"
          className="shrink-0 rounded-lg bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700"
        >
          Nuevo pedido
        </Link>
      </div>

      <BarraFiltrosPedidos
        busqueda={busqueda}
        onBusqueda={setBusqueda}
        estado={filtros.estado}
        onEstado={(estado: OpcionEstado) => cambiarFiltro({ estado })}
        desde={filtros.desde}
        hasta={filtros.hasta}
        onDesde={(desde) => cambiarFiltro({ desde })}
        onHasta={(hasta) => cambiarFiltro({ hasta })}
        onLimpiarFechas={() => cambiarFiltro({ desde: '', hasta: '' })}
      />

      {error && <Alerta tipo="error">{error}</Alerta>}

      {cargando && !lista && <p role="status" className="text-sm text-slate-500">Cargando pedidos…</p>}

      {lista && !cargando && lista.total === 0 && (
        <div className="rounded-2xl bg-white p-6 text-center text-sm text-slate-500 ring-1 ring-slate-200">
          {hayFiltros ? 'No hay pedidos con estos filtros.' : 'Todavía no tienes pedidos. Registra el primero.'}
        </div>
      )}

      {pedidos.length > 0 && (
        <ul aria-busy={cargando} className={`space-y-3 transition ${cargando ? 'opacity-60' : ''}`}>
          {pedidos.map((pedido) => (
            <FilaPedido
              key={pedido.id}
              pedido={pedido}
              moneda={tienda.moneda}
              guardando={guardandoId === pedido.id}
              onCambiarEstado={(estado) => cambiarEstado(pedido, estado)}
            />
          ))}
        </ul>
      )}

      {lista && lista.totalPaginas > 1 && (
        <nav aria-label="Paginación" className="flex items-center justify-between gap-3">
          <button
            type="button"
            disabled={lista.pagina <= 1 || cargando}
            onClick={() => setFiltros((previos) => ({ ...previos, pagina: previos.pagina - 1 }))}
            className="rounded-lg px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-slate-300 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
          >
            Anterior
          </button>
          <span className="text-sm text-slate-500">
            Página {lista.pagina} de {lista.totalPaginas}
          </span>
          <button
            type="button"
            disabled={lista.pagina >= lista.totalPaginas || cargando}
            onClick={() => setFiltros((previos) => ({ ...previos, pagina: previos.pagina + 1 }))}
            className="rounded-lg px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-slate-300 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
          >
            Siguiente
          </button>
        </nav>
      )}
    </section>
  )
}
