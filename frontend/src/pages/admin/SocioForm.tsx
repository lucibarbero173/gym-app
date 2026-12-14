import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { sociosApi } from '../../api/socios'
import type { GuardarSocio } from '../../api/tipos'
import { Alerta, Campo, Cargando, PageHeader, Tarjeta } from '../../components/ui'
import { mensajeError } from '../../utils/useCarga'

const vacio: GuardarSocio = {
  nombre: '',
  apellido: '',
  dni: '',
  email: '',
  telefono: '',
  fechaNacimiento: '',
  contactoEmergencia: { nombre: '', telefono: '', vinculo: '' },
  password: '',
}

/** Alta y edición de socios (/admin/socios/nuevo y /admin/socios/:id/editar). */
export function SocioForm() {
  const { id } = useParams()
  const esEdicion = !!id
  const navigate = useNavigate()
  const [datos, setDatos] = useState<GuardarSocio>(vacio)
  const [emailOriginal, setEmailOriginal] = useState('')
  const [cargando, setCargando] = useState(esEdicion)
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  useEffect(() => {
    if (!id) return
    sociosApi
      .obtener(Number(id))
      .then((s) => {
        setDatos({
          nombre: s.nombre,
          apellido: s.apellido,
          dni: s.dni,
          email: s.email,
          telefono: s.telefono ?? '',
          fechaNacimiento: s.fechaNacimiento ?? '',
          contactoEmergencia: {
            nombre: s.contactoEmergencia.nombre ?? '',
            telefono: s.contactoEmergencia.telefono ?? '',
            vinculo: s.contactoEmergencia.vinculo ?? '',
          },
        })
        setEmailOriginal(s.email)
      })
      .catch((e) => setError(mensajeError(e)))
      .finally(() => setCargando(false))
  }, [id])

  const set = (campo: keyof GuardarSocio) => (e: ChangeEvent<HTMLInputElement>) =>
    setDatos((d) => ({ ...d, [campo]: e.target.value }))
  const setContacto = (campo: 'nombre' | 'telefono' | 'vinculo') => (e: ChangeEvent<HTMLInputElement>) =>
    setDatos((d) => ({ ...d, contactoEmergencia: { ...d.contactoEmergencia, [campo]: e.target.value } }))

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    const cuerpo: GuardarSocio = {
      ...datos,
      telefono: datos.telefono || null,
      fechaNacimiento: datos.fechaNacimiento || null,
    }
    try {
      const socio = esEdicion ? await sociosApi.editar(Number(id), cuerpo) : await sociosApi.crear(cuerpo)
      navigate(`/admin/socios/${socio.id}`, { replace: true })
    } catch (err) {
      setError(mensajeError(err))
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } finally {
      setGuardando(false)
    }
  }

  if (cargando) return <Cargando />

  const cambiaEmail = esEdicion && emailOriginal && datos.email.trim().toLowerCase() !== emailOriginal.toLowerCase()

  return (
    <>
      <PageHeader
        titulo={esEdicion ? 'Editar socio' : 'Nuevo socio'}
        subtitulo={esEdicion ? 'Actualizá los datos del socio' : 'Al crearlo se le envía un email para confirmar su cuenta'}
        volver={esEdicion ? { to: `/admin/socios/${id}`, texto: 'Ficha del socio' } : { to: '/admin/socios', texto: 'Socios' }}
      />
      <Alerta>{error}</Alerta>
      <form onSubmit={guardar} className="form-columnas">
        <Tarjeta titulo="Datos personales">
          <div className="grilla-form">
            <Campo label="Nombre *">
              <input required maxLength={100} value={datos.nombre} onChange={set('nombre')} />
            </Campo>
            <Campo label="Apellido *">
              <input required maxLength={100} value={datos.apellido} onChange={set('apellido')} />
            </Campo>
            <Campo label="DNI *" ayuda="Solo números">
              <input required inputMode="numeric" pattern="\d{6,10}" value={datos.dni} onChange={set('dni')} />
            </Campo>
            <Campo label="Fecha de nacimiento">
              <input type="date" value={datos.fechaNacimiento ?? ''} onChange={set('fechaNacimiento')} />
            </Campo>
            <Campo label="Teléfono">
              <input type="tel" maxLength={30} value={datos.telefono ?? ''} onChange={set('telefono')} />
            </Campo>
          </div>
        </Tarjeta>

        <Tarjeta titulo="Cuenta">
          <div className="grilla-form">
            <Campo label="Email *" ayuda="Lo usa para ingresar a la app. Se le envía un link para confirmarlo.">
              <input type="email" required maxLength={256} value={datos.email} onChange={set('email')} />
            </Campo>
            {!esEdicion && (
              <Campo label="Contraseña inicial *" ayuda="Mínimo 8 caracteres, con una minúscula y un número. El socio puede cambiarla.">
                <input type="text" required autoComplete="off" value={datos.password ?? ''} onChange={set('password')} />
              </Campo>
            )}
          </div>
          {cambiaEmail && (
            <Alerta tipo="aviso">Al cambiar el email, el socio va a tener que confirmarlo de nuevo e ingresar con el nuevo.</Alerta>
          )}
        </Tarjeta>

        <Tarjeta titulo="Contacto de emergencia">
          <div className="grilla-form">
            <Campo label="Nombre">
              <input maxLength={150} value={datos.contactoEmergencia.nombre ?? ''} onChange={setContacto('nombre')} />
            </Campo>
            <Campo label="Teléfono">
              <input type="tel" maxLength={30} value={datos.contactoEmergencia.telefono ?? ''} onChange={setContacto('telefono')} />
            </Campo>
            <Campo label="Vínculo" ayuda="Ej.: madre, pareja, amigo">
              <input maxLength={50} value={datos.contactoEmergencia.vinculo ?? ''} onChange={setContacto('vinculo')} />
            </Campo>
          </div>
        </Tarjeta>

        <div className="acciones-form">
          <Link to={esEdicion ? `/admin/socios/${id}` : '/admin/socios'} className="btn">
            Cancelar
          </Link>
          <button className="btn btn-primario" disabled={guardando}>
            {guardando ? 'Guardando…' : esEdicion ? 'Guardar cambios' : 'Crear socio'}
          </button>
        </div>
      </form>
    </>
  )
}
