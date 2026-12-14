import { ArrowDown, ArrowUp, CheckCircle2, Copy, Flag, PlayCircle, Plus, Save, Trash2 } from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { alumnosApi, rutinasApi } from '../../api/entrenamiento'
import type { DiaSemana, Ejercicio, GuardarRutina, ObjetivoRutina, Rutina } from '../../api/tipos'
import { useAuth } from '../../auth/useAuth'
import { Alerta, Badge, Campo, Cargando, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { diaCorto, diasSemana, esquema, hoyISO, kg, objetivos, textoDia, textoGrupo, textoObjetivo, textoSegundos, tonoEstadoRutina } from '../../utils/formato'
import { mensajeError } from '../../utils/useCarga'
import { DuplicarModal } from './DuplicarModal'
import { SelectorEjercicio } from './SelectorEjercicio'
import { VideoModal } from './VideoModal'

// ---------- estado del formulario (los números como texto para poder editarlos libremente) ----------

interface EjEdit {
  clave: string
  id: number | null
  ejercicioId: number
  nombre: string
  grupo: Ejercicio['grupoMuscular']
  videoUrl: string | null
  series: string
  porTiempo: boolean
  repsMin: string
  repsMax: string
  segundos: string
  peso: string
  descanso: string
  nota: string
}

interface DiaEdit {
  clave: string
  id: number | null
  nombre: string
  diasSemana: DiaSemana[]
  ejercicios: EjEdit[]
}

interface Form {
  nombre: string
  objetivo: ObjetivoRutina
  fechaInicio: string
  fechaFin: string
  observaciones: string
  dias: DiaEdit[]
}

let contador = 0
const nuevaClave = () => `n${++contador}`
const txt = (n: number | null) => (n === null ? '' : String(n))
const num = (s: string) => (s.trim() === '' ? null : Number(s.replace(',', '.')))
const DESCANSOS = [30, 45, 60, 90, 120, 180]
const LETRAS = 'ABCDEFG'

function aForm(r: Rutina): Form {
  return {
    nombre: r.nombre,
    objetivo: r.objetivo,
    fechaInicio: r.fechaInicio,
    fechaFin: r.fechaFin ?? '',
    observaciones: r.observaciones ?? '',
    dias: r.dias.map((d) => ({
      clave: `d${d.id}`,
      id: d.id,
      nombre: d.nombre,
      diasSemana: d.diasSemana,
      ejercicios: d.ejercicios.map((e) => ({
        clave: `e${e.id}`,
        id: e.id,
        ejercicioId: e.ejercicioId,
        nombre: e.ejercicio,
        grupo: e.grupoMuscular,
        videoUrl: e.videoUrl,
        series: String(e.series),
        porTiempo: e.segundos !== null,
        repsMin: txt(e.repeticionesMin),
        repsMax: txt(e.repeticionesMax),
        segundos: txt(e.segundos),
        peso: txt(e.pesoSugerido),
        descanso: txt(e.descansoSegundos),
        nota: e.nota ?? '',
      })),
    })),
  }
}

function aRequest(f: Form, socioId: number): GuardarRutina {
  return {
    socioId,
    nombre: f.nombre.trim(),
    objetivo: f.objetivo,
    fechaInicio: f.fechaInicio,
    fechaFin: f.fechaFin || null,
    observaciones: f.observaciones.trim() || null,
    dias: f.dias.map((d) => ({
      id: d.id,
      nombre: d.nombre.trim(),
      diasSemana: d.diasSemana,
      ejercicios: d.ejercicios.map((e) => ({
        id: e.id,
        ejercicioId: e.ejercicioId,
        series: num(e.series) ?? 0,
        repeticionesMin: e.porTiempo ? null : num(e.repsMin),
        repeticionesMax: e.porTiempo ? null : num(e.repsMax),
        segundos: e.porTiempo ? num(e.segundos) : null,
        pesoSugerido: num(e.peso),
        descansoSegundos: num(e.descanso),
        nota: e.nota.trim() || null,
      })),
    })),
  }
}

const formVacio = (): Form => ({
  nombre: '',
  objetivo: 'Hipertrofia',
  fechaInicio: hoyISO(),
  fechaFin: '',
  observaciones: '',
  dias: [{ clave: nuevaClave(), id: null, nombre: 'Día A', diasSemana: [], ejercicios: [] }],
})

/**
 * Editor de rutinas: /profesor/rutinas/nueva?socio=ID, /profesor/rutinas/:id y /admin/rutinas/:id.
 * Si la rutina es de otro profesor se muestra en modo lectura, con la opción de duplicarla.
 */
export function RutinaEditor() {
  const { id } = useParams()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const { usuario } = useAuth()
  const base = usuario?.rol === 'Administrador' ? '/admin' : '/profesor'
  const esNueva = !id
  const socioNuevo = Number(params.get('socio'))

  const [rutina, setRutina] = useState<Rutina | null>(null)
  const [socio, setSocio] = useState<{ id: number; nombre: string } | null>(null)
  const [form, setForm] = useState<Form | null>(esNueva ? formVacio() : null)
  const [diaActivo, setDiaActivo] = useState(0)
  const [cambios, setCambios] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const [selector, setSelector] = useState(false)
  const [duplicar, setDuplicar] = useState(false)
  const [video, setVideo] = useState<{ titulo: string; url: string } | null>(null)

  // Carga inicial
  useEffect(() => {
    let vigente = true
    if (id) {
      rutinasApi
        .obtener(Number(id))
        .then((r) => {
          if (!vigente) return
          setRutina(r)
          setSocio({ id: r.socioId, nombre: r.socio })
          setForm(aForm(r))
        })
        .catch((e) => vigente && setError(mensajeError(e)))
    } else if (socioNuevo) {
      alumnosApi
        .obtener(socioNuevo)
        .then((a) => vigente && setSocio({ id: a.id, nombre: `${a.nombre} ${a.apellido}` }))
        .catch((e) => vigente && setError(mensajeError(e)))
    }
    return () => {
      vigente = false
    }
  }, [id, socioNuevo])

  // Aviso al cerrar la pestaña con cambios sin guardar.
  useEffect(() => {
    if (!cambios) return
    const avisar = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', avisar)
    return () => window.removeEventListener('beforeunload', avisar)
  }, [cambios])

  const editable = esNueva || ((rutina?.puedeEditar ?? false) && rutina?.estado !== 'Finalizada')

  function actualizar(fn: (f: Form) => Form) {
    setForm((f) => (f ? fn(f) : f))
    setCambios(true)
    setAviso(null)
  }
  const actualizarDia = (i: number, fn: (d: DiaEdit) => DiaEdit) => actualizar((f) => ({ ...f, dias: f.dias.map((d, j) => (j === i ? fn(d) : d)) }))
  const actualizarEj = (i: number, k: number, cambio: Partial<EjEdit>) =>
    actualizarDia(i, (d) => ({ ...d, ejercicios: d.ejercicios.map((e, j) => (j === k ? { ...e, ...cambio } : e)) }))

  function mover<T>(lista: T[], desde: number, hacia: number): T[] {
    if (hacia < 0 || hacia >= lista.length) return lista
    const copia = [...lista]
    const [x] = copia.splice(desde, 1)
    copia.splice(hacia, 0, x)
    return copia
  }

  function agregarEjercicio(e: Ejercicio) {
    const porTiempo = e.grupoMuscular === 'Cardio' || /plancha/i.test(e.nombre)
    actualizarDia(diaActivo, (d) => ({
      ...d,
      ejercicios: [
        ...d.ejercicios,
        {
          clave: nuevaClave(), id: null, ejercicioId: e.id, nombre: e.nombre, grupo: e.grupoMuscular, videoUrl: e.videoUrl,
          series: '3', porTiempo, repsMin: porTiempo ? '' : '10', repsMax: porTiempo ? '' : '12', segundos: porTiempo ? (e.grupoMuscular === 'Cardio' ? '600' : '30') : '',
          peso: '', descanso: '60', nota: '',
        },
      ],
    }))
  }

  function agregarDia() {
    if (!form || form.dias.length >= 7) return
    actualizar((f) => ({ ...f, dias: [...f.dias, { clave: nuevaClave(), id: null, nombre: `Día ${LETRAS[f.dias.length]}`, diasSemana: [], ejercicios: [] }] }))
    setDiaActivo(form.dias.length)
  }

  function quitarDia(i: number) {
    if (!form) return
    const d = form.dias[i]
    if (d.ejercicios.length > 0 && !confirm(`¿Quitar "${d.nombre}" con sus ${d.ejercicios.length} ejercicios?`)) return
    actualizar((f) => ({ ...f, dias: f.dias.filter((_, j) => j !== i) }))
    setDiaActivo((a) => Math.max(0, Math.min(a, form.dias.length - 2)))
  }

  async function ejecutar(fn: () => Promise<Rutina>, ok: string) {
    setError(null)
    setAviso(null)
    setEnviando(true)
    try {
      const r = await fn()
      setRutina(r)
      setForm(aForm(r))
      setCambios(false)
      setAviso(ok)
      return r
    } catch (e) {
      setError(mensajeError(e))
      return null
    } finally {
      setEnviando(false)
    }
  }

  async function guardar() {
    if (!form || !socio) return
    if (esNueva) {
      const r = await ejecutar(() => rutinasApi.crear(aRequest(form, socio.id)), 'Rutina guardada como borrador.')
      if (r) navigate(`${base}/rutinas/${r.id}`, { replace: true })
    } else if (rutina) {
      await ejecutar(() => rutinasApi.editar(rutina.id, aRequest(form, socio.id)), 'Cambios guardados.')
    }
  }

  async function activar() {
    if (!rutina || !form || !socio) return
    if (!confirm(`¿Activar "${form.nombre}"? ${socio.nombre} la va a ver en su app y, si tenía otra rutina activa, esa se finaliza.`)) return
    // Si hay cambios, primero se guardan.
    if (cambios && !(await ejecutar(() => rutinasApi.editar(rutina.id, aRequest(form, socio.id)), ''))) return
    await ejecutar(() => rutinasApi.activar(rutina.id), `¡Listo! ${socio.nombre} ya puede ver la rutina.`)
  }

  async function finalizar() {
    if (!rutina) return
    const texto = rutina.estado === 'Borrador' ? '¿Descartar este borrador?' : '¿Finalizar la rutina? El socio deja de verla.'
    if (!confirm(texto)) return
    await ejecutar(() => rutinasApi.finalizar(rutina.id), rutina.estado === 'Borrador' ? 'Borrador descartado.' : 'Rutina finalizada.')
  }

  const totalEjercicios = useMemo(() => form?.dias.reduce((n, d) => n + d.ejercicios.length, 0) ?? 0, [form])

  if (error && !form) return <Alerta>{error}</Alerta>
  if (!form || (!esNueva && !rutina)) return <Cargando />
  if (esNueva && !socioNuevo) return <Alerta>Elegí primero el alumno desde la sección Alumnos.</Alerta>

  const dia = form.dias[diaActivo]

  return (
    <>
      <PageHeader
        volver={socio ? { to: `${base === '/admin' ? '/admin/socios' : '/profesor/alumnos'}/${socio.id}`, texto: socio.nombre } : undefined}
        titulo={
          <>
            {esNueva ? 'Nueva rutina' : form.nombre || 'Rutina'} {rutina && <Badge tono={tonoEstadoRutina[rutina.estado]}>{rutina.estado}</Badge>}
          </>
        }
        subtitulo={rutina ? `Para ${rutina.socio} · armada por ${rutina.profesor}` : socio ? `Para ${socio.nombre}` : undefined}
        acciones={
          <>
            {editable && (
              <button className="btn btn-primario" onClick={guardar} disabled={enviando || (!cambios && !esNueva)}>
                <Save size={18} /> {esNueva ? 'Guardar borrador' : 'Guardar'}
              </button>
            )}
            {rutina?.puedeEditar && rutina.estado === 'Borrador' && (
              <button className="btn" onClick={activar} disabled={enviando || totalEjercicios === 0}>
                <CheckCircle2 size={18} /> Activar
              </button>
            )}
            {rutina && (
              <button className="btn" onClick={() => setDuplicar(true)} disabled={enviando}>
                <Copy size={18} /> Duplicar
              </button>
            )}
            {rutina?.puedeEditar && rutina.estado !== 'Finalizada' && (
              <button className="btn" onClick={finalizar} disabled={enviando}>
                <Flag size={18} /> {rutina.estado === 'Borrador' ? 'Descartar' : 'Finalizar'}
              </button>
            )}
          </>
        }
      />

      {rutina && !rutina.puedeEditar && (
        <Alerta tipo="info">Esta rutina es de {rutina.profesor}: la podés ver pero no modificar. Duplicala para armar una tuya a partir de esta.</Alerta>
      )}
      {rutina?.estado === 'Finalizada' && rutina.puedeEditar && <Alerta tipo="info">La rutina está finalizada. Duplicala para volver a usarla.</Alerta>}
      {rutina?.estado === 'Borrador' && rutina.puedeEditar && (
        <Alerta tipo="info">Es un borrador: el socio todavía no la ve. Cuando esté lista, tocá Activar.</Alerta>
      )}
      {aviso && <Alerta tipo="ok">{aviso}</Alerta>}
      <Alerta>{error}</Alerta>

      <Tarjeta titulo="Datos de la rutina">
        <fieldset disabled={!editable} className="sin-borde">
          <div className="grilla-form">
            <Campo label="Nombre">
              <input value={form.nombre} onChange={(e) => actualizar((f) => ({ ...f, nombre: e.target.value }))} placeholder="Ej.: Hipertrofia 3 días" maxLength={120} required />
            </Campo>
            <Campo label="Objetivo">
              <select value={form.objetivo} onChange={(e) => actualizar((f) => ({ ...f, objetivo: e.target.value as ObjetivoRutina }))}>
                {objetivos.map((o) => (
                  <option key={o} value={o}>
                    {textoObjetivo[o]}
                  </option>
                ))}
              </select>
            </Campo>
            <Campo label="Desde">
              <input type="date" value={form.fechaInicio} onChange={(e) => actualizar((f) => ({ ...f, fechaInicio: e.target.value }))} required />
            </Campo>
            <Campo label="Hasta (opcional)">
              <input type="date" value={form.fechaFin} min={form.fechaInicio} onChange={(e) => actualizar((f) => ({ ...f, fechaFin: e.target.value }))} />
            </Campo>
          </div>
          <Campo label="Indicaciones para el socio">
            <textarea rows={2} value={form.observaciones} maxLength={2000} onChange={(e) => actualizar((f) => ({ ...f, observaciones: e.target.value }))} placeholder="Ej.: Entrá en calor 10 minutos antes." />
          </Campo>
        </fieldset>
      </Tarjeta>

      <div className="pestanias" role="tablist" aria-label="Días de la rutina">
        {form.dias.map((d, i) => (
          <button key={d.clave} role="tab" aria-selected={i === diaActivo} className={i === diaActivo ? 'activa' : ''} onClick={() => setDiaActivo(i)}>
            {d.nombre || `Día ${i + 1}`} <span className="contador">{d.ejercicios.length}</span>
          </button>
        ))}
        {editable && form.dias.length < 7 && (
          <button onClick={agregarDia} aria-label="Agregar día">
            <Plus size={16} /> Día
          </button>
        )}
      </div>

      {!dia && <Vacio>La rutina no tiene días.</Vacio>}
      {dia && (
        <section className="tarjeta">
          <fieldset disabled={!editable} className="sin-borde">
            <div className="dia-cabecera">
              <Campo label="Nombre del día">
                <input value={dia.nombre} maxLength={100} onChange={(e) => actualizarDia(diaActivo, (d) => ({ ...d, nombre: e.target.value }))} required />
              </Campo>
              <div className="campo">
                <span className="campo-label">Días de la semana</span>
                <div className="toggle-dias" role="group" aria-label="Días de la semana">
                  {diasSemana.map((ds) => {
                    const on = dia.diasSemana.includes(ds)
                    return (
                      <button
                        key={ds}
                        type="button"
                        className={on ? 'on' : ''}
                        aria-pressed={on}
                        title={textoDia[ds]}
                        onClick={() =>
                          actualizarDia(diaActivo, (d) => ({
                            ...d,
                            diasSemana: on ? d.diasSemana.filter((x) => x !== ds) : diasSemana.filter((x) => x === ds || d.diasSemana.includes(x)),
                          }))
                        }
                      >
                        {diaCorto[ds]}
                      </button>
                    )
                  })}
                </div>
              </div>
              {editable && form.dias.length > 1 && (
                <button type="button" className="btn btn-chico btn-texto" onClick={() => quitarDia(diaActivo)}>
                  <Trash2 size={16} /> Quitar día
                </button>
              )}
            </div>

            {dia.ejercicios.length === 0 && <Vacio>Todavía no agregaste ejercicios a este día.</Vacio>}
            <ol className="lista-prescripciones">
              {dia.ejercicios.map((e, k) =>
                editable ? (
                  <li key={e.clave} className="prescripcion">
                    <div className="prescripcion-cabecera">
                      <span className="prescripcion-num">{k + 1}</span>
                      <div>
                        <strong>{e.nombre}</strong>
                        <span className="texto-suave"> · {textoGrupo[e.grupo]}</span>
                      </div>
                      <div className="acciones">
                        {e.videoUrl && (
                          <button type="button" className="btn-icono" aria-label={`Video de ${e.nombre}`} onClick={() => setVideo({ titulo: e.nombre, url: e.videoUrl! })}>
                            <PlayCircle size={18} />
                          </button>
                        )}
                        <button type="button" className="btn-icono" aria-label="Subir" disabled={k === 0} onClick={() => actualizarDia(diaActivo, (d) => ({ ...d, ejercicios: mover(d.ejercicios, k, k - 1) }))}>
                          <ArrowUp size={18} />
                        </button>
                        <button type="button" className="btn-icono" aria-label="Bajar" disabled={k === dia.ejercicios.length - 1} onClick={() => actualizarDia(diaActivo, (d) => ({ ...d, ejercicios: mover(d.ejercicios, k, k + 1) }))}>
                          <ArrowDown size={18} />
                        </button>
                        <button type="button" className="btn-icono" aria-label={`Quitar ${e.nombre}`} onClick={() => actualizarDia(diaActivo, (d) => ({ ...d, ejercicios: d.ejercicios.filter((_, j) => j !== k) }))}>
                          <Trash2 size={18} />
                        </button>
                      </div>
                    </div>
                    <div className="prescripcion-campos">
                      <label>
                        Series
                        <input type="number" inputMode="numeric" min={1} max={20} value={e.series} onChange={(ev) => actualizarEj(diaActivo, k, { series: ev.target.value })} required />
                      </label>
                      <label>
                        Medida
                        <select value={e.porTiempo ? 't' : 'r'} onChange={(ev) => actualizarEj(diaActivo, k, { porTiempo: ev.target.value === 't' })}>
                          <option value="r">Reps</option>
                          <option value="t">Tiempo</option>
                        </select>
                      </label>
                      {e.porTiempo ? (
                        <label>
                          Segundos
                          <input type="number" inputMode="numeric" min={1} max={7200} value={e.segundos} onChange={(ev) => actualizarEj(diaActivo, k, { segundos: ev.target.value })} required />
                        </label>
                      ) : (
                        <>
                          <label>
                            Reps
                            <input type="number" inputMode="numeric" min={1} max={200} value={e.repsMin} onChange={(ev) => actualizarEj(diaActivo, k, { repsMin: ev.target.value })} required />
                          </label>
                          <label>
                            Hasta
                            <input type="number" inputMode="numeric" min={1} max={200} value={e.repsMax} placeholder="—" onChange={(ev) => actualizarEj(diaActivo, k, { repsMax: ev.target.value })} />
                          </label>
                        </>
                      )}
                      <label>
                        Peso (kg)
                        <input type="number" inputMode="decimal" min={0} max={1000} step="0.5" value={e.peso} placeholder="—" onChange={(ev) => actualizarEj(diaActivo, k, { peso: ev.target.value })} />
                      </label>
                      <label>
                        Descanso
                        <select value={e.descanso} onChange={(ev) => actualizarEj(diaActivo, k, { descanso: ev.target.value })}>
                          <option value="">—</option>
                          {DESCANSOS.map((s) => (
                            <option key={s} value={s}>
                              {textoSegundos(s)}
                            </option>
                          ))}
                        </select>
                      </label>
                      <label className="prescripcion-nota">
                        Nota
                        <input value={e.nota} maxLength={300} placeholder="Ej.: bajar lento" onChange={(ev) => actualizarEj(diaActivo, k, { nota: ev.target.value })} />
                      </label>
                    </div>
                  </li>
                ) : (
                  <li key={e.clave} className="prescripcion prescripcion-lectura">
                    <span className="prescripcion-num">{k + 1}</span>
                    <div>
                      <strong>{e.nombre}</strong>
                      <div className="texto-suave">
                        {esquema({ series: num(e.series) ?? 0, repeticionesMin: num(e.repsMin), repeticionesMax: num(e.repsMax), segundos: e.porTiempo ? num(e.segundos) : null })}
                        {e.peso && ` · ${kg(num(e.peso))}`}
                        {e.descanso && ` · descanso ${textoSegundos(num(e.descanso))}`}
                      </div>
                      {e.nota && <div className="texto-suave">{e.nota}</div>}
                    </div>
                  </li>
                ),
              )}
            </ol>
            {editable && (
              <button type="button" className="btn" onClick={() => setSelector(true)}>
                <Plus size={18} /> Agregar ejercicio
              </button>
            )}
          </fieldset>
        </section>
      )}

      {editable && cambios && (
        <div className="barra-guardar" role="status">
          <span>Tenés cambios sin guardar</span>
          <button className="btn btn-primario" onClick={guardar} disabled={enviando}>
            <Save size={18} /> {enviando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      )}

      {selector && <SelectorEjercicio onElegir={agregarEjercicio} onCerrar={() => setSelector(false)} />}
      {duplicar && rutina && (
        <DuplicarModal
          rutina={rutina}
          onCerrar={() => setDuplicar(false)}
          onListo={(r) => {
            setDuplicar(false)
            navigate(`${base}/rutinas/${r.id}`)
          }}
        />
      )}
      {video && <VideoModal titulo={video.titulo} url={video.url} onCerrar={() => setVideo(null)} />}
      {!esNueva && socio && base === '/profesor' && (
        <p className="texto-suave">
          <Link to={`/profesor/alumnos/${socio.id}`}>Ver la ficha y el progreso de {socio.nombre}</Link>
        </p>
      )}
    </>
  )
}
