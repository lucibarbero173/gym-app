import { CalendarCheck, Ticket } from 'lucide-react'
import { miApi } from '../../api/mi'
import { Alerta, Cargando, PageHeader, StatTile, Vacio } from '../../components/ui'
import { duracion } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

export function MisAsistencias() {
  const { datos, error, cargando } = useCarga(() => miApi.asistencias(), [])

  return (
    <>
      <PageHeader titulo="Mis asistencias" subtitulo="Tus visitas al gimnasio" />
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {datos && (
        <>
          <div className="grilla-stats grilla-stats-2">
            <StatTile titulo="Este mes" valor={datos.visitasEsteMes} icono={CalendarCheck} detalle={datos.visitasEsteMes === 1 ? 'visita' : 'visitas'} />
            {datos.accesosTotales !== null && (
              <StatTile
                titulo="Accesos del plan"
                valor={`${datos.accesosUsados ?? 0}/${datos.accesosTotales}`}
                icono={Ticket}
                tono={(datos.accesosUsados ?? 0) >= datos.accesosTotales ? 'error' : undefined}
                detalle="Usados en el período"
              />
            )}
          </div>
          {datos.items.length === 0 && <Vacio>Todavía no registraste visitas.</Vacio>}
          <ul className="lista-tarjetas">
            {datos.items.map((a) => {
              const entrada = new Date(a.fechaEntrada)
              return (
                <li key={a.id} className="tarjeta visita">
                  <div className="visita-fecha">
                    <span className="visita-dia">{entrada.getDate()}</span>
                    <span className="visita-mes">{entrada.toLocaleDateString('es-AR', { month: 'short' }).replace('.', '')}</span>
                  </div>
                  <div>
                    <strong>{entrada.toLocaleDateString('es-AR', { weekday: 'long' })}</strong>
                    <div className="texto-suave">
                      {entrada.toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })}
                      {a.fechaSalida
                        ? ` a ${new Date(a.fechaSalida).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })} · ${duracion(a.minutosAdentro)}`
                        : ' · Estás adentro'}
                    </div>
                  </div>
                </li>
              )
            })}
          </ul>
        </>
      )}
    </>
  )
}
