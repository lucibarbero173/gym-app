import { ClipboardList, TrendingUp } from 'lucide-react'
import { Link, useParams } from 'react-router'
import { alumnosApi, rutinasApi } from '../../api/entrenamiento'
import { useVersion } from '../../auth/useAuth'
import { ActualizarPeso } from '../../components/ActualizarPeso'
import { ProgresoEjercicios } from '../../components/Progreso'
import { Alerta, Badge, Cargando, Dato, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { fecha, fechaHora, kg, textoObjetivo, tonoEstadoRutina, tonoEstadoSocio } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { SesionesLista } from '../entrenamiento/SesionesLista'
import { FotosAlumno } from './FotosAlumno'
import { TarjetaLogros } from '../../components/TarjetaLogros'

/** Ficha del alumno para el profesor: sin datos sensibles. */
export function AlumnoFicha() {
  const id = Number(useParams().id)
  const { usaRutinas } = useVersion()
  const { datos: a, error, cargando, recargar } = useCarga(() => alumnosApi.obtener(id), [id])
  const activa = a?.rutinas.find((r) => r.estado === 'Activa')
  const progreso = useCarga(() => (activa ? rutinasApi.progreso(activa.id) : Promise.resolve([])), [activa?.id])

  if (cargando && !a) return <Cargando />
  if (error || !a) return <Alerta>{error}</Alerta>

  return (
    <>
      <PageHeader
        volver={{ to: '/profesor/alumnos', texto: 'Alumnos' }}
        titulo={
          <>
            {a.nombre} {a.apellido} {a.estado !== 'Activo' && <Badge tono={tonoEstadoSocio[a.estado]}>{a.estado}</Badge>}
            {a.adentroAhora && <Badge tono="ok">En el gimnasio</Badge>}
          </>
        }
        subtitulo={[a.edad !== null && `${a.edad} años`, `${a.visitasEsteMes} visitas este mes`, a.ultimaVisita && `última: ${fechaHora(a.ultimaVisita)}`].filter(Boolean).join(' · ')}
        acciones={
          usaRutinas && a.estado === 'Activo' && (
            <Link to={`/profesor/rutinas/nueva?socio=${a.id}`} className="btn btn-primario">
              <ClipboardList size={18} /> Nueva rutina
            </Link>
          )
        }
      />

      {usaRutinas && a.sugerencias.map((s) => (
        <div key={s.rutinaEjercicioId} className="alerta alerta-aviso" role="status">
          <TrendingUp size={18} aria-hidden />
          <span className="alerta-texto">
            <strong>{s.ejercicio}:</strong> completó todas las series con {kg(s.pesoActual)} en sus últimas sesiones
            {s.pesoIndicado !== null && s.pesoIndicado !== s.pesoActual && ` (indicado: ${kg(s.pesoIndicado)})`}. Conviene subir la carga.
          </span>
          {a.puedeActualizarPesos && <ActualizarPeso sugerencia={s} socio={a.nombre} onGuardado={recargar} />}
        </div>
      ))}

      <div className="ficha-grilla">
        {usaRutinas && <Tarjeta titulo="Rutinas">
          {a.rutinas.length === 0 && <Vacio>Todavía no tiene rutinas.</Vacio>}
          <ul className="lista-simple">
            {a.rutinas.map((r) => (
              <li key={r.id}>
                <span>
                  <Link to={`/profesor/rutinas/${r.id}`}>{r.nombre}</Link> <Badge tono={tonoEstadoRutina[r.estado]}>{r.estado}</Badge>
                  <div className="texto-suave">
                    {textoObjetivo[r.objetivo]} · {r.cantidadDias} días · {r.profesor}
                  </div>
                </span>
                <span className="texto-suave">desde {fecha(r.fechaInicio)}</span>
              </li>
            ))}
          </ul>
        </Tarjeta>}

        <TarjetaLogros socioId={a.id} comoProfesor />

        <Tarjeta titulo="Contacto">
          <dl className="datos">
            <Dato label="Email">{a.email}</Dato>
            <Dato label="Teléfono">{a.telefono}</Dato>
            <Dato label="Contacto de emergencia">
              {[a.contactoEmergencia.nombre, a.contactoEmergencia.vinculo && `(${a.contactoEmergencia.vinculo})`, a.contactoEmergencia.telefono].filter(Boolean).join(' ')}
            </Dato>
          </dl>
        </Tarjeta>

        {usaRutinas && <Tarjeta titulo="Progreso" subtitulo={activa ? `Ejercicios de "${activa.nombre}"` : 'Sin rutina activa'}>
          <Alerta>{progreso.error}</Alerta>
          {progreso.cargando && !progreso.datos && <Cargando />}
          {progreso.datos && <ProgresoEjercicios progreso={progreso.datos} />}
        </Tarjeta>}

        {usaRutinas && <Tarjeta titulo="Últimos entrenamientos">
          <SesionesLista sesiones={a.ultimasSesiones} />
        </Tarjeta>}

        {a.fotosCompartidas && <FotosAlumno socioId={a.id} nombre={a.nombre} />}
      </div>
    </>
  )
}
