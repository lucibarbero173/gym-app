import { AlertTriangle, Archive, Check, Pencil, Plus, RotateCcw } from 'lucide-react'
import { useState } from 'react'
import { useLocation, useParams } from 'react-router'
import { equipamientoApi } from '../../api/equipamiento'
import type { TareaMantenimiento } from '../../api/tipos'
import { ImagenPrivada } from '../../components/ArchivoPrivado'
import { ReportarFallaModal } from '../../components/ReportarFallaModal'
import { Alerta, Badge, Cargando, Dato, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { marcaModelo, textoCategoria, textoEstadoEquipo, tonoEstadoEquipo, vencimientoTarea } from '../../utils/equipamiento'
import { fecha, hoyISO, pesos } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'
import { ListaFallas } from './Equipamiento'
import { BajaEquipoModal, EquipoModal, RealizadoModal, TareaModal } from './EquipamientoModales'

type ModalFicha = { tipo: 'editar' | 'baja' | 'falla' } | { tipo: 'tarea'; tarea: TareaMantenimiento | null } | { tipo: 'hecho'; tarea: TareaMantenimiento } | null

export function EquipoFicha() {
  const id = Number(useParams().id)
  const estadoNavegacion = useLocation().state as { aviso?: string } | null
  const { datos, error, cargando, recargar } = useCarga(() => equipamientoApi.obtener(id), [id])
  const [modal, setModal] = useState<ModalFicha>(null)
  const [aviso, setAviso] = useState(estadoNavegacion?.aviso)
  const [versionFoto, setVersionFoto] = useState(0)
  const envio = useEnvio()

  function listo(mensaje?: string) {
    setModal(null)
    setAviso(mensaje)
    setVersionFoto((v) => v + 1)
    recargar()
  }

  const volver = { to: '/admin/equipamiento', texto: 'Equipamiento' }
  if (!datos)
    return (
      <>
        <PageHeader titulo="Equipo" volver={volver} />
        <Alerta>{error}</Alerta>
        {cargando && <Cargando />}
      </>
    )

  const { equipo: e, fallas, tareas, mantenimientos } = datos
  const deBaja = e.estado === 'DadaDeBaja'
  const garantiaVigente = e.garantiaHasta !== null && e.garantiaHasta >= hoyISO()

  return (
    <>
      <PageHeader
        titulo={e.nombre}
        subtitulo={[textoCategoria[e.categoria], marcaModelo(e), e.cantidad > 1 ? `${e.cantidad} unidades` : ''].filter(Boolean).join(' · ')}
        volver={volver}
        acciones={
          <>
            {!deBaja && (
              <button className="btn btn-primario" onClick={() => setModal({ tipo: 'falla' })}>
                <AlertTriangle size={17} /> Reportar falla
              </button>
            )}
            <button className="btn" onClick={() => setModal({ tipo: 'editar' })}>
              <Pencil size={17} /> Editar
            </button>
            {deBaja ? (
              <button
                className="btn"
                disabled={envio.enviando}
                onClick={() =>
                  envio.ejecutar(async () => {
                    await equipamientoApi.reactivar(id)
                    recargar()
                  })
                }
              >
                <RotateCcw size={17} /> Reactivar
              </button>
            ) : (
              <button className="btn" onClick={() => setModal({ tipo: 'baja' })}>
                <Archive size={17} /> Dar de baja
              </button>
            )}
          </>
        }
      />
      <Alerta>{error ?? envio.error}</Alerta>
      <Alerta tipo="aviso">{aviso}</Alerta>

      <div className="ficha-grilla">
        <Tarjeta titulo="Datos" acciones={<Badge tono={tonoEstadoEquipo[e.estado]}>{textoEstadoEquipo[e.estado]}</Badge>}>
          {deBaja && (
            <p className="texto-suave">
              De baja desde el {fecha(e.fechaBaja)}: {e.motivoBaja}
            </p>
          )}
          {e.tieneFoto && <ImagenPrivada key={versionFoto} ruta={equipamientoApi.rutaFoto(e.id)} alt={e.nombre} className="foto-equipo" />}
          <dl className="datos">
            <Dato label="Arreglos y mantenimiento">{pesos(datos.gastoTotal)}</Dato>
            {e.cantidad === 1 && <Dato label="Días parado">{String(datos.diasParado)}</Dato>}
            <Dato label="Último mantenimiento">{fecha(e.ultimoMantenimiento)}</Dato>
            <Dato label="Compra">
              {fecha(e.fechaCompra)}
              {e.precioCompra !== null && (
                <div className="texto-suave texto-chico">
                  {pesos(e.precioCompra)}
                  {e.compraEnGastos && ' (en Gastos)'}
                </div>
              )}
            </Dato>
            <Dato label="Garantía">
              {e.garantiaHasta && (
                <>
                  {garantiaVigente ? 'Hasta el ' : 'Venció el '}
                  {fecha(e.garantiaHasta)}
                </>
              )}
            </Dato>
            <Dato label="Número de serie">{e.numeroSerie}</Dato>
          </dl>
          {e.notas && <p className="notas-equipo">{e.notas}</p>}
        </Tarjeta>

        <Tarjeta
          titulo="Mantenimiento preventivo"
          acciones={
            !deBaja && (
              <button className="btn btn-chico" onClick={() => setModal({ tipo: 'tarea', tarea: null })}>
                <Plus size={15} /> Agregar tarea
              </button>
            )
          }
        >
          {tareas.length === 0 ? (
            <Vacio>Sin tareas periódicas. Agregá una, por ejemplo "Lubricar, cada 30 días".</Vacio>
          ) : (
            <ul className="lista-certificados">
              {tareas.map((t) => {
                const v = vencimientoTarea(t.diasRestantes)
                return (
                  <li key={t.id} className={t.activa ? '' : 'fila-inactiva'}>
                    <div>
                      <strong>{t.nombre}</strong>
                      <span className="texto-suave texto-chico">
                        Cada {t.cadaDias} {t.cadaDias === 1 ? 'día' : 'días'} · {t.activa ? `próxima ${fecha(t.proxima)}` : 'desactivada'}
                      </span>
                      {t.activa && !deBaja && (
                        <span>
                          <Badge tono={v.tono}>{v.texto}</Badge>
                        </span>
                      )}
                    </div>
                    {!deBaja && (
                      <span className="acciones-categoria">
                        <button className="btn-icono" title="Editar" aria-label={`Editar ${t.nombre}`} onClick={() => setModal({ tipo: 'tarea', tarea: t })}>
                          <Pencil size={16} />
                        </button>
                        {t.activa && (
                          <button className="btn btn-chico btn-primario" onClick={() => setModal({ tipo: 'hecho', tarea: t })}>
                            <Check size={15} /> Hecho
                          </button>
                        )}
                      </span>
                    )}
                  </li>
                )
              })}
            </ul>
          )}
        </Tarjeta>
      </div>

      <div className="ficha-grilla">
        <Tarjeta titulo="Fallas y reparaciones">
          {fallas.length === 0 ? <Vacio>Nunca se reportó una falla.</Vacio> : <ListaFallas fallas={fallas} onCambio={recargar} soloLectura={deBaja} />}
        </Tarjeta>
        <Tarjeta titulo="Mantenimientos hechos">
          {mantenimientos.length === 0 ? (
            <Vacio>Todavía no se registró ninguno.</Vacio>
          ) : (
            <ul className="lista-simple">
              {mantenimientos.map((m) => (
                <li key={m.id}>
                  <span>
                    {m.tarea}
                    <div className="texto-suave texto-chico">{[m.tecnico, m.costo !== null ? `${pesos(m.costo)}${m.enGastos ? ' (en Gastos)' : ''}` : null, m.notas].filter(Boolean).join(' · ')}</div>
                  </span>
                  <span className="texto-suave sin-salto">{fecha(m.fecha)}</span>
                </li>
              ))}
            </ul>
          )}
        </Tarjeta>
      </div>

      {modal?.tipo === 'editar' && <EquipoModal equipo={e} onCerrar={() => setModal(null)} onListo={(_, mensaje) => listo(mensaje)} />}
      {modal?.tipo === 'baja' && <BajaEquipoModal equipo={e} onCerrar={() => setModal(null)} onListo={() => listo()} />}
      {modal?.tipo === 'falla' && <ReportarFallaModal equipo={e} onCerrar={() => setModal(null)} onListo={listo} />}
      {modal?.tipo === 'tarea' && <TareaModal equipoId={e.id} tarea={modal.tarea} onCerrar={() => setModal(null)} onListo={() => listo()} />}
      {modal?.tipo === 'hecho' && <RealizadoModal tarea={modal.tarea} onCerrar={() => setModal(null)} onListo={() => listo()} />}
    </>
  )
}
