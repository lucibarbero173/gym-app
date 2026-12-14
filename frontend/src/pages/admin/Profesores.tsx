import { CalendarClock, Pencil, Plus, UserCheck, UserX } from 'lucide-react'
import { useState } from 'react'
import { profesoresApi } from '../../api/entrenamiento'
import type { GuardarProfesor, Horario, Profesor } from '../../api/tipos'
import { EditorHorarios } from '../../components/Horarios'
import { Alerta, Badge, Campo, Cargando, Modal, PageHeader, Vacio } from '../../components/ui'
import { diaCorto, hora } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

type ModalAbierto = { tipo: 'form'; profesor: Profesor | null } | { tipo: 'horarios'; profesor: Profesor } | null

export function Profesores() {
  const [inactivos, setInactivos] = useState(false)
  const { datos, error, cargando, recargar } = useCarga(() => profesoresApi.listar(inactivos), [inactivos])
  const [modal, setModal] = useState<ModalAbierto>(null)
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)

  async function cambiarActivo(p: Profesor) {
    if (p.activo && !confirm(`¿Dar de baja a ${p.nombre} ${p.apellido}? No va a poder iniciar sesión. Sus rutinas siguen activas para los socios.`)) return
    setAviso(null)
    try {
      await profesoresApi.cambiarActivo(p.id, !p.activo)
      setAviso({ tipo: 'ok', texto: p.activo ? `${p.nombre} quedó dado de baja.` : `${p.nombre} se reactivó.` })
      recargar()
    } catch (e) {
      setAviso({ tipo: 'error', texto: mensajeError(e) })
    }
  }

  function listo(texto: string) {
    setModal(null)
    setAviso({ tipo: 'ok', texto })
    recargar()
  }

  return (
    <>
      <PageHeader
        titulo="Profesores"
        subtitulo="Equipo, turnos y alumnos a cargo"
        acciones={
          <button className="btn btn-primario" onClick={() => setModal({ tipo: 'form', profesor: null })}>
            <Plus size={18} /> Nuevo profesor
          </button>
        }
      />
      <div className="filtros">
        <label className="check">
          <input type="checkbox" checked={inactivos} onChange={(e) => setInactivos(e.target.checked)} /> Mostrar dados de baja
        </label>
      </div>
      {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no cargaste profesores.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Profesor</th>
                <th>Contacto</th>
                <th>Horarios</th>
                <th>Alumnos</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {datos.map((p) => (
                <tr key={p.id} className={p.activo ? '' : 'fila-inactiva'}>
                  <td>
                    <strong>
                      {p.nombre} {p.apellido}
                    </strong>{' '}
                    {!p.activo && <Badge tono="neutro">De baja</Badge>}
                    <div className="texto-suave">{p.especialidad ?? `DNI ${p.dni}`}</div>
                  </td>
                  <td>
                    {p.email} {!p.emailConfirmado && <Badge tono="aviso">Sin confirmar</Badge>}
                    {p.telefono && <div className="texto-suave">{p.telefono}</div>}
                  </td>
                  <td>
                    {p.horarios.length === 0 ? (
                      <span className="texto-suave">Sin cargar</span>
                    ) : (
                      <div className="chips">
                        {p.horarios.map((h, i) => (
                          <span key={i} className="chip">
                            {diaCorto[h.dia]} {hora(h.desde)}–{hora(h.hasta)}
                          </span>
                        ))}
                      </div>
                    )}
                  </td>
                  <td>{p.alumnosActivos}</td>
                  <td className="acciones">
                    <button className="btn btn-chico" onClick={() => setModal({ tipo: 'horarios', profesor: p })} aria-label={`Horarios de ${p.nombre}`}>
                      <CalendarClock size={16} /> Horarios
                    </button>
                    <button className="btn btn-chico" onClick={() => setModal({ tipo: 'form', profesor: p })} aria-label={`Editar a ${p.nombre}`}>
                      <Pencil size={16} />
                    </button>
                    <button className="btn btn-chico" onClick={() => cambiarActivo(p)} aria-label={p.activo ? `Dar de baja a ${p.nombre}` : `Reactivar a ${p.nombre}`} title={p.activo ? 'Dar de baja' : 'Reactivar'}>
                      {p.activo ? <UserX size={16} /> : <UserCheck size={16} />}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {modal?.tipo === 'form' && (
        <ProfesorModal
          profesor={modal.profesor}
          onCerrar={() => setModal(null)}
          onListo={(p) => listo(modal.profesor ? 'Datos guardados.' : `${p.nombre} ya puede ingresar con ${p.email}. Le enviamos un email para verificar su cuenta.`)}
        />
      )}
      {modal?.tipo === 'horarios' && <HorariosModal profesor={modal.profesor} onCerrar={() => setModal(null)} onListo={() => listo('Horarios guardados.')} />}
    </>
  )
}

function ProfesorModal({ profesor, onCerrar, onListo }: { profesor: Profesor | null; onCerrar: () => void; onListo: (p: Profesor) => void }) {
  const [f, setF] = useState<GuardarProfesor>({
    nombre: profesor?.nombre ?? '',
    apellido: profesor?.apellido ?? '',
    dni: profesor?.dni ?? '',
    email: profesor?.email ?? '',
    telefono: profesor?.telefono ?? '',
    especialidad: profesor?.especialidad ?? '',
    password: '',
  })
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const campo = (k: keyof GuardarProfesor) => ({
    value: f[k] ?? '',
    onChange: (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value }),
  })

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    const datos = { ...f, telefono: f.telefono || null, especialidad: f.especialidad || null }
    try {
      onListo(profesor ? await profesoresApi.editar(profesor.id, datos) : await profesoresApi.crear(datos))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo={profesor ? `Editar a ${profesor.nombre}` : 'Nuevo profesor'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <div className="grilla-form">
          <Campo label="Nombre">
            <input {...campo('nombre')} required maxLength={100} autoFocus />
          </Campo>
          <Campo label="Apellido">
            <input {...campo('apellido')} required maxLength={100} />
          </Campo>
          <Campo label="DNI">
            <input {...campo('dni')} required inputMode="numeric" pattern="\d{6,10}" title="Solo números, sin puntos" />
          </Campo>
          <Campo label="Teléfono">
            <input {...campo('telefono')} maxLength={30} type="tel" />
          </Campo>
        </div>
        <Campo label="Email" ayuda={profesor ? 'Si lo cambiás, vuelve a quedar sin verificar.' : 'Lo usa para iniciar sesión.'}>
          <input {...campo('email')} required type="email" maxLength={256} />
        </Campo>
        <Campo label="Especialidad">
          <input {...campo('especialidad')} maxLength={150} placeholder="Ej.: Musculación, funcional" />
        </Campo>
        {!profesor && (
          <Campo label="Contraseña inicial" ayuda="Mínimo 8 caracteres, con letras y números. Puede cambiarla después.">
            <input {...campo('password')} required type="text" minLength={8} autoComplete="new-password" />
          </Campo>
        )}
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Guardando…' : profesor ? 'Guardar' : 'Crear profesor'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

function HorariosModal({ profesor, onCerrar, onListo }: { profesor: Profesor; onCerrar: () => void; onListo: () => void }) {
  const [horarios, setHorarios] = useState<Horario[]>(profesor.horarios)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      await profesoresApi.guardarHorarios(profesor.id, horarios)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo={`Horarios de ${profesor.nombre}`} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <EditorHorarios horarios={horarios} onChange={setHorarios} />
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Guardando…' : 'Guardar horarios'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
