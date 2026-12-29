import { useEffect, useRef, useState } from 'react'
import { construirUrlWhatsApp } from '../cobros/mensajeCobro'
import type { Pedido } from '../pedidos/pedidosApi'

type Props = {
  pedido: Pedido
  mensajeInicial: string
  abierto: boolean
  onCerrar: () => void
}

export function DialogoMensajeCobro({ pedido, mensajeInicial, abierto, onCerrar }: Props) {
  const dialogo = useRef<HTMLDialogElement>(null)
  const [mensaje, setMensaje] = useState(mensajeInicial)

  useEffect(() => {
    const elemento = dialogo.current
    if (!elemento) {
      return
    }

    if (abierto && !elemento.open) {
      elemento.showModal()
    } else if (!abierto && elemento.open) {
      elemento.close()
    }
  }, [abierto])

  function cerrar() {
    dialogo.current?.close()
    onCerrar()
  }

  return (
    <dialog
      ref={dialogo}
      aria-labelledby={`titulo-mensaje-${pedido.id}`}
      onCancel={(event) => {
        event.preventDefault()
        cerrar()
      }}
      className="w-[calc(100%-2rem)] max-w-lg rounded-2xl bg-white p-0 text-slate-900 shadow-xl backdrop:bg-slate-950/40"
    >
      <form method="dialog" className="space-y-5 p-5 sm:p-6">
        <div>
          <h2 id={`titulo-mensaje-${pedido.id}`} className="text-lg font-semibold">
            Cobrar por WhatsApp
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Revisa el mensaje antes de abrir WhatsApp para {pedido.cliente}.
          </p>
        </div>

        <label className="block space-y-1">
          <span className="text-sm font-medium text-slate-700">Mensaje</span>
          <textarea
            value={mensaje}
            onChange={(event) => setMensaje(event.target.value)}
            rows={6}
            className="w-full resize-y rounded-xl border border-slate-300 px-3 py-2.5 text-base leading-6 text-slate-900 outline-none focus:border-emerald-500 focus:ring-2 focus:ring-emerald-200"
          />
        </label>

        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <button
            type="button"
            onClick={cerrar}
            className="rounded-xl px-4 py-2.5 text-sm font-semibold text-slate-700 ring-1 ring-slate-300 transition hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-emerald-300"
          >
            Cancelar
          </button>
          <a
            href={construirUrlWhatsApp(pedido, mensaje)}
            target="_blank"
            rel="noreferrer"
            onClick={cerrar}
            className="rounded-xl bg-emerald-600 px-4 py-2.5 text-center text-sm font-semibold text-white transition hover:bg-emerald-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2"
          >
            Abrir WhatsApp
          </a>
        </div>
      </form>
    </dialog>
  )
}
