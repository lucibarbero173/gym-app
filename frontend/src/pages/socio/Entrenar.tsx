import { Check, ChevronLeft, ChevronRight, PlayCircle, TimerReset, TrendingUp, Trophy, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { miEntrenamientoApi } from '../../api/entrenamiento'
import type { MiDia, MiEjercicio, ResultadoSesion } from '../../api/tipos'
import { Alerta, Cargando, PageHeader, Tarjeta } from '../../components/ui'
import { esquema, hoyISO, kg, textoPesos, textoSegundos } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { VideoModal } from '../entrenamiento/VideoModal'

interface SerieEdit {
  reps: string
  segundos: string
  peso: string
  hecha: boolean
}

/** Lo que va anotando el socio, por id de prescripción. Se guarda en el celular para no perderlo si se cierra la app. */
type Borrador = Record<number, SerieEdit[]>

const claveBorrador = (diaId: number) => `gymapp.entreno.${diaId}.${hoyISO()}`
const txt = (n: number | null | undefined) => (n === null || n === undefined ? '' : String(n))
const num = (s: string) => (s.trim() === '' ? null : Number(s.replace(',', '.')))

/** Valores iniciales: lo que hizo la última vez. Si es la primera, o si el profe cambió el peso después, el peso indicado. */
function seriesIniciales(e: MiEjercicio): SerieEdit[] {
  const p = e.prescripcion
  return Array.from({ length: p.series }, (_, i) => {
    const u = e.ultimaVez[i] ?? e.ultimaVez.at(-1)
    return {
      reps: p.segundos !== null ? '' : txt(u?.repeticiones ?? p.repeticionesMax ?? p.repeticionesMin),
      segundos: p.segundos !== null ? txt(u?.segundos ?? p.segundos) : '',
      peso: txt(e.pesoNuevo ? p.pesoSugerido : (u?.peso ?? p.pesoSugerido)),
      hecha: false,
    }
  })
}

const valoresIniciales = (dia: MiDia): Borrador => Object.fromEntries(dia.ejercicios.map((e) => [e.prescripcion.id, seriesIniciales(e)]))

function leerBorrador(dia: MiDia, base: Borrador): Borrador {
  const inicial = { ...base }
  try {
    const guardado = JSON.parse(localStorage.getItem(claveBorrador(dia.id)) ?? 'null') as Borrador | null
    if (guardado) for (const id of Object.keys(inicial)) if (guardado[Number(id)]) inicial[Number(id)] = guardado[Number(id)]
  } catch {
    /* borrador dañado: se ignora */
  }
  return inicial
}

export function Entrenar() {
  const diaId = Number(useParams().diaId)
  const { datos: rutina, error, cargando } = useCarga(() => miEntrenamientoApi.rutina(), [])
  const dia = rutina?.dias.find((d) => d.id === diaId)

  if (cargando && rutina === null) return <Cargando />
  if (error) return <Alerta>{error}</Alerta>
  if (!dia)
    return (
      <Alerta>
        Ese día ya no está en tu rutina. <Link to="/socio/rutina">Volver a mi rutina</Link>
      </Alerta>
    )
  return <Sesion dia={dia} />
}

function Sesion({ dia }: { dia: MiDia }) {
  const [base] = useState<Borrador>(() => valoresIniciales(dia))
  const [borrador, setBorrador] = useState<Borrador>(() => leerBorrador(dia, base))
  const [paso, setPaso] = useState(0)
  const [descanso, setDescanso] = useState<{ fin: number; total: number } | null>(null)
  const [terminando, setTerminando] = useState(false)
  const [comentario, setComentario] = useState('')
  const [resultado, setResultado] = useState<ResultadoSesion | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const [video, setVideo] = useState(false)

  useEffect(() => {
    // Solo los ejercicios que tocó: si no, un borrador sin usar taparía un peso que el profe cambie más tarde.
    const tocados = Object.entries(borrador).filter(([id, series]) => series !== base[Number(id)])
    if (tocados.length) localStorage.setItem(claveBorrador(dia.id), JSON.stringify(Object.fromEntries(tocados)))
  }, [borrador, base, dia.id])

  const total = dia.ejercicios.length
  const actual = dia.ejercicios[paso]
  const hechas = Object.values(borrador).reduce((n, s) => n + s.filter((x) => x.hecha).length, 0)
  const totalSeries = Object.values(borrador).reduce((n, s) => n + s.length, 0)

  function cambiarSerie(i: number, cambio: Partial<SerieEdit>) {
    const id = actual.prescripcion.id
    setBorrador((b) => ({ ...b, [id]: b[id].map((s, j) => (j === i ? { ...s, ...cambio } : s)) }))
  }

  function marcar(i: number) {
    const serie = borrador[actual.prescripcion.id][i]
    const ahora = !serie.hecha
    // Al marcar, las series siguientes toman el mismo peso si todavía no se tocaron.
    const id = actual.prescripcion.id
    setBorrador((b) => ({
      ...b,
      [id]: b[id].map((s, j) => (j === i ? { ...s, hecha: ahora } : j > i && !s.hecha && ahora ? { ...s, peso: serie.peso } : s)),
    }))
    const seg = actual.prescripcion.descansoSegundos
    if (ahora && seg) setDescanso({ fin: Date.now() + seg * 1000, total: seg })
  }

  async function guardar() {
    setError(null)
    setEnviando(true)
    try {
      const r = await miEntrenamientoApi.registrarSesion({
        rutinaDiaId: dia.id,
        comentario: comentario.trim() || null,
        ejercicios: dia.ejercicios.map((e) => ({
          rutinaEjercicioId: e.prescripcion.id,
          series: borrador[e.prescripcion.id].map((s) =>
            s.hecha ? { repeticiones: num(s.reps), segundos: num(s.segundos), peso: num(s.peso) } : { repeticiones: null, segundos: null, peso: null },
          ),
        })),
      })
      localStorage.removeItem(claveBorrador(dia.id))
      setResultado(r)
      setTerminando(false)
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  if (resultado) return <Resultado resultado={resultado} />

  const p = actual.prescripcion
  const porTiempo = p.segundos !== null
  const ultimo = textoPesos(actual.ultimaVez)

  return (
    <>
      <PageHeader titulo={dia.nombre} volver={{ to: '/socio/rutina', texto: 'Mi rutina' }} />
      <div className="entreno-progreso" aria-label={`${hechas} de ${totalSeries} series hechas`}>
        <div className="barra-progreso">
          <span style={{ width: `${(hechas / Math.max(1, totalSeries)) * 100}%` }} />
        </div>
        <span className="texto-suave">
          Ejercicio {paso + 1} de {total} · {hechas}/{totalSeries} series
        </span>
      </div>

      {descanso && <Descanso fin={descanso.fin} total={descanso.total} onTerminar={() => setDescanso(null)} />}

      <section className="tarjeta entreno-ejercicio">
        <div className="fila-entre">
          <h2>{p.ejercicio}</h2>
          {p.videoUrl && (
            <button className="btn-icono" aria-label="Ver video" onClick={() => setVideo(true)}>
              <PlayCircle size={24} />
            </button>
          )}
        </div>
        <p className="texto-suave">
          {esquema(p)}
          {p.descansoSegundos !== null && ` · descanso ${textoSegundos(p.descansoSegundos)}`}
        </p>
        {(p.pesoSugerido !== null || ultimo) && (
          <div className="pesos-ejercicio">
            {p.pesoSugerido !== null && <span>Tu profe indicó: <strong>{kg(p.pesoSugerido)}</strong></span>}
            {ultimo && <span>Tu última vez: <strong>{ultimo}</strong></span>}
          </div>
        )}
        {p.nota && <p className="nota-profe">{p.nota}</p>}
        {actual.sugerencia && (
          <p className="sugerencia">
            <TrendingUp size={16} aria-hidden /> Venís completando todo con {kg(actual.sugerencia.pesoActual)}: ¡probá con un poco más!
          </p>
        )}
        {actual.pesoNuevo ? (
          <p className="sugerencia">
            <TrendingUp size={16} aria-hidden /> Tu profe te actualizó el peso a {kg(p.pesoSugerido)}: ya está cargado abajo.
          </p>
        ) : (
          actual.fechaUltimaVez && <p className="texto-suave chico">Precargado con lo que hiciste la última vez.</p>
        )}

        <div className="series" role="table" aria-label="Series">
          <div className="serie serie-encabezado" role="row">
            <span role="columnheader">Serie</span>
            <span role="columnheader">{porTiempo ? 'Segundos' : 'Reps'}</span>
            <span role="columnheader">Kg</span>
            <span role="columnheader">Hecha</span>
          </div>
          {borrador[p.id].map((s, i) => (
            <div key={i} className={`serie ${s.hecha ? 'hecha' : ''}`} role="row">
              <span className="serie-num" role="cell">
                {i + 1}
              </span>
              <input
                role="cell"
                aria-label={`${porTiempo ? 'Segundos' : 'Repeticiones'} de la serie ${i + 1}`}
                type="number"
                inputMode="numeric"
                min={0}
                value={porTiempo ? s.segundos : s.reps}
                onChange={(e) => cambiarSerie(i, porTiempo ? { segundos: e.target.value } : { reps: e.target.value })}
              />
              <input
                role="cell"
                aria-label={`Peso de la serie ${i + 1}`}
                type="number"
                inputMode="decimal"
                min={0}
                step="0.5"
                placeholder="—"
                value={s.peso}
                onChange={(e) => cambiarSerie(i, { peso: e.target.value })}
              />
              <button role="cell" type="button" className={`check-serie ${s.hecha ? 'on' : ''}`} aria-pressed={s.hecha} aria-label={`Serie ${i + 1} hecha`} onClick={() => marcar(i)}>
                <Check size={22} />
              </button>
            </div>
          ))}
        </div>
      </section>

      <div className="entreno-nav">
        <button className="btn" disabled={paso === 0} onClick={() => setPaso(paso - 1)}>
          <ChevronLeft size={20} /> Anterior
        </button>
        {paso < total - 1 ? (
          <button className="btn btn-primario" onClick={() => setPaso(paso + 1)}>
            Siguiente <ChevronRight size={20} />
          </button>
        ) : (
          <button className="btn btn-primario" onClick={() => setTerminando(true)} disabled={hechas === 0}>
            <Trophy size={20} /> Terminar
          </button>
        )}
      </div>
      <nav className="entreno-mapa" aria-label="Ejercicios">
        {dia.ejercicios.map((e, i) => {
          const completo = borrador[e.prescripcion.id].every((s) => s.hecha)
          return (
            <button key={e.prescripcion.id} className={`${i === paso ? 'actual' : ''} ${completo ? 'completo' : ''}`} onClick={() => setPaso(i)} aria-label={e.prescripcion.ejercicio} aria-current={i === paso}>
              {completo ? <Check size={14} /> : i + 1}
            </button>
          )
        })}
      </nav>

      {terminando && (
        <div className="hoja-inferior" role="dialog" aria-modal="true" aria-label="Terminar entrenamiento">
          <div className="hoja-contenido">
            <div className="fila-entre">
              <h2>Terminar entrenamiento</h2>
              <button className="btn-icono" aria-label="Cerrar" onClick={() => setTerminando(false)}>
                <X size={20} />
              </button>
            </div>
            <p>
              Hiciste <strong>{hechas}</strong> de {totalSeries} series.
              {hechas < totalSeries && ' Las que no marcaste no se guardan.'}
            </p>
            <label className="campo">
              <span className="campo-label">¿Cómo te sentiste? (opcional)</span>
              <textarea rows={2} maxLength={500} value={comentario} onChange={(e) => setComentario(e.target.value)} placeholder="Ej.: me costó la sentadilla" />
            </label>
            <Alerta>{error}</Alerta>
            <button className="btn btn-primario btn-bloque" onClick={guardar} disabled={enviando}>
              {enviando ? 'Guardando…' : 'Guardar entrenamiento'}
            </button>
          </div>
        </div>
      )}
      {video && p.videoUrl && <VideoModal titulo={p.ejercicio} url={p.videoUrl} onCerrar={() => setVideo(false)} />}
    </>
  )
}

function Descanso({ fin, total, onTerminar }: { fin: number; total: number; onTerminar: () => void }) {
  const [restante, setRestante] = useState(total)
  useEffect(() => {
    const tick = () => {
      const r = Math.max(0, Math.ceil((fin - Date.now()) / 1000))
      setRestante(r)
      if (r === 0) {
        navigator.vibrate?.([200, 100, 200])
        onTerminar()
      }
    }
    const i = setInterval(tick, 250)
    return () => clearInterval(i)
  }, [fin, onTerminar])

  return (
    <div className="descanso" role="timer" aria-live="off">
      <TimerReset size={22} aria-hidden />
      <div className="descanso-info">
        <span>Descanso</span>
        <strong>{textoSegundos(restante)}</strong>
      </div>
      <div className="barra-progreso">
        <span style={{ width: `${(restante / total) * 100}%` }} />
      </div>
      <button className="btn btn-chico" onClick={onTerminar}>
        Saltar
      </button>
    </div>
  )
}

function Resultado({ resultado }: { resultado: ResultadoSesion }) {
  const series = resultado.sesion.ejercicios.reduce((n, e) => n + e.series.length, 0)
  return (
    <div className="entreno-fin">
      <Trophy size={64} className="acento" aria-hidden />
      <h1>¡Entrenamiento guardado!</h1>
      <p>
        {resultado.sesion.dia} · {resultado.sesion.ejercicios.length} {resultado.sesion.ejercicios.length === 1 ? 'ejercicio' : 'ejercicios'} · {series} series
      </p>
      {resultado.sugerencias.length > 0 && (
        <Tarjeta titulo="💪 Para la próxima">
          {resultado.sugerencias.map((s) => (
            <p key={s.rutinaEjercicioId} className="sugerencia">
              <TrendingUp size={16} aria-hidden /> {s.mensaje}
            </p>
          ))}
        </Tarjeta>
      )}
      <div className="acciones centrado">
        <Link to="/socio/rutina" className="btn btn-primario">
          Volver a mi rutina
        </Link>
        <Link to="/socio/progreso" className="btn">
          Ver mi progreso
        </Link>
      </div>
    </div>
  )
}
