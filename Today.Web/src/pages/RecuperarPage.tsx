import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link } from 'react-router-dom'
import * as authApi from '../auth/authApi'
import { AuthLayout } from '../components/AuthLayout'
import { Alerta, BotonPrimario, Campo } from '../components/formulario'
import { mensajeDeError } from '../lib/api'

export function RecuperarPage() {
  const [email, setEmail] = useState('')
  const [enviado, setEnviado] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  async function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault()
    setError(null)
    setCargando(true)

    try {
      await authApi.solicitarRecuperacion(email.trim())
      setEnviado(true)
    } catch (err) {
      setError(mensajeDeError(err))
    } finally {
      setCargando(false)
    }
  }

  return (
    <AuthLayout
      titulo="Recuperar contraseña"
      descripcion="Te enviaremos un enlace para crear una contraseña nueva."
      pie={
        <Link to="/login" className="font-medium text-emerald-700 hover:underline">
          Volver a iniciar sesión
        </Link>
      }
    >
      {enviado ? (
        <Alerta tipo="exito">
          Si existe una cuenta con ese correo, te enviamos un enlace para restablecer tu contraseña. Revisa también
          tu carpeta de spam.
        </Alerta>
      ) : (
        <form className="space-y-4" onSubmit={enviar} noValidate>
          {error && <Alerta tipo="error">{error}</Alerta>}

          <Campo
            etiqueta="Correo electrónico"
            type="email"
            autoComplete="email"
            inputMode="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />

          <BotonPrimario cargando={cargando} disabled={!email}>
            Enviar enlace
          </BotonPrimario>
        </form>
      )}
    </AuthLayout>
  )
}
