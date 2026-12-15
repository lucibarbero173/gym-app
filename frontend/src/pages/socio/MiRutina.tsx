import { CheckCircle2, LineChart, Play, PlayCircle, TrendingUp } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { miEntrenamientoApi } from '../../api/entrenamiento'
import { Alerta, Cargando, PageHeader, Tarjeta } from '../../components/ui'
import { diaCorto, esquema, kg, textoObjetivo, textoPesos, textoSegundos } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { VideoModal } from '../entrenamiento/VideoModal'

export function MiRutina() {
  const { datos: r, error, cargando } = useCarga(() => miEntrenamientoApi.rutina(), [])
  const [elegido, setElegido] = useState<number | null>(null)
  const [video, setVideo] = useState<{ titulo: string; url: string } | null>(null)

  if (cargando && r === null) return <Cargando />
  if (error) return <Alerta>{error}</Alerta>
  if (!r)
    return (
      <>
        <PageHeader titulo="Mi rutina" />
        <Tarjeta titulo="Todavía no tenés rutina">
          <p>Pedile a tu profe que te arme una: cuando la active, la vas a ver acá.</p>
        </Tarjeta>
      </>
    )

  const diaId = elegido ?? r.diaSugeridoId ?? r.dias[0]?.id
  const dia = r.dias.find((d) => d.id === diaId) ?? r.dias[0]

  return (
    <>
      <PageHeader titulo={r.nombre} subtitulo={`${textoObjetivo[r.objetivo]} · con ${r.profesor}`} />
      {r.observaciones && <Alerta tipo="info">{r.observaciones}</Alerta>}

      <div className="pestanias pestanias-llenas" role="tablist" aria-label="Días">
        {r.dias.map((d) => (
          <button key={d.id} role="tab" aria-selected={d.id === dia.id} className={d.id === dia.id ? 'activa' : ''} onClick={() => setElegido(d.id)}>
            {d.nombre.split('–')[0].trim()}
            {d.hechoHoy ? <CheckCircle2 size={14} aria-label="hecho hoy" /> : d.id === r.diaSugeridoId && <span className="punto-hoy" aria-label="te toca hoy" />}
          </button>
        ))}
      </div>

      <section className="tarjeta dia-rutina">
        <div className="fila-entre">
          <div>
            <h2>{dia.nombre}</h2>
            <span className="texto-suave">
              {dia.diasSemana.length ? dia.diasSemana.map((d) => diaCorto[d]).join(' · ') : 'Sin día fijo'}
              {dia.id === r.diaSugeridoId && ' · te toca hoy'}
            </span>
          </div>
          {dia.hechoHoy && <span className="badge badge-ok">Hecho hoy</span>}
        </div>
        <Link to={`/socio/entrenar/${dia.id}`} className="btn btn-primario btn-bloque btn-entrenar">
          <Play size={20} /> {dia.hechoHoy ? 'Corregir el entrenamiento de hoy' : 'Empezar entrenamiento'}
        </Link>

        <ol className="lista-ejercicios-socio">
          {dia.ejercicios.map(({ prescripcion: p, ultimaVez, sugerencia, pesoNuevo }) => {
            const ultimo = textoPesos(ultimaVez)
            return (
              <li key={p.id}>
                <div className="fila-entre">
                  <strong>{p.ejercicio}</strong>
                  {p.videoUrl && (
                    <button className="btn-icono" aria-label={`Ver video de ${p.ejercicio}`} onClick={() => setVideo({ titulo: p.ejercicio, url: p.videoUrl! })}>
                      <PlayCircle size={22} />
                    </button>
                  )}
                </div>
                <div className="ejercicio-datos">
                  <span className="dato-grande">{esquema(p)}</span>
                  {p.descansoSegundos !== null && <span className="texto-suave">descanso {textoSegundos(p.descansoSegundos)}</span>}
                </div>
                {(p.pesoSugerido !== null || ultimo) && (
                  <div className="pesos-ejercicio">
                    {p.pesoSugerido !== null && <span>Tu profe indicó: <strong>{kg(p.pesoSugerido)}</strong></span>}
                    {ultimo && <span>Tu última vez: <strong>{ultimo}</strong></span>}
                  </div>
                )}
                {pesoNuevo && (
                  <p className="sugerencia">
                    <TrendingUp size={16} aria-hidden /> Tu profe te actualizó el peso a {kg(p.pesoSugerido)}.
                  </p>
                )}
                {p.nota && <p className="texto-suave">{p.nota}</p>}
                {sugerencia && (
                  <p className="sugerencia">
                    <TrendingUp size={16} aria-hidden /> ¡Subí la carga! Venís completando todo con {kg(sugerencia.pesoActual)}.
                  </p>
                )}
              </li>
            )
          })}
        </ol>
      </section>

      <p className="centrado">
        <Link to="/socio/progreso" className="btn">
          <LineChart size={18} /> Ver mi progreso
        </Link>
      </p>
      <p className="texto-suave centrado">Este mes registraste {r.sesionesEsteMes} {r.sesionesEsteMes === 1 ? 'entrenamiento' : 'entrenamientos'}.</p>
      {video && <VideoModal titulo={video.titulo} url={video.url} onCerrar={() => setVideo(null)} />}
    </>
  )
}
