import { Eye } from 'lucide-react'
import type { Certificado } from '../api/tipos'
import { fecha, fechaHora, textoCertificado, tonoCertificado } from '../utils/formato'
import { Badge } from './ui'

/** Historial de certificados de aptitud física, con el botón para ver cada archivo. */
export function ListaCertificados({ certificados, onVer }: { certificados: Certificado[]; onVer: (id: number) => void }) {
  return (
    <ul className="lista-certificados">
      {certificados.map((c) => (
        <li key={c.id}>
          <div>
            <span className="fila-badges">
              <Badge tono={tonoCertificado[c.estado]}>{textoCertificado[c.estado]}</Badge>
              <span className="texto-suave chico">{c.esPdf ? 'PDF' : 'Foto'}</span>
            </span>
            <span>Vence el {fecha(c.vencimiento)}</span>
            <span className="texto-suave chico">
              {c.subidoPorSocio ? 'Enviado por el socio' : 'Cargado por administración'} el {fechaHora(c.fechaSubida)}
              {c.motivoRechazo && ` · Motivo: ${c.motivoRechazo}`}
            </span>
          </div>
          <button className="btn btn-chico" onClick={() => onVer(c.id)} aria-label={`Ver el certificado que vence el ${fecha(c.vencimiento)}`}>
            <Eye size={15} /> Ver
          </button>
        </li>
      ))}
    </ul>
  )
}
