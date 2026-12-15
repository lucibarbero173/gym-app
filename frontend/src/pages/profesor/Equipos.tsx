import { AlertTriangle, Search } from 'lucide-react'
import { useState } from 'react'
import { equipamientoApi } from '../../api/equipamiento'
import type { EquipoSala } from '../../api/tipos'
import { ImagenPrivada } from '../../components/ArchivoPrivado'
import { ReportarFallaModal } from '../../components/ReportarFallaModal'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { marcaModelo, textoCategoria, textoEstadoEquipo, tonoEstadoEquipo } from '../../utils/equipamiento'
import { fechaHora } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const sinAcentos = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
const orden = { FueraDeServicio: 0, ConFalla: 1, Operativa: 2, DadaDeBaja: 3 }

/** Los equipos de la sala para el profesor: ver cómo están y reportar una falla. */
export function Equipos() {
  const { datos, error, cargando, recargar } = useCarga(() => equipamientoApi.sala(), [])
  const [texto, setTexto] = useState('')
  const [reportando, setReportando] = useState<EquipoSala | null>(null)
  const [resultado, setResultado] = useState<{ tipo: 'ok' | 'aviso'; texto: string } | null>(null)

  const buscado = sinAcentos(texto.trim())
  const visibles = (datos ?? [])
    .filter((e) => !buscado || sinAcentos([e.nombre, e.marca, e.modelo].filter(Boolean).join(' ')).includes(buscado))
    .sort((a, b) => orden[a.estado] - orden[b.estado])

  return (
    <>
      <PageHeader titulo="Equipos" subtitulo="Cómo están las máquinas. Si algo anda mal, reportalo y le llega a la administración." />
      <div className="filtros">
        <div className="buscador">
          <Search size={18} aria-hidden />
          <input type="search" placeholder="Buscar un equipo…" value={texto} onChange={(e) => setTexto(e.target.value)} aria-label="Buscar" />
        </div>
      </div>
      <Alerta>{error}</Alerta>
      {resultado && <Alerta tipo={resultado.tipo}>{resultado.texto}</Alerta>}
      {cargando && !datos && <Cargando />}
      {datos && visibles.length === 0 && <Vacio>{datos.length === 0 ? 'Todavía no hay equipos cargados.' : 'No hay equipos con ese nombre.'}</Vacio>}
      <ul className="grilla-equipos">
        {visibles.map((e) => (
          <li key={e.id} className="tarjeta">
            {e.tieneFoto && <ImagenPrivada ruta={equipamientoApi.rutaFoto(e.id)} alt={e.nombre} className="foto-equipo" />}
            <div className="fila-badges">
              <Badge tono={tonoEstadoEquipo[e.estado]}>{textoEstadoEquipo[e.estado]}</Badge>
            </div>
            <div>
              <strong>{e.nombre}</strong>
              {e.cantidad > 1 && <span className="texto-suave"> × {e.cantidad}</span>}
              <div className="texto-suave texto-chico">{[textoCategoria[e.categoria], marcaModelo(e)].filter(Boolean).join(' · ')}</div>
            </div>
            {e.fallas.map((f) => (
              <p key={f.id} className="falla-sala">
                {f.descripcion}
                <span className="texto-suave texto-chico">
                  {f.estado === 'EnReparacion' ? 'En reparación · ' : ''}
                  reportada el {fechaHora(f.fechaReporte)}
                </span>
              </p>
            ))}
            <button className="btn btn-chico" onClick={() => setReportando(e)}>
              <AlertTriangle size={15} /> {e.fallas.length ? 'Reportar otra falla' : 'Reportar falla'}
            </button>
          </li>
        ))}
      </ul>
      {reportando && (
        <ReportarFallaModal
          equipo={reportando}
          onCerrar={() => setReportando(null)}
          onListo={(aviso) => {
            setResultado(aviso ? { tipo: 'aviso', texto: aviso } : { tipo: 'ok', texto: `Listo, avisamos de la falla en ${reportando.nombre}.` })
            setReportando(null)
            recargar()
          }}
        />
      )}
    </>
  )
}
