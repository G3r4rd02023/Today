import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { FormularioTienda } from '../components/FormularioTienda'
import { crearTienda } from '../tienda/tiendasApi'
import type { DatosTienda } from '../tienda/tiendasApi'
import { useTienda } from '../tienda/useTienda'

export function OnboardingPage() {
  const { establecerTienda } = useTienda()
  const { sesion, cerrar } = useAuth()
  const navigate = useNavigate()

  async function guardar(datos: DatosTienda) {
    const tienda = await crearTienda(datos)
    establecerTienda(tienda)
    navigate('/', { replace: true })
  }

  function salir() {
    cerrar()
    navigate('/login', { replace: true })
  }

  const primerNombre = sesion?.nombre.split(' ')[0]

  return (
    <div className="flex min-h-svh items-center justify-center bg-slate-50 px-4 py-10">
      <div className="w-full max-w-md space-y-6">
        <div className="space-y-1 text-center">
          <p className="text-sm font-semibold uppercase tracking-wide text-emerald-600">Today</p>
          <h1 className="text-2xl font-semibold text-slate-900">Crea tu tienda</h1>
          <p className="text-sm text-slate-500">
            {primerNombre ? `Hola, ${primerNombre}. ` : ''}
            Cuéntanos de tu negocio para empezar a registrar pedidos.
          </p>
        </div>

        <div className="rounded-2xl bg-white p-6 shadow-sm ring-1 ring-slate-200">
          <FormularioTienda
            valoresIniciales={{ nombre: '', telefonoWhatsapp: '', moneda: '', rubro: '' }}
            textoBoton="Crear tienda"
            onGuardar={guardar}
          />
        </div>

        <div className="text-center text-sm text-slate-500">
          <button
            type="button"
            onClick={salir}
            className="font-medium text-slate-600 hover:text-slate-900 hover:underline"
          >
            Cerrar sesión
          </button>
        </div>
      </div>
    </div>
  )
}
