import { useState } from 'react'
import type { FormEvent } from 'react'
import { mensajeDeError } from '../lib/api'
import { MONEDAS } from '../tienda/tiendasApi'
import type { DatosTienda, Moneda } from '../tienda/tiendasApi'
import { Alerta, BotonPrimario, Campo, CampoSelect } from './formulario'

const LONGITUD_MINIMA_NOMBRE = 2
const LONGITUD_MAXIMA_NOMBRE = 80
const LONGITUD_MAXIMA_RUBRO = 80
const SEPARADORES_TELEFONO = /[\s()+\-.]/g
const FORMATO_TELEFONO = /^\d{8,15}$/

type ValoresFormulario = {
  nombre: string
  telefonoWhatsapp: string
  moneda: string
  rubro: string
}

type Errores = Partial<Record<keyof ValoresFormulario, string>>

type Props = {
  valoresIniciales: ValoresFormulario
  textoBoton: string
  onGuardar: (datos: DatosTienda) => Promise<void>
  onEditar?: () => void
  ayudaMoneda?: string
}

function limpiarTelefono(texto: string): string {
  return texto.replace(SEPARADORES_TELEFONO, '')
}

function esMoneda(valor: string): valor is Moneda {
  return (MONEDAS as readonly string[]).includes(valor)
}

function validar(valores: ValoresFormulario): Errores {
  const errores: Errores = {}
  const nombre = valores.nombre.trim()

  if (nombre.length < LONGITUD_MINIMA_NOMBRE || nombre.length > LONGITUD_MAXIMA_NOMBRE) {
    errores.nombre = `Escribe entre ${LONGITUD_MINIMA_NOMBRE} y ${LONGITUD_MAXIMA_NOMBRE} caracteres.`
  }

  const telefono = limpiarTelefono(valores.telefonoWhatsapp.trim())

  if (telefono.length === 0) {
    errores.telefonoWhatsapp = 'El teléfono es obligatorio.'
  } else if (!FORMATO_TELEFONO.test(telefono)) {
    errores.telefonoWhatsapp = 'Escribe un teléfono con código de país, de 8 a 15 dígitos. Ej.: +52 55 1234 5678.'
  }

  if (!esMoneda(valores.moneda)) {
    errores.moneda = 'Elige una moneda.'
  }

  if (valores.rubro.trim().length > LONGITUD_MAXIMA_RUBRO) {
    errores.rubro = `El rubro no puede superar ${LONGITUD_MAXIMA_RUBRO} caracteres.`
  }

  return errores
}

export function FormularioTienda({
  valoresIniciales,
  textoBoton,
  onGuardar,
  onEditar,
  ayudaMoneda,
}: Props) {
  const [valores, setValores] = useState<ValoresFormulario>(valoresIniciales)
  const [errores, setErrores] = useState<Errores>({})
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  function actualizar(campo: keyof ValoresFormulario, valor: string) {
    setValores((previos) => ({ ...previos, [campo]: valor }))
    setErrores((previos) => {
      if (!previos[campo]) return previos
      const nuevos = { ...previos }
      delete nuevos[campo]
      return nuevos
    })
    onEditar?.()
  }

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)

    const erroresValidacion = validar(valores)
    setErrores(erroresValidacion)

    if (Object.keys(erroresValidacion).length > 0 || !esMoneda(valores.moneda)) {
      return
    }

    setCargando(true)

    try {
      const rubro = valores.rubro.trim()
      await onGuardar({
        nombre: valores.nombre.trim(),
        moneda: valores.moneda,
        telefonoWhatsapp: limpiarTelefono(valores.telefonoWhatsapp.trim()),
        rubro: rubro.length > 0 ? rubro : null,
      })
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setCargando(false)
    }
  }

  return (
    <form className="space-y-4" onSubmit={enviar} noValidate>
      {error && <Alerta tipo="error">{error}</Alerta>}

      <Campo
        etiqueta="Nombre de la tienda"
        autoComplete="organization"
        placeholder="Ej.: Boutique Luna"
        value={valores.nombre}
        onChange={(e) => actualizar('nombre', e.target.value)}
        error={errores.nombre}
      />

      <Campo
        etiqueta="Teléfono de WhatsApp"
        type="tel"
        inputMode="tel"
        autoComplete="tel"
        placeholder="Ej.: +52 55 1234 5678"
        value={valores.telefonoWhatsapp}
        onChange={(e) => actualizar('telefonoWhatsapp', e.target.value)}
        error={errores.telefonoWhatsapp}
      />

      <CampoSelect
        etiqueta="Moneda"
        value={valores.moneda}
        onChange={(e) => actualizar('moneda', e.target.value)}
        error={errores.moneda}
        ayuda={ayudaMoneda}
      >
        <option value="">Elige una moneda</option>
        {MONEDAS.map((moneda) => (
          <option key={moneda} value={moneda}>
            {moneda}
          </option>
        ))}
      </CampoSelect>

      <Campo
        etiqueta="Rubro (opcional)"
        autoComplete="off"
        placeholder="Ej.: Ropa, comida, belleza"
        value={valores.rubro}
        onChange={(e) => actualizar('rubro', e.target.value)}
        error={errores.rubro}
      />

      <BotonPrimario cargando={cargando}>{textoBoton}</BotonPrimario>
    </form>
  )
}
