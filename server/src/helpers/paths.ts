import fs from 'fs'
import path from 'path'

// The old implementation assumed the bundle always lives at <root>/server/dist,
// which breaks under ts-jest (src/helpers) and in pkg snapshots. Walk upwards
// until we find the deemix-gui repo root (the folder holding webui/ and the
// root package.json); fall back to the historical ../../ behaviour.
function findRepoRoot(): string {
	let dir = __dirname
	for (let i = 0; i < 6; i++) {
		if (
			fs.existsSync(path.join(dir, 'webui', 'public', 'index.ejs')) &&
			fs.existsSync(path.join(dir, 'package.json'))
		) {
			return dir
		}
		const parent = path.dirname(dir)
		if (parent === dir) break
		dir = parent
	}
	return path.resolve(path.join(__dirname, '..', '..'))
}

export const ROOT_DIR = findRepoRoot()
export const WEBUI_DIR = path.join(ROOT_DIR, 'webui', 'public')
export const GUI_PACKAGE = path.join(ROOT_DIR, 'package.json')
