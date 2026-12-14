import { miEntrenamientoApi } from '../../api/entrenamiento'
import { ProgresoEjercicios } from '../../components/Progreso'
import { Alerta, Cargando, PageHeader, Tarjeta } from '../../components/ui'
import { useCarga } from '../../utils/useCarga'
import { SesionesLista } from '../entrenamiento/SesionesLista'

export function MiProgreso() {
  const progreso = useCarga(() => miEntrenamientoApi.progreso(), [])
  const sesiones = useCarga(() => miEntrenamientoApi.sesiones(), [])
  return (
    <>
      <PageHeader titulo="Mi progreso" subtitulo="Cómo vienen tus pesos y tus entrenamientos" volver={{ to: '/socio/rutina', texto: 'Mi rutina' }} />
      <Tarjeta titulo="Evolución por ejercicio">
        <Alerta>{progreso.error}</Alerta>
        {progreso.cargando && !progreso.datos && <Cargando />}
        {progreso.datos && <ProgresoEjercicios progreso={progreso.datos} />}
      </Tarjeta>
      <Tarjeta titulo="Mis entrenamientos">
        <Alerta>{sesiones.error}</Alerta>
        {sesiones.cargando && !sesiones.datos && <Cargando />}
        {sesiones.datos && <SesionesLista sesiones={sesiones.datos} />}
      </Tarjeta>
    </>
  )
}
