import { Search } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { alumnosApi } from '../../api/entrenamiento'
import { useVersion } from '../../auth/useAuth'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { fecha, tonoEstadoSocio } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const haceDias = (iso: string | null) => {
  if (!iso) return 'Nunca'
  const dias = Math.floor((Date.now() - new Date(iso).getTime()) / 86400000)
  return dias === 0 ? 'Hoy' : dias === 1 ? 'Ayer' : `Hace ${dias} días`
}

/** Mis alumnos (a los que les armé una rutina) y buscador de todos los socios activos para armar una nueva. */
export function Alumnos() {
  const [params, setParams] = useSearchParams()
  const { usaRutinas } = useVersion()
  const todos = !usaRutinas || params.get('ver') === 'buscar'
  const [busqueda, setBusqueda] = useState('')
  const q = busqueda.trim()
  const { datos, error, cargando } = useCarga(() => alumnosApi.listar({ busqueda: q || undefined, todos }), [q, todos])

  return (
    <>
      <PageHeader titulo="Alumnos" subtitulo={!usaRutinas ? 'Buscá a cualquier socio activo' : todos ? 'Buscá a cualquier socio activo para armarle una rutina' : 'Socios a los que les armaste una rutina'} />
      {usaRutinas && <div className="pestanias" role="tablist">
        <button role="tab" aria-selected={!todos} className={!todos ? 'activa' : ''} onClick={() => setParams({}, { replace: true })}>
          Mis alumnos
        </button>
        <button role="tab" aria-selected={todos} className={todos ? 'activa' : ''} onClick={() => setParams({ ver: 'buscar' }, { replace: true })}>
          Buscar socio
        </button>
      </div>}
      <div className="filtros">
        <div className="buscador">
          <Search size={18} />
          <input
            type="search"
            autoFocus={todos}
            placeholder={todos ? 'Nombre, apellido o DNI' : 'Filtrar mis alumnos'}
            value={busqueda}
            onChange={(e) => setBusqueda(e.target.value)}
            aria-label="Buscar"
          />
        </div>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && (
        <Vacio>
          {todos
            ? q.length === 0
              ? 'Escribí el nombre o el DNI del socio.'
              : 'No hay socios activos con ese nombre.'
            : q
              ? 'Ninguno de tus alumnos coincide.'
              : 'Todavía no le armaste una rutina a nadie. Buscá un socio en la pestaña "Buscar socio".'}
        </Vacio>
      )}
      {datos && datos.length > 0 && (
        <ul className="lista-tarjetas">
          {datos.map((a) => (
            <li key={a.id}>
              <Link to={`/profesor/alumnos/${a.id}`} className="tarjeta alumno-fila">
                <span className="avatar">{(a.nombre[0] + a.apellido[0]).toUpperCase()}</span>
                <div className="alumno-info">
                  <strong>
                    {a.nombre} {a.apellido}
                  </strong>{' '}
                  {a.estado !== 'Activo' && <Badge tono={tonoEstadoSocio[a.estado]}>{a.estado}</Badge>}
                  <div className="texto-suave">
                    {!usaRutinas ? null : a.rutinaActiva ? `${a.rutinaActiva}${a.esMiAlumno ? '' : ` (de ${a.profesorRutina})`}` : 'Sin rutina activa'}
                  </div>
                </div>
                <div className="alumno-meta texto-suave">
                  <span>Vino: {haceDias(a.ultimaVisita)}</span>
                  {usaRutinas && <span>Entrenó: {a.ultimaSesion ? fecha(a.ultimaSesion) : '—'}</span>}
                </div>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
