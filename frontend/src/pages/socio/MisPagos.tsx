import { miApi } from '../../api/mi'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { fechaHora, pesos, textoMedio, tonoEstadoPago } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

export function MisPagos() {
  const { datos, error, cargando } = useCarga(() => miApi.pagos(), [])

  return (
    <>
      <PageHeader titulo="Mis pagos" subtitulo="Historial de tus pagos" />
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no tenés pagos registrados.</Vacio>}
      <ul className="lista-tarjetas">
        {datos?.map((p) => (
          <li key={p.id} className={`tarjeta ${p.estado === 'Anulado' ? 'fila-inactiva' : ''}`}>
            <div className="fila-entre">
              <strong>{pesos(p.importe)}</strong>
              <Badge tono={tonoEstadoPago[p.estado]}>{p.estado === 'Pendiente' ? 'A confirmar' : p.estado}</Badge>
            </div>
            <div className="texto-suave">
              {fechaHora(p.fecha)} · {textoMedio[p.medioPago]}
            </div>
            <div className="texto-suave">{p.planNombre}</div>
          </li>
        ))}
      </ul>
    </>
  )
}
