import { Request } from 'express'

/**
 * True for the addresses a same-machine client can have (IPv4, IPv6 and the
 * IPv4-mapped IPv6 form Node reports on dual-stack sockets).
 */
export const isLoopbackAddress = (address?: string | null): boolean =>
	address === '127.0.0.1' || address === '::1' || address === '::ffff:127.0.0.1'

/**
 * A request comes from this machine only if both the resolved IP and the raw
 * socket address are loopback: a reverse proxy cannot make a remote socket
 * look local, and `req.ip` alone can be spoofed through X-Forwarded-For when
 * `trust proxy` is enabled.
 */
export const isLoopbackRequest = (req: Request): boolean =>
	isLoopbackAddress(req.ip) && isLoopbackAddress(req.socket?.remoteAddress)

/**
 * Copy of a Spotify settings object without the credentials that must never
 * reach a non-loopback client: the client secret and the (SDK-injected) bearer
 * access token. The client id is kept so the settings page can still show it.
 */
export const stripSpotifySecret = <T extends Record<string, any>>(spotifySettings: T | undefined): T | undefined => {
	if (!spotifySettings || typeof spotifySettings !== 'object') return spotifySettings
	const copy: Record<string, any> = { ...spotifySettings }
	delete copy.clientSecret
	delete copy.accessToken
	return copy as T
}
