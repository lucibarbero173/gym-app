import { useState, type FormEvent } from 'react'
import { miApi } from '../../api/mi'
import type { SocioDetalle } from '../../api/tipos'
import { Alerta, Campo, Cargando, Dato, PageHeader, Tarjeta } from '../../components/ui'
import { fecha } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { AvisoEmail } from './AvisoEmail'
import { CambiarPassword } from '../../components/CambiarPassword'

export function MisDatos() {
  const { datos: perfil, error, cargando, setDatos } = useCarga(() => miApi.perfil(), [])

  return (
    <>
      <PageHeader titulo="Mi perfil" subtitulo="Tus datos personales y de contacto" />
      <AvisoEmail />
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {perfil && (
        <>
          <Tarjeta titulo="Datos personales">
            <dl className="datos">
              <Dato label="Nombre">
                {perfil.nombre} {perfil.apellido}
              </Dato>
              <Dato label="DNI">{perfil.dni}</Dato>
              <Dato label="Email">{perfil.email}</Dato>
              <Dato label="Nacimiento">{perfil.fechaNacimiento && fecha(perfil.fechaNacimiento)}</Dato>
            </dl>
            <p className="texto-suave">Para cambiar estos datos, pedilo en recepción.</p>
          </Tarjeta>
          <EditarContacto perfil={perfil} onGuardado={setDatos} />
          <CambiarPassword />
        </>
      )}
    </>
  )
}

function EditarContacto({ perfil, onGuardado }: { perfil: SocioDetalle; onGuardado: (p: SocioDetalle) => void }) {
  const [telefono, setTelefono] = useState(perfil.telefono ?? '')
  const [contacto, setContacto] = useState({
    nombre: perfil.contactoEmergencia.nombre ?? '',
    telefono: perfil.contactoEmergencia.telefono ?? '',
    vinculo: perfil.contactoEmergencia.vinculo ?? '',
  })
  const [mensaje, setMensaje] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setGuardando(true)
    setMensaje(null)
    try {
      onGuardado(await miApi.editarPerfil(telefono || null, contacto))
      setMensaje({ tipo: 'ok', texto: 'Datos guardados.' })
    } catch (err) {
      setMensaje({ tipo: 'error', texto: mensajeError(err) })
    } finally {
      setGuardando(false)
    }
  }

  return (
    <Tarjeta titulo="Contacto">
      <form onSubmit={guardar}>
        <Campo label="Mi teléfono">
          <input type="tel" maxLength={30} value={telefono} onChange={(e) => setTelefono(e.target.value)} />
        </Campo>
        <h3>Contacto de emergencia</h3>
        <Campo label="Nombre">
          <input maxLength={150} value={contacto.nombre} onChange={(e) => setContacto({ ...contacto, nombre: e.target.value })} />
        </Campo>
        <Campo label="Teléfono">
          <input type="tel" maxLength={30} value={contacto.telefono} onChange={(e) => setContacto({ ...contacto, telefono: e.target.value })} />
        </Campo>
        <Campo label="Vínculo">
          <input maxLength={50} value={contacto.vinculo} onChange={(e) => setContacto({ ...contacto, vinculo: e.target.value })} />
        </Campo>
        {mensaje && <Alerta tipo={mensaje.tipo}>{mensaje.texto}</Alerta>}
        <button className="btn btn-primario btn-bloque" disabled={guardando}>
          {guardando ? 'Guardando…' : 'Guardar'}
        </button>
      </form>
    </Tarjeta>
  )
}
