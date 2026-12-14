import { Columns2 } from 'lucide-react'
import { useState } from 'react'
import { fotosAlumnoApi } from '../../api/evolucion'
import type { Foto } from '../../api/tipos'
import { ImagenPrivada } from '../../components/ArchivoPrivado'
import { Alerta, Cargando, Modal, Tarjeta, Vacio } from '../../components/ui'
import { fecha } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { CompararFotos } from '../socio/FotosPanel'

/** Fotos de progreso del alumno. Solo se muestra si el socio decidió compartirlas con sus profes. */
export function FotosAlumno({ socioId, nombre }: { socioId: number; nombre: string }) {
  const { datos, error, cargando } = useCarga(() => fotosAlumnoApi.listar(socioId), [socioId])
  const [viendo, setViendo] = useState<Foto | null>(null)
  const [comparando, setComparando] = useState(false)

  return (
    <Tarjeta
      titulo="Fotos de progreso"
      subtitulo={`${nombre} las compartió con vos. Son privadas: no las descargues ni las compartas.`}
      acciones={
        (datos?.length ?? 0) >= 2 && (
          <button className="btn btn-chico" onClick={() => setComparando(true)}>
            <Columns2 size={15} /> Comparar
          </button>
        )
      }
    >
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no subió fotos.</Vacio>}
      {datos && datos.length > 0 && (
        <ul className="grilla-fotos grilla-fotos-chica">
          {datos.slice(0, 9).map((f) => (
            <li key={f.id}>
              <button className="foto-miniatura" onClick={() => setViendo(f)} aria-label={`Ver foto de ${f.pose.toLowerCase()} del ${fecha(f.fecha)}`}>
                <ImagenPrivada ruta={fotosAlumnoApi.ruta(socioId, f.id, true)} alt="" />
                <span className="foto-pose">{fecha(f.fecha)}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
      {viendo && (
        <Modal titulo={`${viendo.pose} · ${fecha(viendo.fecha)}`} onCerrar={() => setViendo(null)}>
          <ImagenPrivada ruta={fotosAlumnoApi.ruta(socioId, viendo.id)} alt={`Foto de ${viendo.pose.toLowerCase()} del ${fecha(viendo.fecha)}`} className="foto-grande" />
        </Modal>
      )}
      {comparando && datos && <CompararFotos fotos={datos} ruta={(id) => fotosAlumnoApi.ruta(socioId, id)} onCerrar={() => setComparando(false)} />}
    </Tarjeta>
  )
}
