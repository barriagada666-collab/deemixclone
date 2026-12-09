import fs from 'fs'
import os from 'os'
import path from 'path'

// Isolate every test run in a throwaway deemix data dir so tests never touch
// the developer's real config/queue/login files. This must run (setupFiles)
// before any test module imports the server, because deemix resolves its
// config folder once at import time. DEEMIX_DATA_DIR is honoured by
// deemix.utils.localpaths.getConfigFolder().
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'deemix-gui-test-'))
process.env.DEEMIX_DATA_DIR = tmp + path.sep
process.env.NODE_ENV = 'test'
