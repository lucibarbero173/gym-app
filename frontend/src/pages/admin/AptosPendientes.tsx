import { FileCheck2 } from 'lucide-react'
import { Link } from 'react-router'
import { aptosApi } from '../../api/evolucion'
import { Tarjeta } from '../../components/ui'
import { fecha, fechaHora } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

/** Certificados de aptitud física que enviaron los socios y esperan revisión. Solo aparece si hay alguno. */
export function AptosPendientes() {
  const { datos } = useCarga(() => aptosApi.pendientes(), [])
  if (!datos || datos.length === 0) return null

  return (
    <Tarjeta
      titulo={`Aptos físicos para revisar (${datos.length})`}
      subtitulo="Hasta que los apruebes no cuentan para el control de acceso"
      className="tarjeta-aviso"
    >
      <ul className="lista-simple">
        {datos.slice(0, 6).map((p) => (
          <li key={p.id}>
            <Link to={`/admin/socios/${p.socioId}`}>
              <FileCheck2 size={15} aria-hidden /> {p.socio}
            </Link>
            <span className="texto-suave">
              vence el {fecha(p.vencimiento)} · enviado el {fechaHora(p.fechaSubida)}
            </span>
          </li>
        ))}
      </ul>
      {datos.length > 6 && <p className="texto-suave chico">Y {datos.length - 6} más.</p>}
    </Tarjeta>
  )
}
