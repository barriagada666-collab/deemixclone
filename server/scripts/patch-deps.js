/* eslint-disable no-console */
/*
 * Corrige accesos sin guarda en deezer-js que tumbaban la carga de álbumes y
 * playlists con pistas sin media:
 *
 *   Cannot read properties of undefined (reading 'HREF')
 *
 * map_track() hace `track.MEDIA[0].HREF` y lee EXPLICIT_TRACK_CONTENT sin
 * comprobar que existan. Se ejecuta desde nuestras rutas (getTracklist) y
 * desde la propia librería deemix (itemgen/downloader), por eso se parchea la
 * dependencia: cubre todos los puntos de llamada del proyecto.
 *
 * Es idempotente y se ejecuta en `postinstall`. Si una actualización de
 * deezer-js cambia el código, avisa en vez de romper la instalación.
 */
const fs = require('fs')
const path = require('path')

const PATCHES = [
	{
		file: path.join(__dirname, '..', 'node_modules', 'deezer-js', 'deezer', 'utils.js'),
		replacements: [
			['result.preview = track.MEDIA[0].HREF', "result.preview = track.MEDIA?.[0]?.HREF ?? ''"],
			[
				'result.explicit_content_lyrics = track.EXPLICIT_TRACK_CONTENT.EXPLICIT_LYRICS_STATUS',
				'result.explicit_content_lyrics = track.EXPLICIT_TRACK_CONTENT?.EXPLICIT_LYRICS_STATUS ?? 0'
			],
			[
				'result.explicit_content_cover = track.EXPLICIT_TRACK_CONTENT.EXPLICIT_COVER_STATUS',
				'result.explicit_content_cover = track.EXPLICIT_TRACK_CONTENT?.EXPLICIT_COVER_STATUS ?? 0'
			]
		]
	},
	// `new Buffer()` is deprecated (DEP0005) and will be removed: replace it
	// with the explicit Buffer.from / Buffer.alloc constructors.
	{
		file: path.join(__dirname, '..', 'node_modules', 'spotify-web-api-node', 'src', 'server-methods.js'),
		replacements: [
			[
				"new Buffer(\n            this.getClientId() + ':' + this.getClientSecret()\n          )",
				"Buffer.from(\n            this.getClientId() + ':' + this.getClientSecret()\n          )"
			]
		]
	},
	{
		file: path.join(
			__dirname,
			'..',
			'node_modules',
			'spotify-web-api-node',
			'node_modules',
			'formidable',
			'lib',
			'incoming_form.js'
		),
		replacements: [
			[
				"new Buffer(part.transferBuffer.substring(0, offset), 'base64')",
				"Buffer.from(part.transferBuffer.substring(0, offset), 'base64')"
			],
			["new Buffer(part.transferBuffer, 'base64')", "Buffer.from(part.transferBuffer, 'base64')"]
		]
	},
	{
		file: path.join(
			__dirname,
			'..',
			'node_modules',
			'spotify-web-api-node',
			'node_modules',
			'formidable',
			'lib',
			'multipart_parser.js'
		),
		replacements: [
			['new Buffer(str.length+4)', 'Buffer.alloc(str.length+4)'],
			['new Buffer(this.boundary.length+8)', 'Buffer.alloc(this.boundary.length+8)']
		]
	}
]

let applied = 0

for (const patch of PATCHES) {
	if (!fs.existsSync(patch.file)) {
		console.warn(`[patch-deps] No existe ${patch.file}; se omite.`)
		continue
	}

	let source = fs.readFileSync(patch.file, 'utf8')

	for (const [from, to] of patch.replacements) {
		if (source.includes(to)) continue // ya parcheado
		if (!source.includes(from)) {
			console.warn(`[patch-deps] Patrón no encontrado (revisa la versión de deezer-js): ${from}`)
			continue
		}
		source = source.split(from).join(to)
		applied++
	}

	fs.writeFileSync(patch.file, source)
}

console.log(`[patch-deps] ${applied} reemplazo(s) aplicados`)
