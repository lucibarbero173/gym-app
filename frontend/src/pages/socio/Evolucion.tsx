import { useSearchParams } from 'react-router'
import { PageHeader } from '../../components/ui'
import { AptoPanel } from './AptoPanel'
import { FotosPanel } from './FotosPanel'
import { MedidasPanel } from './MedidasPanel'

const pestanias = [
  { id: 'medidas', texto: 'Peso y medidas' },
  { id: 'fotos', texto: 'Fotos' },
  { id: 'apto', texto: 'Apto físico' },
] as const

type Pestania = (typeof pestanias)[number]['id']

/** Evolución del socio: peso, medidas, fotos de progreso y apto físico. Todo privado. */
export function Evolucion() {
  const [params, setParams] = useSearchParams()
  const pedida = params.get('tab')
  const actual: Pestania = pestanias.some((p) => p.id === pedida) ? (pedida as Pestania) : 'medidas'

  return (
    <>
      <PageHeader titulo="Mi evolución" subtitulo="Solo vos ves estos datos" />
      <div className="pestanias pestanias-llenas" role="tablist" aria-label="Secciones de evolución">
        {pestanias.map((p) => (
          <button
            key={p.id}
            role="tab"
            id={`tab-${p.id}`}
            aria-selected={actual === p.id}
            aria-controls={`panel-${p.id}`}
            className={actual === p.id ? 'activa' : ''}
            onClick={() => setParams(p.id === 'medidas' ? {} : { tab: p.id }, { replace: true })}
          >
            {p.texto}
          </button>
        ))}
      </div>
      <div role="tabpanel" id={`panel-${actual}`} aria-labelledby={`tab-${actual}`}>
        {actual === 'medidas' && <MedidasPanel />}
        {actual === 'fotos' && <FotosPanel />}
        {actual === 'apto' && <AptoPanel />}
      </div>
    </>
  )
}
