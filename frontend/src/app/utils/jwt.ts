interface JwtPayload {
    sub?: string;
    name?: string;
    role?: string;
    username?: string;
    SupplierId?: string;
    exp?: number;
    iss?: string;
    aud?: string;
}

export function decodeJwtToken(token: string): JwtPayload {
    try {
        const base64Url = token.split('.')[1];
        const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(atob(base64).split('').map(c => {
            return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
        }).join(''));

        return JSON.parse(jsonPayload);
    } catch (e) {
        console.error('Error decoding JWT token:', e);
        return {};
    }
}

export function isTokenExpired(token: string): boolean {
    const payload = decodeJwtToken(token);
    if (!payload.exp) return true;
    
    const expDate = new Date(payload.exp * 1000);
    return expDate < new Date();
}
