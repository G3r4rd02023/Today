import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import * as authApi from '../auth/authApi'
import { AuthLayout } from '../components/AuthLayout'
import { Alerta, BotonPrimario, Campo } from '../components/formulario'
import { mensajeDeError } from '../lib/api'

const LONGITUD_MINIMA_CONTRASENA = 8

export function RestablecerPage() {
  const [parametros] = useSearchParams()
  const token = parametros.get('token') ?? ''

  const [nuevaContrasena, setNuevaContrasena] = useState('')
  const [confirmar, setConfirmar] = useState('')
  const [errorContrasena, setErrorContrasena] = useState<string | undefined>()
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)
  const [listo, setListo] = useState(false)

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)

    if (nuevaContrasena.length < LONGITUD_MINIMA_CONTRASENA) {
      setErrorContrasena(`La contraseña debe tener al menos ${LONGITUD_MINIMA_CONTRASENA} caracteres.`)
      return
    }

    if (nuevaContrasena !== confirmar) {
      setErrorContrasena('Las contraseñas no coinciden.')
      return
    }

    setErrorContrasena(undefined)
    setCargando(true)

    try {
      await authApi.restablecerContrasena(token, nuevaContrasena)
      setListo(true)
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setCargando(false)
    }
  }

  if (!token) {
    return (
      <AuthLayout titulo="Enlace no válido" pie={<Link to="/recuperar" className="font-medium text-emerald-700 hover:underline">Pedir un enlace nuevo</Link>}>
        <Alerta tipo="error">El enlace no es válido. Solicita uno nuevo desde "Recuperar contraseña".</Alerta>
      </AuthLayout>
    )
  }

  if (listo) {
    return (
      <AuthLayout titulo="Contraseña actualizada" descripcion="Ya puedes iniciar sesión con tu nueva contraseña.">
        <Link
          to="/login"
          className="block w-full rounded-lg bg-emerald-600 px-4 py-3 text-center text-base font-semibold text-white hover:bg-emerald-700"
        >
          Ir a iniciar sesión
        </Link>
      </AuthLayout>
    )
  }

  return (
    <AuthLayout titulo="Nueva contraseña" descripcion="Elige una contraseña de al menos 8 caracteres.">
      <form className="space-y-4" onSubmit={enviar} noValidate>
        {error && (
          <Alerta tipo="error">
            {error} <Link to="/recuperar" className="font-medium underline">Pedir un enlace nuevo</Link>
          </Alerta>
        )}

        <Campo
          etiqueta="Nueva contraseña"
          type="password"
          autoComplete="new-password"
          value={nuevaContrasena}
          onChange={(e) => setNuevaContrasena(e.target.value)}
          error={errorContrasena}
        />

        <Campo
          etiqueta="Repite la contraseña"
          type="password"
          autoComplete="new-password"
          value={confirmar}
          onChange={(e) => setConfirmar(e.target.value)}
        />

        <BotonPrimario cargando={cargando} disabled={!nuevaContrasena || !confirmar}>
          Guardar contraseña
        </BotonPrimario>
      </form>
    </AuthLayout>
  )
}
