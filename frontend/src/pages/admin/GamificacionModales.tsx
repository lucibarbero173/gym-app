import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { gamificacionApi } from '../../api/gamificacion'
import type { Canje, Desafio, Medalla, Premio, TipoDesafio, TipoMedalla } from '../../api/tipos'
import { Alerta, Campo, Cargando, Modal, Vacio } from '../../components/ui'
import { fecha, hoyISO } from '../../utils/formato'
import { puntosTexto, textoTipoMedalla, unidadMedalla } from '../../utils/gamificacion'
import { useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'

function Botones({ enviando, onCerrar, texto = 'Guardar' }: { enviando: boolean; onCerrar: () => void; texto?: string }) {
  return (
    <div className="acciones-form">
      <button type="button" className="btn" onClick={onCerrar}>
        Cancelar
      </button>
      <button className="btn btn-primario" disabled={enviando}>
        {enviando ? 'Guardando…' : texto}
      </button>
    </div>
  )
}

const finDeMes = (iso: string) => {
  const [a, m] = iso.split('-').map(Number)
  return `${a}-${String(m).padStart(2, '0')}-${String(new Date(a, m, 0).getDate()).padStart(2, '0')}`
}

export function DesafioModal({ desafio, onCerrar, onListo }: { desafio: Desafio | null; onCerrar: () => void; onListo: () => void }) {
  const [hoy] = useState(hoyISO)
  const [nombre, setNombre] = useState(desafio?.nombre ?? '')
  const [descripcion, setDescripcion] = useState(desafio?.descripcion ?? '')
  const [tipo, setTipo] = useState<TipoDesafio>(desafio?.tipo ?? 'Visitas')
  const [meta, setMeta] = useState(String(desafio?.meta ?? 12))
  const [inicio, setInicio] = useState(desafio?.fechaInicio ?? hoy)
  const [fin, setFin] = useState(desafio?.fechaFin ?? finDeMes(hoy))
  const [puntos, setPuntos] = useState(String(desafio?.puntosPremio ?? 100))
  const [activo, setActivo] = useState(desafio?.activo ?? true)
  const { error, enviando, ejecutar } = useEnvio()
  const bloqueado = (desafio?.cumplidos ?? 0) > 0

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      const datos = { nombre, descripcion: descripcion || null, tipo, meta: Number(meta), fechaInicio: inicio, fechaFin: fin, puntosPremio: Number(puntos), activo }
      if (desafio) await gamificacionApi.editarDesafio(desafio.id, datos)
      else await gamificacionApi.crearDesafio(datos)
      onListo()
    })
  }

  return (
    <Modal titulo={desafio ? 'Editar desafío' : 'Nuevo desafío'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        {bloqueado && (
          <Alerta tipo="info">
            Ya lo cumplieron {desafio!.cumplidos} socios: podés cambiar el nombre y la descripción, extender el fin o desactivarlo.
          </Alerta>
        )}
        <Campo label="Nombre *">
          <input required maxLength={80} value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Por ejemplo, Diciembre activo" />
        </Campo>
        <Campo label="Descripción" ayuda="La ven los socios.">
          <input maxLength={300} value={descripcion} onChange={(e) => setDescripcion(e.target.value)} placeholder="Vení 12 días este mes y sumá 100 puntos extra." />
        </Campo>
        <div className="grilla-form">
          <Campo label="Qué cuenta *">
            <select value={tipo} onChange={(e) => setTipo(e.target.value as TipoDesafio)} disabled={bloqueado}>
              <option value="Visitas">Días que viene</option>
              <option value="Entrenamientos">Entrenamientos registrados</option>
            </select>
          </Campo>
          <Campo label="Meta *">
            <input type="number" required min={1} max={1000} value={meta} onChange={(e) => setMeta(e.target.value)} disabled={bloqueado} />
          </Campo>
        </div>
        <div className="grilla-form">
          <Campo label="Desde *">
            <input type="date" required value={inicio} onChange={(e) => setInicio(e.target.value)} disabled={bloqueado} />
          </Campo>
          <Campo label="Hasta *">
            <input type="date" required value={fin} min={inicio} onChange={(e) => setFin(e.target.value)} />
          </Campo>
        </div>
        <Campo label="Premio (puntos) *">
          <input type="number" required min={0} max={10000} value={puntos} onChange={(e) => setPuntos(e.target.value)} disabled={bloqueado} />
        </Campo>
        {desafio && (
          <label className="check">
            <input type="checkbox" checked={activo} onChange={(e) => setActivo(e.target.checked)} />
            Activo <span className="texto-suave">(desactivado, los socios dejan de verlo)</span>
          </label>
        )}
        <Botones enviando={enviando} onCerrar={onCerrar} />
      </form>
    </Modal>
  )
}

export function PremioModal({ premio, onCerrar, onListo }: { premio: Premio | null; onCerrar: () => void; onListo: () => void }) {
  const [nombre, setNombre] = useState(premio?.nombre ?? '')
  const [descripcion, setDescripcion] = useState(premio?.descripcion ?? '')
  const [costo, setCosto] = useState(String(premio?.costoPuntos ?? 300))
  const [conStock, setConStock] = useState(premio ? premio.stock !== null : false)
  const [stock, setStock] = useState(String(premio?.stock ?? 10))
  const [activo, setActivo] = useState(premio?.activo ?? true)
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      const datos = { nombre, descripcion: descripcion || null, costoPuntos: Number(costo), stock: conStock ? Number(stock) : null, activo }
      if (premio) await gamificacionApi.editarPremio(premio.id, datos)
      else await gamificacionApi.crearPremio(datos)
      onListo()
    })
  }

  return (
    <Modal titulo={premio ? 'Editar premio' : 'Nuevo premio'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Nombre *">
          <input required maxLength={80} value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Por ejemplo, Botella deportiva" />
        </Campo>
        <Campo label="Descripción" ayuda="La ven los socios.">
          <input maxLength={300} value={descripcion} onChange={(e) => setDescripcion(e.target.value)} />
        </Campo>
        <Campo label="Costo en puntos *" ayuda="Como referencia: un socio que viene 3 veces por semana y registra su rutina suma unos 150 a 200 puntos por mes.">
          <input type="number" required min={1} max={100000} value={costo} onChange={(e) => setCosto(e.target.value)} />
        </Campo>
        <label className="check">
          <input type="checkbox" checked={conStock} onChange={(e) => setConStock(e.target.checked)} />
          Tiene stock limitado
        </label>
        {conStock && (
          <Campo label="Stock *">
            <input type="number" required min={0} max={100000} value={stock} onChange={(e) => setStock(e.target.value)} />
          </Campo>
        )}
        {premio && (
          <label className="check">
            <input type="checkbox" checked={activo} onChange={(e) => setActivo(e.target.checked)} />
            Activo <span className="texto-suave">(desactivado, no se puede pedir; los pedidos hechos siguen)</span>
          </label>
        )}
        <Botones enviando={enviando} onCerrar={onCerrar} />
      </form>
    </Modal>
  )
}

const tiposMedalla: TipoMedalla[] = ['AsistenciasMes', 'RachaSemanas', 'VisitasTotales', 'MetasPeso', 'Antiguedad']

export function MedallaModal({ medalla, onCerrar, onListo }: { medalla: Medalla | null; onCerrar: () => void; onListo: () => void }) {
  const [tipo, setTipo] = useState<TipoMedalla>(medalla?.tipo ?? 'VisitasTotales')
  const [nombre, setNombre] = useState(medalla?.nombre ?? '')
  const [descripcion, setDescripcion] = useState(medalla?.descripcion ?? '')
  const [umbral, setUmbral] = useState(String(medalla?.umbral ?? 10))
  const [puntos, setPuntos] = useState(String(medalla?.puntos ?? 50))
  const [activa, setActiva] = useState(medalla?.activa ?? true)
  const { error, enviando, ejecutar } = useEnvio()

  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      const datos = { tipo, nombre, descripcion, umbral: Number(umbral), puntos: Number(puntos), activa }
      if (medalla) await gamificacionApi.editarMedalla(medalla.id, datos)
      else await gamificacionApi.crearMedalla(datos)
      onListo()
    })
  }

  return (
    <Modal titulo={medalla ? 'Editar medalla' : 'Nueva medalla'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Se gana por *" ayuda={medalla ? 'El tipo no se cambia: para otro tipo, creá una medalla nueva.' : undefined}>
          <select value={tipo} onChange={(e) => setTipo(e.target.value as TipoMedalla)} disabled={!!medalla}>
            {tiposMedalla.map((t) => (
              <option key={t} value={t}>
                {textoTipoMedalla[t]}
              </option>
            ))}
          </select>
        </Campo>
        <div className="grilla-form">
          <Campo label={`Cantidad de ${unidadMedalla[tipo][1]} *`}>
            <input type="number" required min={1} max={10000} value={umbral} onChange={(e) => setUmbral(e.target.value)} />
          </Campo>
          <Campo label="Puntos que da *">
            <input type="number" required min={0} max={10000} value={puntos} onChange={(e) => setPuntos(e.target.value)} />
          </Campo>
        </div>
        <Campo label="Nombre *">
          <input required maxLength={60} value={nombre} onChange={(e) => setNombre(e.target.value)} />
        </Campo>
        <Campo label="Descripción *" ayuda="La ven los socios: contá qué hay que hacer para ganarla.">
          <input required maxLength={200} value={descripcion} onChange={(e) => setDescripcion(e.target.value)} />
        </Campo>
        {medalla && (
          <label className="check">
            <input type="checkbox" checked={activa} onChange={(e) => setActiva(e.target.checked)} />
            Activa <span className="texto-suave">(desactivada, nadie más la gana; quien la tiene la conserva)</span>
          </label>
        )}
        <Botones enviando={enviando} onCerrar={onCerrar} />
      </form>
    </Modal>
  )
}

export function CancelarCanjeModal({ canje, onCerrar, onListo }: { canje: Canje; onCerrar: () => void; onListo: () => void }) {
  const [motivo, setMotivo] = useState('')
  const { error, enviando, ejecutar } = useEnvio()
  function enviar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      await gamificacionApi.cancelar(canje.id, motivo)
      onListo()
    })
  }
  return (
    <Modal titulo="Cancelar canje" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          Se cancela el pedido de <strong>{canje.premio}</strong> de {canje.socio} y se le devuelven {puntosTexto(canje.puntos)}. Le avisamos con el motivo.
        </p>
        <Campo label="Motivo *">
          <input required minLength={3} maxLength={300} value={motivo} onChange={(e) => setMotivo(e.target.value)} placeholder="Por ejemplo, no quedan talles" />
        </Campo>
        <Botones enviando={enviando} onCerrar={onCerrar} texto="Cancelar canje" />
      </form>
    </Modal>
  )
}

export function CumplidosModal({ desafio, onCerrar }: { desafio: Desafio; onCerrar: () => void }) {
  const { datos, error, cargando } = useCarga(() => gamificacionApi.cumplidos(desafio.id), [desafio.id])
  return (
    <Modal titulo={`Cumplieron “${desafio.nombre}”`} onCerrar={onCerrar}>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos &&
        (datos.length === 0 ? (
          <Vacio>Nadie todavía.</Vacio>
        ) : (
          <ul className="lista-simple">
            {datos.map((c) => (
              <li key={c.socioId}>
                <Link to={`/admin/socios/${c.socioId}`}>{c.socio}</Link>
                <span className="texto-suave">{fecha(c.fecha)}</span>
              </li>
            ))}
          </ul>
        ))}
    </Modal>
  )
}
