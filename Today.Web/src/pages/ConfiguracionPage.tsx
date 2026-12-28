import { useState } from 'react'
import { FormularioTienda } from '../components/FormularioTienda'
import { Alerta } from '../components/formulario'
import { actualizarTienda } from '../tienda/tiendasApi'
import type { DatosTienda } from '../tienda/tiendasApi'
import { useTienda } from '../tienda/useTienda'

export function ConfiguracionPage() {
  const { tienda, establecerTienda } = useTienda()
  const [guardado, setGuardado] = useState(false)
  const [version, setVersion] = useState(0)

  if (!tienda) {
    return null
  }

  async function guardar(datos: DatosTienda) {
    setGuardado(false)
    const actualizada = await actualizarTienda(datos)
    establecerTienda(actualizada)
    setVersion((valor) => valor + 1)
    setGuardado(true)
  }

  return (
    <section className="space-y-6">
      <div className="space-y-1">
        <h2 className="text-xl font-semibold text-slate-900">Configuración</h2>
        <p className="text-sm text-slate-500">Datos de tu tienda. Los cambios se aplican de inmediato.</p>
      </div>

      {guardado && <Alerta tipo="exito">Cambios guardados.</Alerta>}

      <div className="rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200">
        <FormularioTienda
          key={version}
          valoresIniciales={{
            nombre: tienda.nombre,
            telefonoWhatsapp: tienda.telefonoWhatsapp,
            moneda: tienda.moneda,
            rubro: tienda.rubro ?? '',
          }}
          textoBoton="Guardar cambios"
          onGuardar={guardar}
          onEditar={() => setGuardado(false)}
          ayudaMoneda="Sólo puedes cambiar la moneda mientras la tienda no tenga pedidos."
        />
      </div>
    </section>
  )
}
