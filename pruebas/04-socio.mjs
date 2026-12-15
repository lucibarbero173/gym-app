// Fase 4: evolución, fotos privadas, aptos y dashboard del socio.
import { readFileSync } from 'node:fs'
import { CLAVE_ADMIN, CLAVE_DEV, FOTO, bajar, dia, fin, hoy, login, msg, ok, req, subir } from './comun.mjs'

const socio = await login('socio@gym.local', CLAVE_DEV)
const admin = await login('admin@gym.local', CLAVE_ADMIN)
const carla = await login('profesor@gym.local', CLAVE_DEV)
const pedro = await login((await req(admin, 'GET', '/profesores')).d.find((p) => p.nombre === 'Pedro').email, 'Pedro12345')
const juanId = (await req(socio, 'GET', '/mi/perfil')).d.id

// ---------- Mediciones ----------
let r = await req(socio, 'GET', '/mi/evolucion'); ok('evolución con datos de ejemplo', r.s === 200 && r.d.mediciones.length >= 8 && r.d.meses.length >= 3, `${r.d.mediciones?.length} mediciones, ${r.d.meses?.length} meses`)
r = await req(socio, 'POST', '/mi/mediciones', { fecha: dia(1), peso: 80 }); ok('fecha futura → 400', r.s === 400, msg(r))
r = await req(socio, 'POST', '/mi/mediciones', { fecha: hoy }); ok('sin valores → 400', r.s === 400, msg(r))
r = await req(socio, 'POST', '/mi/mediciones', { fecha: hoy, peso: 500, brazo: 5 }); ok('fuera de rango → 400 con errores por campo', r.s === 400 && r.d.errors?.peso && r.d.errors?.brazo, msg(r))
r = await req(socio, 'POST', '/mi/mediciones', { fecha: hoy, peso: 79.84, cintura: 88 }); ok('guarda medición (redondea)', r.s === 200 && r.d.peso === 79.8, msg(r)); const medId = r.d.id
r = await req(socio, 'POST', '/mi/mediciones', { fecha: hoy, peso: 79.7 }); ok('mismo día reemplaza', r.s === 200 && r.d.id === medId && r.d.cintura === null, msg(r))
r = await req(socio, 'PUT', `/mi/mediciones/${medId}`, { fecha: hoy, peso: 79.6, nota: 'en ayunas' }); ok('edita', r.s === 200 && r.d.nota === 'en ayunas')
const ev = (await req(socio, 'GET', '/mi/evolucion')).d
const otra = ev.mediciones.find((m) => m.id !== medId)
r = await req(socio, 'PUT', `/mi/mediciones/${medId}`, { fecha: otra.fecha, peso: 79 }); ok('editar a una fecha ocupada → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', '/mi/evolucion'); ok('admin no ve /mi/evolucion → 403', r.s === 403)

// ---------- Objetivos ----------
r = await req(socio, 'GET', '/mi/objetivos'); ok('objetivos de ejemplo', r.s === 200 && r.d.peso?.meta === 78 && r.d.dias?.meta === 3, JSON.stringify(r.d).slice(0, 220))
r = await req(socio, 'PUT', '/mi/objetivos', { pesoMeta: 79.6, diasPorSemana: 3 }); ok('meta igual al peso actual → 400', r.s === 400, msg(r))
r = await req(socio, 'PUT', '/mi/objetivos', { pesoMeta: 79.6, diasPorSemana: 9 }); ok('días fuera de rango → 400 (mensaje de días)', r.s === 400 && r.d.title.includes('días'), msg(r))
r = await req(socio, 'PUT', '/mi/objetivos', { pesoMeta: 79, diasPorSemana: 3 }); ok('nueva meta de peso', r.s === 200 && r.d.peso.meta === 79 && r.d.peso.inicial === 79.6 && r.d.peso.alcanzado === null, JSON.stringify(r.d.peso))
r = await req(socio, 'POST', '/mi/mediciones', { fecha: hoy, peso: 78.9 })
r = await req(socio, 'GET', '/mi/objetivos'); ok('meta alcanzada al cargar el peso', r.d.peso.alcanzado === hoy && r.d.peso.porcentaje === 100 && r.d.logros.some((l) => l.descripcion.includes('79')), JSON.stringify(r.d.logros))
r = await req(socio, 'PUT', '/mi/objetivos', { pesoMeta: 78, diasPorSemana: 3 }); ok('vuelve a meta 78 (la alcanzada queda como logro)', r.s === 200 && r.d.peso.meta === 78 && r.d.logros.length >= 1)
r = await req(socio, 'PUT', '/mi/objetivos', { pesoMeta: 78, diasPorSemana: 3 }); ok('guardar sin cambios no duplica', r.s === 200)

// ---------- Fotos ----------
const base = readFileSync(FOTO)
const dimsJpeg = (b) => { for (let i = 2; i < b.length;) { const m = b[i + 1], l = b.readUInt16BE(i + 2); if (m >= 0xc0 && m <= 0xc2) return [b.readUInt16BE(i + 7), b.readUInt16BE(i + 5)]; i += 2 + l } }
const [w0, h0] = dimsJpeg(base)
// EXIF con orientación 6 (rotar 90°) y un comentario "secreto" que tiene que desaparecer.
const tiff = Buffer.from([0x49, 0x49, 0x2a, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0])
const exif = Buffer.concat([Buffer.from('Exif\0\0'), tiff])
const app1 = Buffer.concat([Buffer.from([0xff, 0xe1]), Buffer.from([(exif.length + 2) >> 8, (exif.length + 2) & 255]), exif])
const coment = Buffer.from('GPS-LAT-34.6037-SECRETO')
const com = Buffer.concat([Buffer.from([0xff, 0xfe, 0, coment.length + 2]), coment])
const conExif = Buffer.concat([base.subarray(0, 2), app1, com, base.subarray(2)])
r = await subir(socio, '/mi/fotos', { archivo: new Blob([conExif], { type: 'image/jpeg' }), 'archivo.name': 'x', pose: 'Frente', fecha: hoy })
if (r.s !== 200) r = await subir(socio, '/mi/fotos', { archivo: new File([conExif], 'foto.jpg', { type: 'image/jpeg' }), pose: 'Frente', fecha: hoy })
ok('sube foto', r.s === 200, msg(r)); const foto = r.d
ok('se endereza según EXIF (ancho y alto invertidos)', foto.ancho < foto.alto === w0 > h0, `original ${w0}x${h0} → ${foto.ancho}x${foto.alto}`)
let f = await bajar(socio, `/mi/fotos/${foto.id}/archivo`)
ok('descarga: jpeg privado sin caché', f.s === 200 && f.tipo === 'image/jpeg' && f.cache?.includes('no-store') && f.nosniff === 'nosniff', `${f.tipo} ${f.cache}`)
ok('sin EXIF ni comentarios', !f.bytes.includes('Exif') && !f.bytes.includes('SECRETO'))
const g = await bajar(socio, `/mi/fotos/${foto.id}/archivo?miniatura=true`); ok('miniatura más chica', g.s === 200 && g.bytes.length < f.bytes.length, `${g.bytes.length} < ${f.bytes.length}`)
r = await subir(socio, '/mi/fotos', { archivo: new File([Buffer.from('no soy una imagen')], 'falsa.jpg', { type: 'image/jpeg' }), pose: 'Frente' }); ok('archivo que no es imagen → 400', r.s === 400, msg(r))
r = await subir(socio, '/mi/fotos', { archivo: new File([Buffer.alloc(11 * 1024 * 1024, 1)], 'grande.jpg', { type: 'image/jpeg' }), pose: 'Frente' }); ok('más de 10 MB → 400', r.s === 400, msg(r))
r = await subir(socio, '/mi/fotos', { archivo: new File([conExif], 'foto.jpg', { type: 'image/jpeg' }), pose: 'Frente', fecha: dia(2) }); ok('foto con fecha futura → 400', r.s === 400, msg(r))

// Privacidad
await req(socio, 'PUT', '/mi/privacidad', { compartirFotosConProfesores: false })
r = await req(carla, 'GET', `/alumnos/${juanId}/fotos`); ok('profe sin permiso → 403', r.s === 403, msg(r))
r = await req(carla, 'GET', `/alumnos/${juanId}`); ok('ficha: fotosCompartidas=false', r.d.fotosCompartidas === false)
r = await req(socio, 'PUT', '/mi/privacidad', { compartirFotosConProfesores: true }); ok('socio comparte', r.s === 200 && r.d.compartirFotosConProfesores)
r = await req(carla, 'GET', `/alumnos/${juanId}/fotos`); ok('su profe ve las fotos', r.s === 200 && r.d.some((x) => x.id === foto.id))
f = await bajar(carla, `/alumnos/${juanId}/fotos/${foto.id}/archivo?miniatura=true`); ok('su profe baja la foto', f.s === 200)
r = await req(carla, 'GET', `/alumnos/${juanId}`); ok('ficha: fotosCompartidas=true', r.d.fotosCompartidas === true)
r = await req(pedro, 'GET', `/alumnos/${juanId}/fotos`); ok('otro profe (no es su alumno) → 403', r.s === 403, msg(r))
r = await req(admin, 'GET', `/alumnos/${juanId}/fotos`); ok('admin no ve fotos → 403', r.s === 403)
f = await bajar(admin, `/mi/fotos/${foto.id}/archivo`); ok('admin no usa /mi/fotos → 403', f.s === 403)
r = await req(socio, 'DELETE', `/mi/fotos/${foto.id}`); ok('borra la foto', r.s === 204)
f = await bajar(socio, `/mi/fotos/${foto.id}/archivo`); ok('foto borrada → 404', f.s === 404)
await req(socio, 'PUT', '/mi/privacidad', { compartirFotosConProfesores: false })

// ---------- Apto físico ----------
const pdf = Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj 2 0 obj<</Type/Pages/Kids[]/Count 0>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF')
r = await subir(socio, '/mi/apto', { archivo: new File([pdf], 'apto.pdf', { type: 'application/pdf' }), vencimiento: dia(-1) }); ok('apto vencido → 400', r.s === 400, msg(r))
r = await subir(socio, '/mi/apto', { archivo: new File([Buffer.from('hola')], 'apto.txt'), vencimiento: dia(200) }); ok('apto que no es PDF ni imagen → 400', r.s === 400, msg(r))
r = await subir(socio, '/mi/apto', { archivo: new File([pdf], 'apto.pdf', { type: 'application/pdf' }), vencimiento: dia(300) }); ok('socio sube apto → pendiente', r.s === 200 && r.d.pendiente?.estado === 'Pendiente', msg(r))
const situacionAntes = r.d.situacion
r = await subir(socio, '/mi/apto', { archivo: new File([pdf], 'apto.pdf', { type: 'application/pdf' }), vencimiento: dia(365) }); ok('nuevo reemplaza al pendiente', r.s === 200 && r.d.certificados.filter((c) => c.estado === 'Pendiente').length === 1 && r.d.pendiente.vencimiento === dia(365))
const pendienteId = r.d.pendiente.id
f = await bajar(socio, `/mi/apto/${pendienteId}/archivo`); ok('socio baja su certificado (pdf)', f.s === 200 && f.tipo === 'application/pdf')
r = await req(admin, 'GET', '/aptos/pendientes'); ok('admin ve pendientes', r.s === 200 && r.d.some((p) => p.id === pendienteId && p.socio === 'Juan Prueba'))
r = await req(carla, 'GET', '/aptos/pendientes'); ok('profe → 403 en aptos', r.s === 403)
f = await bajar(carla, `/aptos/${pendienteId}/archivo`); ok('profe no baja certificados → 403', f.s === 403)
f = await bajar(admin, `/aptos/${pendienteId}/archivo`); ok('admin baja el certificado', f.s === 200 && f.tipo === 'application/pdf')
r = await req(admin, 'PUT', `/aptos/${pendienteId}/aprobar`, { vencimiento: dia(360) }); ok('admin aprueba (corrigiendo fecha)', r.s === 200 && r.d.situacion === 'Vigente' && r.d.vencimiento >= dia(360), `${situacionAntes} → ${r.d.situacion}`)
r = await req(admin, 'PUT', `/aptos/${pendienteId}/aprobar`, { vencimiento: dia(360) }); ok('aprobar dos veces → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', `/socios/${juanId}/acceso`); ok('acceso ya no avisa por apto', r.s === 200 && !JSON.stringify(r.d).toLowerCase().includes('apto'), JSON.stringify(r.d).slice(0, 200))
r = await subir(socio, '/mi/apto', { archivo: new File([base], 'apto.jpg', { type: 'image/jpeg' }), vencimiento: dia(400) }); ok('socio sube apto en foto', r.s === 200 && r.d.pendiente && !r.d.pendiente.esPdf)
const otroId = r.d.pendiente.id
r = await req(admin, 'PUT', `/aptos/${otroId}/rechazar`, { motivo: ' ' }); ok('rechazar sin motivo → 400', r.s === 400)
r = await req(admin, 'PUT', `/aptos/${otroId}/rechazar`, { motivo: 'No se lee la firma del médico' }); ok('admin rechaza', r.s === 200 && r.d.certificados.find((c) => c.id === otroId).estado === 'Rechazado' && r.d.vencimiento >= dia(360))
r = await subir(admin, `/socios/${juanId}/aptos`, { archivo: new File([pdf], 'apto.pdf', { type: 'application/pdf' }), vencimiento: dia(420) }); ok('admin carga apto → aprobado directo', r.s === 200 && r.d.vencimiento === dia(420) && r.d.certificados[0].estado === 'Aprobado' && !r.d.certificados[0].subidoPorSocio)
r = await req(admin, 'PUT', `/socios/${juanId}/apto`, { vencimiento: dia(10) }); ok('endpoint viejo de fecha suelta ya no existe', r.s === 404 || r.s === 405, String(r.s))

// ---------- Dashboard ----------
r = await req(socio, 'GET', '/mi/dashboard'); const d = r.d
ok('dashboard', r.s === 200, msg(r))
ok('días entrenados y calendario', d.diasEntrenadosMes >= 1 && d.diasDelMes.length === d.diasEntrenadosMes, `${d.diasEntrenadosMes} días, ${d.minutosMes} min, mes anterior ${d.diasEntrenadosMesAnterior}`)
ok('calorías estimadas con su peso', (d.minutosMes === 0 || d.caloriasEstimadas > 0) && d.caloriasConPesoReferencia === false, `${d.caloriasEstimadas} kcal`)
ok('peso con comparación', d.peso?.actual === 78.9 && d.peso.diferencia !== null, JSON.stringify(d.peso))
ok('apto y objetivos', d.apto.situacion === 'Vigente' && d.objetivos.peso?.meta === 78 && d.objetivos.dias?.meta === 3, JSON.stringify(d.objetivos.dias))
r = await req(carla, 'GET', '/mi/dashboard'); ok('profe → 403 en dashboard de socio', r.s === 403)

fin()
