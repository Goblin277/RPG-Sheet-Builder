export function decodeUserIdFromToken(token: string): number | null {
  if (!token) {
    return null;
  }

  try {
    const parts = token.split('.');
    if (parts.length < 2) {
      return null;
    }

    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    let padded = base64;
    while (padded.length % 4 !== 0) {
      padded += '=';
    }

    const payloadJson = atob(padded);
    const payload = JSON.parse(payloadJson) as Record<string, unknown>;
    const claim = payload['nameid'] ?? payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];
    const value = typeof claim === 'string' ? Number(claim) : claim;
    return Number.isFinite(value) ? Number(value) : null;
  } catch (error) {
    console.warn('Не удалось декодировать токен', error);
    return null;
  }
}
