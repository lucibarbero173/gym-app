import { useAuth } from '../auth/useAuth'
import { CambiarPassword } from '../components/CambiarPassword'
import { Dato, PageHeader, Tarjeta } from '../components/ui'

/** Perfil del administrador y del profesor (los datos personales del profesor llegan en la Fase 3). */
export function MiCuenta() {
  const { usuario } = useAuth()
  if (!usuario) return null
  return (
    <>
      <PageHeader titulo="Mi perfil" subtitulo="Tus datos de acceso" />
      <div className="columna-angosta">
        <Tarjeta titulo="Cuenta">
          <dl className="datos">
            <Dato label="Email">{usuario.email}</Dato>
            <Dato label="Rol">{usuario.rol}</Dato>
          </dl>
        </Tarjeta>
        <CambiarPassword />
      </div>
    </>
  )
}
