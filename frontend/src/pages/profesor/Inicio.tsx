import { PageHeader, Tarjeta } from '../../components/ui'

export function ProfesorInicio() {
  return (
    <>
      <PageHeader titulo="Hola, profe" subtitulo="Tu espacio de trabajo" />
      <Tarjeta titulo="Próximamente">
        <p>Acá vas a poder ver tus alumnos, armar rutinas, consultar horarios y asistencias, y usar el asistente de IA.</p>
        <p className="texto-suave">Esta sección se habilita en la Fase 3 (Entrenamiento).</p>
      </Tarjeta>
    </>
  )
}
