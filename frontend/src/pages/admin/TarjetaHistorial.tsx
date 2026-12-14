import { Link } from 'react-router'
import { historialApi } from '../../api/historial'
import { Tarjeta, Vacio } from '../../components/ui'
import { fechaHora, textoAccion, textoEntidad } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

/** Últimos cambios del socio en la ficha, con link al historial completo filtrado. */
export function TarjetaHistorial({ socioId }: { socioId: number }) {
  const { datos } = useCarga(() => historialApi.listar({ socioId, tamanioPagina: 6 }), [socioId])

  return (
    <Tarjeta
      titulo="Historial"
      subtitulo="Últimos cambios de este socio"
      acciones={
        datos && datos.total > 0 ? (
          <Link to={`/admin/historial?socio=${socioId}`} className="btn">
            Ver todo ({datos.total})
          </Link>
        ) : undefined
      }
    >
      {datos?.items.length === 0 && <Vacio>Sin cambios registrados.</Vacio>}
      {datos && datos.items.length > 0 && (
        <ul className="lista-historial">
          {datos.items.map((h) => (
            <li key={h.id}>
              <div>{h.detalle}</div>
              <div className="texto-suave">
                {fechaHora(h.fecha)} · {textoEntidad(h.entidad)} · {textoAccion(h.accion)} · {h.usuario ?? 'Sistema'}
              </div>
            </li>
          ))}
        </ul>
      )}
    </Tarjeta>
  )
}
