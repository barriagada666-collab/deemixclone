module.exports = {
	clearMocks: true,
	roots: ['<rootDir>/src', '<rootDir>/tests'],
	testEnvironment: 'node',
	preset: 'ts-jest',
	setupFiles: ['<rootDir>/tests/setup.ts', 'dotenv/config'],
	testTimeout: 30000
}
