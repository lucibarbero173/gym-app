import { CalendarClock, ClipboardList, DoorOpen, Dumbbell, TrendingUp, Users } from 'lucide-react'
import { Link } from 'react-router'
import { profesorApi } from '../../api/entrenamiento'
import { useVersion } from '../../auth/useAuth'
import { ActualizarPeso } from '../../components/ActualizarPeso'
import { GrillaHorarios } from '../../components/Horarios'
import { Alerta, Cargando, PageHeader, StatTile, Tarjeta, Vacio } from '../../components/ui'
import { kg } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const hora = (iso: string) => new Date(iso).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })

export function ProfesorInicio() {
  const { usaRutinas } = useVersion()
  const { datos: r, error, cargando, recargar } = useCarga(() => profesorApi.resumen(), [])

  return (
    <>
      <PageHeader
        titulo={<>Hola, <span className="acento">{r?.nombre ?? 'profe'}</span></>}
        subtitulo={usaRutinas ? 'Lo que pasa hoy con tus alumnos' : 'Tus horarios de la semana'}
        acciones={
          usaRutinas && <Link to="/profesor/alumnos" className="btn btn-primario">
            <ClipboardList size={18} /> Armar una rutina
          </Link>
        }
      />
      <Alerta>{error}</Alerta>
      {cargando && !r && <Cargando />}
      {r && !usaRutinas && (
        <Tarjeta
          titulo="Mis horarios"
          acciones={
            <Link to="/profesor/horarios" className="btn btn-chico">
              <CalendarClock size={16} /> Editar
            </Link>
          }
        >
          <GrillaHorarios franjas={r.misHorarios} mostrarProfesor={false} />
        </Tarjeta>
      )}
      {r && usaRutinas && (
        <>
          <div className="grilla-stats">
            <StatTile titulo="Alumnos con rutina" valor={r.alumnos} icono={Users} to="/profesor/alumnos" />
            <StatTile titulo="Adentro ahora" valor={r.adentroAhora.length} icono={DoorOpen} detalle="De tus alumnos" />
            <StatTile titulo="Entrenaron hoy" valor={r.sesionesHoy.length} icono={Dumbbell} detalle="Registraron su sesión" />
            <StatTile titulo="Para subir carga" valor={r.paraSubirCarga.length} icono={TrendingUp} tono={r.paraSubirCarga.length ? 'aviso' : undefined} />
          </div>

          <div className="ficha-grilla">
            <Tarjeta titulo="Para subir la carga" subtitulo="Completaron todo con el mismo peso 2 sesiones seguidas">
              {r.paraSubirCarga.length === 0 ? (
                <Vacio>Nadie por ahora.</Vacio>
              ) : (
                <ul className="lista-simple">
                  {r.paraSubirCarga.map(({ socioId, socio, sugerencia: s }) => (
                    <li key={s.rutinaEjercicioId}>
                      <span>
                        <Link to={`/profesor/alumnos/${socioId}`}>{socio}</Link> · <strong>{s.ejercicio}</strong>
                        <div className="texto-suave">
                          Completa todo con {kg(s.pesoActual)}
                          {s.pesoIndicado !== null && s.pesoIndicado !== s.pesoActual && ` · indicado: ${kg(s.pesoIndicado)}`}
                        </div>
                      </span>
                      <ActualizarPeso sugerencia={s} socio={socio} onGuardado={recargar} />
                    </li>
                  ))}
                </ul>
              )}
            </Tarjeta>

            <Tarjeta titulo="Adentro ahora">
              {r.adentroAhora.length === 0 ? (
                <Vacio>Ninguno de tus alumnos está en el gimnasio.</Vacio>
              ) : (
                <ul className="lista-simple">
                  {r.adentroAhora.map((a) => (
                    <li key={a.socioId}>
                      <Link to={`/profesor/alumnos/${a.socioId}`}>{a.nombre}</Link>
                      <span className="texto-suave">{a.detalle}</span>
                    </li>
                  ))}
                </ul>
              )}
              {r.sesionesHoy.length > 0 && (
                <>
                  <h3>Registraron hoy</h3>
                  <ul className="lista-simple">
                    {r.sesionesHoy.map((s) => (
                      <li key={s.sesionId}>
                        <span>
                          <Link to={`/profesor/alumnos/${s.socioId}`}>{s.socio}</Link> · {s.dia}
                        </span>
                        <span className="texto-suave">{hora(s.fechaRegistro)}</span>
                      </li>
                    ))}
                  </ul>
                </>
              )}
            </Tarjeta>

            <Tarjeta titulo={`Hace ${r.diasSinVenir} días o más que no vienen`}>
              {r.sinVenir.length === 0 ? (
                <Vacio>Todos tus alumnos vinieron en los últimos días. 💪</Vacio>
              ) : (
                <ul className="lista-simple">
                  {r.sinVenir.map((a) => (
                    <li key={a.socioId}>
                      <Link to={`/profesor/alumnos/${a.socioId}`}>{a.nombre}</Link>
                      <span className="texto-suave">{a.detalle}</span>
                    </li>
                  ))}
                </ul>
              )}
            </Tarjeta>

            <Tarjeta titulo="Borradores" subtitulo="Rutinas que todavía no activaste">
              {r.borradores.length === 0 ? (
                <Vacio>No tenés borradores pendientes.</Vacio>
              ) : (
                <ul className="lista-simple">
                  {r.borradores.map((b) => (
                    <li key={b.id}>
                      <Link to={`/profesor/rutinas/${b.id}`}>{b.nombre}</Link>
                      <span className="texto-suave">{b.socio}</span>
                    </li>
                  ))}
                </ul>
              )}
            </Tarjeta>

            <Tarjeta
              titulo="Mis horarios"
              acciones={
                <Link to="/profesor/horarios" className="btn btn-chico">
                  <CalendarClock size={16} /> Editar
                </Link>
              }
            >
              <GrillaHorarios franjas={r.misHorarios} mostrarProfesor={false} />
            </Tarjeta>
          </div>
        </>
      )}
    </>
  )
}
