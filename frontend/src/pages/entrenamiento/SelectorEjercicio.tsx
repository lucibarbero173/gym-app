import { Plus, Search } from 'lucide-react'
import { useState } from 'react'
import { ejerciciosApi } from '../../api/entrenamiento'
import type { Ejercicio, GrupoMuscular } from '../../api/tipos'
import { Cargando, Modal, Vacio } from '../../components/ui'
import { gruposMusculares, textoGrupo } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { EjercicioModal } from './Ejercicios'

/** Buscador de la biblioteca para agregar ejercicios a un día. Queda abierto para agregar varios seguidos. */
export function SelectorEjercicio({ onElegir, onCerrar }: { onElegir: (e: Ejercicio) => void; onCerrar: () => void }) {
  const [busqueda, setBusqueda] = useState('')
  const [grupo, setGrupo] = useState<GrupoMuscular | ''>('')
  const [creando, setCreando] = useState(false)
  const [agregados, setAgregados] = useState<number[]>([])
  const { datos, cargando, recargar } = useCarga(() => ejerciciosApi.listar({ busqueda: busqueda.trim() || undefined, grupo }), [busqueda.trim(), grupo])

  function elegir(e: Ejercicio) {
    onElegir(e)
    setAgregados((a) => [...a, e.id])
  }

  if (creando)
    return (
      <EjercicioModal
        ejercicio={busqueda.trim() ? { id: 0, nombre: busqueda.trim(), grupoMuscular: grupo || 'Pecho', descripcion: null, videoUrl: null, activo: true } : null}
        crearNuevo
        onCerrar={() => setCreando(false)}
        onListo={(e) => {
          setCreando(false)
          elegir(e)
          recargar()
        }}
      />
    )

  return (
    <Modal titulo="Agregar ejercicio" onCerrar={onCerrar}>
      <div className="filtros">
        <div className="buscador">
          <Search size={18} />
          <input type="search" autoFocus placeholder="Buscar" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} aria-label="Buscar ejercicio" />
        </div>
      </div>
      <div className="chips chips-filtro" role="group" aria-label="Grupo muscular">
        <button type="button" className={`chip ${grupo === '' ? 'on' : ''}`} aria-pressed={grupo === ''} onClick={() => setGrupo('')}>
          Todos
        </button>
        {gruposMusculares.map((g) => (
          <button key={g} type="button" className={`chip ${grupo === g ? 'on' : ''}`} aria-pressed={grupo === g} onClick={() => setGrupo(g)}>
            {textoGrupo[g]}
          </button>
        ))}
      </div>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>No hay ejercicios con ese nombre.</Vacio>}
      <ul className="selector-lista">
        {datos?.map((e) => {
          const veces = agregados.filter((x) => x === e.id).length
          return (
            <li key={e.id}>
              <button type="button" onClick={() => elegir(e)}>
                <span>
                  {e.nombre} <span className="texto-suave">· {textoGrupo[e.grupoMuscular]}</span>
                </span>
                {veces > 0 ? <span className="badge badge-ok">Agregado{veces > 1 ? ` ×${veces}` : ''}</span> : <Plus size={18} />}
              </button>
            </li>
          )
        })}
      </ul>
      <div className="acciones-form">
        <button type="button" className="btn" onClick={() => setCreando(true)}>
          <Plus size={16} /> Crear ejercicio nuevo
        </button>
        <button type="button" className="btn btn-primario" onClick={onCerrar}>
          Listo
        </button>
      </div>
    </Modal>
  )
}
